using System;
using System.Collections.Generic;

namespace BunnyTrail
{
    public enum RewardKind { Coins, Hints, SpinTokens, PassCarrots, Cosmetic }

    public struct Reward
    {
        public RewardKind Kind;
        public int Amount;
        public string Cosmetic;

        public static Reward Coins(int n) => new Reward { Kind = RewardKind.Coins, Amount = n };
        public static Reward Hints(int n) => new Reward { Kind = RewardKind.Hints, Amount = n };
        public static Reward Spins(int n) => new Reward { Kind = RewardKind.SpinTokens, Amount = n };
        public static Reward Carrots(int n) => new Reward { Kind = RewardKind.PassCarrots, Amount = n };
        public static Reward Outfit(string id) => new Reward { Kind = RewardKind.Cosmetic, Amount = 1, Cosmetic = id };

        public string Icon => Kind == RewardKind.Coins ? "coin" : Kind == RewardKind.Hints ? "bulb" : Kind == RewardKind.SpinTokens ? "wheel_hub"
            : Kind == RewardKind.PassCarrots ? "carrot_token" : "pass_badge";

        public string Label
        {
            get
            {
                switch (Kind)
                {
                    case RewardKind.Coins: return Amount + " coins";
                    case RewardKind.Hints: return Amount == 1 ? "1 hint" : Amount + " hints";
                    case RewardKind.SpinTokens: return Amount == 1 ? "1 spin" : Amount + " spins";
                    case RewardKind.PassCarrots: return Amount + " carrots";
                    default: return Economy.FindCosmetic(Cosmetic)?.Name ?? "Outfit";
                }
            }
        }

        public string Short => Kind == RewardKind.Cosmetic ? "Outfit" : (Kind == RewardKind.Coins ? "" : "x") + Amount;
    }

    public sealed class PassTier
    {
        public int Index;        // 0-based
        public int Needed;       // cumulative carrots
        public Reward Free;
        public Reward Golden;
    }

    /// <summary>
    /// Daily sign-in calendar, lucky wheel, monthly Garden Pass, bonus chests and level skips.
    /// Pure game logic on top of SaveData; UI and ads live elsewhere.
    /// </summary>
    public sealed class Rewards
    {
        // ------------------------------------------------------------------ tuning
        public static readonly Reward[] Calendar =
        {
            Reward.Coins(30), Reward.Hints(1), Reward.Coins(50), Reward.Spins(1), Reward.Coins(75), Reward.Hints(2), Reward.Coins(150),
        };
        public const int CalendarDay7Hints = 3;   // day 7 chest also contains hints

        public static readonly Reward[] Wheel =
        {
            Reward.Coins(25), Reward.Hints(1), Reward.Coins(50), Reward.Coins(10),
            Reward.Hints(2), Reward.Coins(100), Reward.Coins(15), Reward.Hints(3),
        };
        public static readonly int[] WheelWeights = { 22, 16, 14, 20, 8, 4, 14, 2 };
        public const int AdSpinsPerDay = 3;

        public const int SeasonDays = 30;
        public const int CarrotsPerTier = 15;
        public const int CarrotsLevel = 3, CarrotsThreeStars = 2, CarrotsAd = 4, CarrotsDaily = 5, CarrotsSpin = 2;
        public const int CarrotsVideo = 10, CarrotVideosPerDay = 5;
        public const string GoldenCrown = "gold_crown";

        public const int ChestEvery = 5;
        public static readonly Reward ChestSmall = Reward.Coins(20);
        public static readonly Reward ChestBigCoins = Reward.Coins(60);
        public static readonly Reward ChestBigHints = Reward.Hints(1);

        public static readonly List<PassTier> Tiers = BuildTiers();

        static List<PassTier> BuildTiers()
        {
            var list = new List<PassTier>();
            for (int i = 0; i < 20; i++)
            {
                Reward free, gold;
                int n = i + 1;
                if (n % 5 == 0) free = Reward.Hints(n == 20 ? 3 : 1);
                else if (n % 4 == 0) free = Reward.Spins(1);
                else free = Reward.Coins(15 + n * 3);

                if (n == 20) gold = Reward.Outfit(GoldenCrown);
                else if (n % 5 == 0) gold = Reward.Hints(3);
                else if (n % 3 == 0) gold = Reward.Spins(2);
                else gold = Reward.Coins(60 + n * 6);
                list.Add(new PassTier { Index = i, Needed = n * CarrotsPerTier, Free = free, Golden = gold });
            }
            return list;
        }

