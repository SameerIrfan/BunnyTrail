using System;
using System.IO;
using NUnit.Framework;

namespace BunnyTrail.Tests
{
    public class RewardsTests
    {
        string _dir;
        SaveService _save;
        Economy _eco;
        Rewards _rw;
        DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            Clock.Now = () => _now;
            _dir = Path.Combine(Path.GetTempPath(), "bt_rw_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _save = new SaveService(_dir);
            _save.Load();
            _eco = new Economy(_save);
            _rw = new Rewards(_save, _eco);
        }

        [TearDown]
        public void TearDown()
        {
            Clock.Now = () => DateTime.UtcNow;
            try { Directory.Delete(_dir, true); } catch { }
        }

        void NextDay(int days = 1) => _now = _now.AddDays(days);

        [Test]
        public void Calendar_StreakAdvancesAndCannotDoubleClaim()
        {
            int coins = _eco.Coins;
            Assert.IsTrue(_rw.CalendarAvailable);
            Assert.AreEqual(0, _rw.CalendarIndex);
            _rw.ClaimCalendar(false);
            Assert.AreEqual(coins + 30, _eco.Coins);
            Assert.IsFalse(_rw.CalendarAvailable);
            Assert.AreEqual(0, _rw.ClaimCalendar(false).Length, "second claim the same day gives nothing");
            NextDay();
            Assert.AreEqual(1, _rw.CalendarIndex);
            int hints = _eco.Hints;
            _rw.ClaimCalendar(true);
            Assert.AreEqual(hints + 2, _eco.Hints, "day 2 = 1 hint, doubled by video");
        }

        [Test]
        public void Calendar_MissingADayRestarts_Day7Wraps()
        {
            _rw.ClaimCalendar(false);
            NextDay(2);
            Assert.AreEqual(0, _rw.CalendarIndex, "missed a day: back to day 1");
            for (int d = 0; d < 7; d++) { _rw.ClaimCalendar(false); NextDay(); }
            Assert.AreEqual(0, _rw.CalendarIndex, "after day 7 the week starts again");
        }

        [Test]
        public void Calendar_Day7GivesChestWithHints()
        {
            for (int d = 0; d < 6; d++) { _rw.ClaimCalendar(false); NextDay(); }
            Assert.AreEqual(6, _rw.CalendarIndex);
            int hints = _eco.Hints, coins = _eco.Coins;
            var got = _rw.ClaimCalendar(false);
            Assert.AreEqual(2, got.Length);
            Assert.AreEqual(coins + 150, _eco.Coins);
            Assert.AreEqual(hints + Rewards.CalendarDay7Hints, _eco.Hints);
        }

        [Test]
        public void Wheel_FreeOncePerDay_AdSpinsCapped_TokensWork()
        {
            _rw.RandomInt = max => 0; // always segment 0 (25 coins)
            Assert.IsTrue(_rw.FreeSpinAvailable);
            Assert.AreEqual(0, _rw.Spin(Rewards.SpinSource.Free));
            Assert.IsFalse(_rw.FreeSpinAvailable);
            Assert.AreEqual(-1, _rw.Spin(Rewards.SpinSource.Free));
            for (int i = 0; i < Rewards.AdSpinsPerDay; i++) Assert.AreEqual(0, _rw.Spin(Rewards.SpinSource.Ad));
            Assert.AreEqual(-1, _rw.Spin(Rewards.SpinSource.Ad), "ad spins capped per day");
            Assert.AreEqual(-1, _rw.Spin(Rewards.SpinSource.Token), "no tokens yet");
            _rw.Grant(Reward.Spins(1));
            Assert.AreEqual(0, _rw.Spin(Rewards.SpinSource.Token));
            NextDay();
            Assert.IsTrue(_rw.FreeSpinAvailable);
            Assert.AreEqual(Rewards.AdSpinsPerDay, _rw.AdSpinsLeft);
        }

