using System;
using System.Collections.Generic;

namespace BunnyTrail
{
    public sealed class Cosmetic
    {
        public string Id;
        public string Name;
        public string Sprite;
        public string Slot; // head, neck, back
        public int Price;
    }

    /// <summary>Coins, hints, rewards and cosmetics (all values from WORKFLOW Appendix B).</summary>
    public sealed class Economy
    {
        public const int StartCoins = 100;
        public const int StartHints = 3;
        public const int HintCost = 40;
        public const int UndoPackCost = 20;
        public const int UndoPack = 5;
        public const int UndosPerLevel = 5;
        public const int FreeCoinsReward = 30;
        public const int FreeCoinsPerDay = 5;
        public const int DailyGift = 25;
        public const int WorldCompleteBonus = 200;
        public const int VictoryVideoMultiplier = 3;
        public const int RemoveAdsBonus = 500;
        public static readonly int[] StarCoins = { 0, 10, 15, 20 };

        public static readonly List<Cosmetic> Cosmetics = new List<Cosmetic>
        {
            new Cosmetic { Id = "flower_crown", Name = "Flower Crown", Sprite = "cos_flower_crown", Slot = "head", Price = 300 },
            new Cosmetic { Id = "bow_tie", Name = "Blue Bow Tie", Sprite = "cos_bow_tie", Slot = "neck", Price = 350 },
            new Cosmetic { Id = "scarf", Name = "Cosy Scarf", Sprite = "cos_scarf", Slot = "neck", Price = 450 },
            new Cosmetic { Id = "straw_hat", Name = "Straw Hat", Sprite = "cos_straw_hat", Slot = "head", Price = 500 },
            new Cosmetic { Id = "acorn_cap", Name = "Acorn Cap", Sprite = "cos_acorn_cap", Slot = "head", Price = 650 },
            new Cosmetic { Id = "carrot_pack", Name = "Carrot Backpack", Sprite = "cos_carrot_pack", Slot = "back", Price = 800 },
            new Cosmetic { Id = Rewards.GoldenCrown, Name = "Golden Crown", Sprite = "cos_gold_crown", Slot = "head", Price = -1 },
        };

        public static Cosmetic FindCosmetic(string id) => Cosmetics.Find(c => c.Id == id);

        readonly SaveService _save;
        public event Action Changed;

        public Economy(SaveService save) { _save = save; }

        SaveData D => _save.Data;
        public int Coins => D.coins;
        public int Hints => D.hints;

        void Commit() { _save.Save(); Changed?.Invoke(); }

        public void AddCoins(int n) { if (n <= 0) return; D.coins += n; Commit(); }

        public bool SpendCoins(int n)
        {
            if (n < 0 || D.coins < n) return false;
            D.coins -= n;
            Commit();
            return true;
        }

        public void AddHints(int n) { if (n <= 0) return; D.hints += n; Commit(); }

        public bool UseHint()
        {
            if (D.hints <= 0) return false;
            D.hints--;
            Commit();
            return true;
        }

        public bool BuyHint() => SpendCoins(HintCost);

        /// <summary>Coins earned for a result, accounting for previous best stars (only improvements pay).</summary>
        public static int CoinsForResult(int previousStars, int newStars)
        {
            if (newStars <= previousStars) return 0;
            return StarCoins[newStars] - StarCoins[previousStars];
        }

        // ---------------- daily gift ----------------
        public bool DailyAvailable => D.dailyDay != Clock.LocalDay;

        public int ClaimDaily(bool doubled)
        {
            if (!DailyAvailable) return 0;
            long today = Clock.LocalDay;
            D.dailyStreak = D.dailyDay == today - 1 ? D.dailyStreak + 1 : 1;
            D.dailyDay = today;
            int amount = DailyGift * (doubled ? 2 : 1);
            D.coins += amount;
            Commit();
            return amount;
        }

        // ---------------- free coins (rewarded) ----------------
        public int FreeCoinsLeft
        {
            get
            {
                if (D.freeCoinsDay != Clock.LocalDay) return FreeCoinsPerDay;
                return Math.Max(0, FreeCoinsPerDay - D.freeCoinsToday);
            }
        }

        public void GrantFreeCoins()
        {
            if (D.freeCoinsDay != Clock.LocalDay) { D.freeCoinsDay = Clock.LocalDay; D.freeCoinsToday = 0; }
            if (D.freeCoinsToday >= FreeCoinsPerDay) return;
            D.freeCoinsToday++;
            D.coins += FreeCoinsReward;
            Commit();
        }

        // ---------------- cosmetics ----------------
        public bool Owns(string id) => D.owned.Contains(id);

        /// <summary>Give a cosmetic for free (pass reward) and wear it.</summary>
        public void GrantCosmetic(string id)
        {
            var c = FindCosmetic(id);
            if (c == null) return;
            if (!D.owned.Contains(id)) D.owned.Add(id);
            Equip(c, true);
        }
        public bool IsEquipped(string id) => D.equipped.Contains(id);

        public bool Buy(Cosmetic c)
        {
            if (Owns(c.Id)) return true;
            if (c.Price < 0 || D.coins < c.Price) return false;
            D.coins -= c.Price;
            D.owned.Add(c.Id);
            Equip(c, true);
            return true;
        }

        public void Equip(Cosmetic c, bool on)
        {
            if (!Owns(c.Id)) return;
            D.equipped.RemoveAll(e => { var o = FindCosmetic(e); return o == null || o.Slot == c.Slot; });
            if (on) D.equipped.Add(c.Id);
            Commit();
        }

        public List<string> EquippedSprites()
        {
            var list = new List<string>();
            foreach (var id in D.equipped)
            {
                var c = FindCosmetic(id);
                if (c != null) list.Add(c.Sprite);
            }
            return list;
        }
    }
}