        // ------------------------------------------------------------------ state
        readonly SaveService _save;
        readonly Economy _economy;
        public event Action Changed;
        public Func<int, int> RandomInt = max => UnityEngine.Random.Range(0, max);

        public Rewards(SaveService save, Economy economy)
        {
            _save = save;
            _economy = economy;
            RefreshSeason();
        }

        SaveData D => _save.Data;
        void Commit() { _save.Save(); Changed?.Invoke(); }

        public void Grant(Reward r, int multiplier = 1)
        {
            int n = r.Amount * Math.Max(1, multiplier);
            switch (r.Kind)
            {
                case RewardKind.Coins: _economy.AddCoins(n); break;
                case RewardKind.Hints: _economy.AddHints(n); break;
                case RewardKind.SpinTokens: D.spinTokens += n; break;
                case RewardKind.PassCarrots: AddCarrots(n, false); break;
                case RewardKind.Cosmetic: _economy.GrantCosmetic(r.Cosmetic); break;
            }
            Commit();
        }

        // ------------------------------------------------------------------ daily calendar

        long Today => Clock.LocalDay;

        /// <summary>0..6 — the calendar day that would be claimed today.</summary>
        public int CalendarIndex
        {
            get
            {
                if (D.calendarLastDay == Today) return (D.calendarIndex + 6) % 7; // already claimed: show today's slot
                bool streakAlive = D.calendarLastDay == Today - 1;
                return streakAlive ? D.calendarIndex % 7 : 0;
            }
        }

        public bool CalendarAvailable => D.calendarLastDay != Today;

        /// <summary>Claim today's calendar reward. Golden Pass holders always get double.</summary>
        public Reward[] ClaimCalendar(bool doubled)
        {
            if (!CalendarAvailable) return Array.Empty<Reward>();
            int idx = CalendarIndex;
            int mult = (doubled ? 2 : 1) * (GoldenActive ? 2 : 1);
            var got = new List<Reward> { Calendar[idx] };
            if (idx == 6) got.Add(Reward.Hints(CalendarDay7Hints));
            foreach (var r in got) Grant(r, mult);
            D.calendarIndex = (idx + 1) % 7;
            D.calendarLastDay = Today;
            AddCarrots(CarrotsDaily, false);
            Commit();
            var shown = new List<Reward>();
            foreach (var r in got) shown.Add(new Reward { Kind = r.Kind, Amount = r.Amount * mult, Cosmetic = r.Cosmetic });
            return shown.ToArray();
        }

        // ------------------------------------------------------------------ lucky wheel

        void RollWheelDay()
        {
            if (D.wheelDay != Today) { D.wheelDay = Today; D.wheelFreeUsed = false; D.wheelAdSpins = 0; }
        }

        public bool FreeSpinAvailable { get { RollWheelDay(); return !D.wheelFreeUsed; } }
        public int AdSpinsLeft { get { RollWheelDay(); return Math.Max(0, AdSpinsPerDay - D.wheelAdSpins); } }
        public int SpinTokens => D.spinTokens;
        public bool AnySpinWithoutAd => FreeSpinAvailable || D.spinTokens > 0;

        public int PickWheelSegment()
        {
            int total = 0;
            foreach (var w in WheelWeights) total += w;
            int r = RandomInt(total);
            for (int i = 0; i < WheelWeights.Length; i++)
            {
                r -= WheelWeights[i];
                if (r < 0) return i;
            }
            return 0;
        }

        public enum SpinSource { Free, Token, Ad }

        /// <summary>Consume a spin of the given kind, pick the segment and grant it. Returns -1 if not allowed.</summary>
        public int Spin(SpinSource source)
        {
            RollWheelDay();
            switch (source)
            {
                case SpinSource.Free: if (D.wheelFreeUsed) return -1; D.wheelFreeUsed = true; break;
                case SpinSource.Token: if (D.spinTokens <= 0) return -1; D.spinTokens--; break;
                default: if (D.wheelAdSpins >= AdSpinsPerDay) return -1; D.wheelAdSpins++; break;
            }
            int seg = PickWheelSegment();
            Grant(Wheel[seg]);
            AddCarrots(CarrotsSpin, false);
            Commit();
            return seg;
        }