        [Test]
        public void Wheel_WeightsMapToSegments()
        {
            int total = 0;
            foreach (var w in Rewards.WheelWeights) total += w;
            _rw.RandomInt = max => { Assert.AreEqual(total, max); return total - 1; };
            Assert.AreEqual(Rewards.Wheel.Length - 1, _rw.PickWheelSegment());
            _rw.RandomInt = max => Rewards.WheelWeights[0];
            Assert.AreEqual(1, _rw.PickWheelSegment());
            Assert.AreEqual(Rewards.Wheel.Length, Rewards.WheelWeights.Length);
        }

        [Test]
        public void Pass_TiersClaimFreeAndGoldenOnlyWhenActive()
        {
            var t1 = Rewards.Tiers[0];
            Assert.IsFalse(_rw.CanClaim(t1, false));
            _rw.AddCarrots(t1.Needed);
            Assert.IsTrue(_rw.CanClaim(t1, false));
            Assert.IsFalse(_rw.CanClaim(t1, true), "golden track locked");
            Assert.IsTrue(_rw.Claim(t1, false));
            Assert.IsFalse(_rw.Claim(t1, false), "no double claim");
            _rw.ActivateGolden();
            Assert.IsTrue(_rw.GoldenActive);
            Assert.AreEqual(1, _rw.ClaimAll());
            Assert.IsTrue(InterstitialPolicyBlocks(), "Golden Pass removes interstitials");
        }

        bool InterstitialPolicyBlocks()
        {
            var d = _save.Data;
            d.totalCompleted = 20; d.completedSinceInterstitial = 10; d.sessions = 5;
            d.lastInterstitialUtc = 0; d.lastRewardedUtc = 0;
            return !InterstitialPolicy.ShouldShow(d, Clock.UtcSeconds, 9999);
        }

        [Test]
        public void Pass_FinalGoldenTierGivesCrown_AndSeasonResets()
        {
            _rw.ActivateGolden();
            _rw.AddCarrots(10000);
            Assert.AreEqual(Rewards.Tiers.Count, _rw.TierReached);
            _rw.ClaimAll();
            Assert.IsTrue(_eco.Owns(Rewards.GoldenCrown));
            Assert.IsTrue(_eco.IsEquipped(Rewards.GoldenCrown));
            NextDay(Rewards.SeasonDays);
            _rw.RefreshSeason();
            Assert.AreEqual(0, _rw.Carrots, "new season starts from zero");
            Assert.IsFalse(_rw.GoldenActive, "golden pass lasts one season");
            Assert.IsTrue(_eco.Owns(Rewards.GoldenCrown), "outfits are kept forever");
            Assert.IsFalse(InterstitialPolicyBlocks());
        }

        [Test]
        public void Pass_CarrotsFromLevelsVideosAndDailyCap()
        {
            _rw.OnLevelCompleted(3);
            Assert.AreEqual(Rewards.CarrotsLevel + Rewards.CarrotsThreeStars, _rw.Carrots);
            for (int i = 0; i < Rewards.CarrotVideosPerDay; i++) Assert.IsTrue(_rw.GrantCarrotVideo());
            Assert.IsFalse(_rw.GrantCarrotVideo(), "carrot videos capped per day");
            NextDay();
            Assert.AreEqual(Rewards.CarrotVideosPerDay, _rw.CarrotVideosLeft);
        }

        [Test]
        public void Chest_EveryFiveLevels()
        {
            for (int i = 0; i < Rewards.ChestEvery - 1; i++) _rw.OnLevelCompleted(1);
            Assert.IsFalse(_rw.ChestReady);
            _rw.OnLevelCompleted(1);
            Assert.IsTrue(_rw.ChestReady);
            int coins = _eco.Coins, hints = _eco.Hints;
            Assert.AreEqual(2, _rw.OpenChest(true).Length);
            Assert.AreEqual(coins + Rewards.ChestBigCoins.Amount, _eco.Coins);
            Assert.AreEqual(hints + 1, _eco.Hints);
            Assert.IsFalse(_rw.ChestReady);
            Assert.AreEqual(0, _rw.OpenChest(false).Length);
        }

        [Test]
        public void GoldenCrown_CannotBeBoughtWithCoins()
        {
            _save.Data.coins = 100000;
            Assert.IsFalse(_eco.Buy(Economy.FindCosmetic(Rewards.GoldenCrown)));
        }
    }
}
