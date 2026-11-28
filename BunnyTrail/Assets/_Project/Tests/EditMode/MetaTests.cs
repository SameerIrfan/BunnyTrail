using System;
using System.IO;
using BunnyTrail.Core;
using NUnit.Framework;
using UnityEngine;

namespace BunnyTrail.Tests
{
    public class MetaTests
    {
        string _dir;
        SaveService _save;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bt_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _save = new SaveService(_dir);
            _save.Load();
            Clock.Now = () => new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
        }

        [TearDown]
        public void TearDown()
        {
            Clock.Now = () => DateTime.UtcNow;
            try { Directory.Delete(_dir, true); } catch { }
        }

        [Test]
        public void Save_RoundTripsAndSurvivesCorruption()
        {
            _save.Data.coins = 777;
            _save.Data.Record("1-1", true).stars = 2;
            _save.Save();
            _save.Save(); // creates backup of previous good file
            var s2 = new SaveService(_dir);
            s2.Load();
            Assert.AreEqual(777, s2.Data.coins);
            Assert.AreEqual(2, s2.Data.StarsOf("1-1"));

            File.WriteAllText(Path.Combine(_dir, "save.json"), "{ this is not json");
            var s3 = new SaveService(_dir);
            s3.Load();
            Assert.AreEqual(777, s3.Data.coins, "falls back to backup");
        }

        [Test]
        public void Economy_NoNegativeBalance()
        {
            var e = new Economy(_save);
            int start = e.Coins;
            Assert.IsFalse(e.SpendCoins(start + 1));
            Assert.AreEqual(start, e.Coins);
            Assert.IsTrue(e.SpendCoins(start));
            Assert.AreEqual(0, e.Coins);
            Assert.IsFalse(e.SpendCoins(-5));
        }

        [Test]
        public void Economy_CoinsOnlyForImprovement()
        {
            Assert.AreEqual(10, Economy.CoinsForResult(0, 1));
            Assert.AreEqual(20, Economy.CoinsForResult(0, 3));
            Assert.AreEqual(5, Economy.CoinsForResult(2, 3));
            Assert.AreEqual(0, Economy.CoinsForResult(3, 3));
            Assert.AreEqual(0, Economy.CoinsForResult(3, 1));
        }

        [Test]
        public void Economy_HintsAndDaily()
        {
            var e = new Economy(_save);
            int h = e.Hints;
            Assert.IsTrue(e.UseHint());
            Assert.AreEqual(h - 1, e.Hints);
            Assert.IsTrue(e.DailyAvailable);
            int c = e.Coins;
            Assert.AreEqual(Economy.DailyGift * 2, e.ClaimDaily(true));
            Assert.AreEqual(c + Economy.DailyGift * 2, e.Coins);
            Assert.IsFalse(e.DailyAvailable);
            Assert.AreEqual(0, e.ClaimDaily(false), "no double claim");
            Clock.Now = () => new DateTime(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(e.DailyAvailable);
        }

        [Test]
        public void Economy_FreeCoinsCappedPerDay()
        {
            var e = new Economy(_save);
            int c = e.Coins;
            for (int i = 0; i < Economy.FreeCoinsPerDay + 3; i++) e.GrantFreeCoins();
            Assert.AreEqual(c + Economy.FreeCoinsPerDay * Economy.FreeCoinsReward, e.Coins);
            Assert.AreEqual(0, e.FreeCoinsLeft);
        }

        [Test]
        public void Economy_CosmeticsBuyAndEquipOnePerSlot()
        {
            var e = new Economy(_save);
            _save.Data.coins = 5000;
            var crown = Economy.FindCosmetic("flower_crown");
            var hat = Economy.FindCosmetic("straw_hat");
            var bow = Economy.FindCosmetic("bow_tie");
            Assert.IsTrue(e.Buy(crown));
            Assert.IsTrue(e.Buy(hat));
            Assert.IsTrue(e.Buy(bow));
            Assert.IsTrue(e.IsEquipped("straw_hat"));
            Assert.IsFalse(e.IsEquipped("flower_crown"), "same slot replaced");
            Assert.IsTrue(e.IsEquipped("bow_tie"));
            Assert.AreEqual(5000 - crown.Price - hat.Price - bow.Price, e.Coins);
            Assert.IsTrue(e.Buy(hat));
            Assert.AreEqual(5000 - crown.Price - hat.Price - bow.Price, e.Coins, "re-buy is free");
        }

        [Test]
        public void Interstitial_PolicyRespectsAllRules()
        {
            var d = new SaveData { totalCompleted = 10, completedSinceInterstitial = 4, sessions = 3 };
            long now = 1_000_000;
            Assert.IsTrue(InterstitialPolicy.ShouldShow(d, now, 1000));
            d.removeAds = true;
            Assert.IsFalse(InterstitialPolicy.ShouldShow(d, now, 1000), "remove ads");
            d.removeAds = false;
            d.totalCompleted = 7;
            Assert.IsFalse(InterstitialPolicy.ShouldShow(d, now, 1000), "too early in the game");
            d.totalCompleted = 10;
            d.completedSinceInterstitial = 3;
            Assert.IsFalse(InterstitialPolicy.ShouldShow(d, now, 1000), "not enough levels since last");
            d.completedSinceInterstitial = 4;
            d.lastInterstitialUtc = now - 60;
            Assert.IsFalse(InterstitialPolicy.ShouldShow(d, now, 1000), "cooldown");
            d.lastInterstitialUtc = 0;
            d.lastRewardedUtc = now - 30;
            Assert.IsFalse(InterstitialPolicy.ShouldShow(d, now, 1000), "right after rewarded");
            d.lastRewardedUtc = 0;
            d.sessions = 1;
            Assert.IsFalse(InterstitialPolicy.ShouldShow(d, now, 60), "first session grace");
            Assert.IsTrue(InterstitialPolicy.ShouldShow(d, now, 400));
        }

        [Test, Timeout(1800000)]
        public void AllShippedLevels_ParseValidateAndHaveScores()
        {
            var assets = Resources.LoadAll<TextAsset>("Levels");
            Assert.AreEqual(500, assets.Length, "expected 10 worlds x 50 levels");
            var items = new System.Collections.Generic.List<(string name, string text)>();
            foreach (var a in assets) items.Add((a.name, a.text));
            var errors = new System.Collections.Concurrent.ConcurrentBag<string>();
            System.Threading.Tasks.Parallel.ForEach(items, it =>
            {
                try
                {
                    var lvl = LevelParser.Parse(it.text);
                    if (lvl.Optimal <= 0) { errors.Add(it.name + " optimal not set"); return; }
                    if (lvl.Par < lvl.Optimal) errors.Add(it.name + " par below optimal");
                    var rep = LevelValidator.Validate(lvl, 2000000);
                    if (!rep.Ok) errors.Add(lvl.Id + ": " + string.Join("; ", rep.Errors));
                    else if (lvl.Optimal != rep.Solve.Optimal) errors.Add(lvl.Id + " stored optimal is stale");
                }
                catch (Exception e) { errors.Add(it.name + ": " + e.Message); }
            });
            Assert.IsEmpty(errors, string.Join(" | ", errors));
        }
    }
}