        // ------------------------------------------------------------------ Garden Pass (30-day seasons)

        long FirstDay => D.firstLaunchUtc > 0 ? (long)(DateTimeOffset.FromUnixTimeSeconds(D.firstLaunchUtc).ToLocalTime().Date - new DateTime(1970, 1, 1)).TotalDays : Today;
        public int SeasonIndex => (int)Math.Max(0, (Today - FirstDay) / SeasonDays);
        public int SeasonDaysLeft => SeasonDays - (int)((Today - FirstDay) % SeasonDays);

        public void RefreshSeason()
        {
            int s = SeasonIndex;
            if (D.passSeason == s) return;
            D.passSeason = s;
            D.passCarrots = 0;
            D.passClaimedFree.Clear();
            D.passClaimedGolden.Clear();
            _save.Save();
        }

        public bool GoldenActive => D.passGoldenSeason >= 0 && D.passGoldenSeason == SeasonIndex;
        public int Carrots => D.passCarrots;
        public int TierReached
        {
            get
            {
                int t = 0;
                foreach (var tier in Tiers) if (D.passCarrots >= tier.Needed) t = tier.Index + 1;
                return t;
            }
        }

        public void AddCarrots(int n, bool commit = true)
        {
            RefreshSeason();
            int max = Tiers[Tiers.Count - 1].Needed;
            D.passCarrots = Math.Min(max, D.passCarrots + n);
            if (commit) Commit();
        }

        public bool CanClaim(PassTier t, bool golden)
        {
            if (D.passCarrots < t.Needed) return false;
            if (golden && !GoldenActive) return false;
            return !(golden ? D.passClaimedGolden : D.passClaimedFree).Contains(t.Index);
        }

        public bool IsClaimed(PassTier t, bool golden) => (golden ? D.passClaimedGolden : D.passClaimedFree).Contains(t.Index);

        public bool Claim(PassTier t, bool golden)
        {
            if (!CanClaim(t, golden)) return false;
            (golden ? D.passClaimedGolden : D.passClaimedFree).Add(t.Index);
            Grant(golden ? t.Golden : t.Free);
            return true;
        }

        public int ClaimAll()
        {
            int n = 0;
            foreach (var t in Tiers)
            {
                if (Claim(t, false)) n++;
                if (Claim(t, true)) n++;
            }
            return n;
        }

        public int Claimable
        {
            get
            {
                int n = 0;
                foreach (var t in Tiers) { if (CanClaim(t, false)) n++; if (CanClaim(t, true)) n++; }
                return n;
            }
        }

        public void ActivateGolden()
        {
            RefreshSeason();
            D.passGoldenSeason = SeasonIndex;
            Commit();
        }

        void RollCarrotVideoDay()
        {
            if (D.carrotVideoDay != Today) { D.carrotVideoDay = Today; D.carrotVideos = 0; }
        }

        public int CarrotVideosLeft { get { RollCarrotVideoDay(); return Math.Max(0, CarrotVideosPerDay - D.carrotVideos); } }

        public bool GrantCarrotVideo()
        {
            RollCarrotVideoDay();
            if (D.carrotVideos >= CarrotVideosPerDay) return false;
            D.carrotVideos++;
            AddCarrots(CarrotsVideo);
            return true;
        }

        /// <summary>Any rewarded video completed anywhere also grows the pass a little.</summary>
        public void OnRewardedVideo() => AddCarrots(CarrotsAd);

        // ------------------------------------------------------------------ levels: carrots & bonus chest

        public void OnLevelCompleted(int stars)
        {
            AddCarrots(CarrotsLevel + (stars >= 3 ? CarrotsThreeStars : 0), false);
            D.chestProgress = Math.Min(ChestEvery, D.chestProgress + 1);
            Commit();
        }

        public bool ChestReady => D.chestProgress >= ChestEvery;
        public int ChestProgress => D.chestProgress;

        public Reward[] OpenChest(bool big)
        {
            if (!ChestReady) return Array.Empty<Reward>();
            D.chestProgress = 0;
            var got = big ? new[] { ChestBigCoins, ChestBigHints } : new[] { ChestSmall };
            foreach (var r in got) Grant(r);
            Commit();
            return got;
        }

        /// <summary>Anything on the home screen worth a red dot?</summary>
        public bool HomeAttention => CalendarAvailable || AnySpinWithoutAd || Claimable > 0;
    }
}
