using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BunnyTrail
{
    [Serializable]
    public sealed class LevelRecord
    {
        public string id;
        public int stars;
        public int best;
    }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int coins = Economy.StartCoins;
        public int hints = Economy.StartHints;
        public List<LevelRecord> levels = new List<LevelRecord>();
        public List<string> owned = new List<string>();
        public List<string> equipped = new List<string>();
        public List<string> tutorials = new List<string>();
        public bool music = true;
        public bool sfx = true;
        public bool haptics = true;
        public bool removeAds;
        public long dailyDay = -1;        // day number of last daily gift claim
        public int dailyStreak;
        public long freeCoinsDay = -1;
        public int freeCoinsToday;
        public int completedSinceInterstitial;
        public int totalCompleted;
        public long lastInterstitialUtc;  // unix seconds
        public long lastRewardedUtc;
        public long firstLaunchUtc;
        public int sessions;

        // daily sign-in calendar
        public int calendarIndex;
        public long calendarLastDay = -1;
        // lucky wheel
        public long wheelDay = -1;
        public bool wheelFreeUsed;
        public int wheelAdSpins;
        public int spinTokens;
        // Garden Pass (30-day seasons)
        public int passSeason = -1;
        public int passCarrots;
        public List<int> passClaimedFree = new List<int>();
        public List<int> passClaimedGolden = new List<int>();
        public int passGoldenSeason = -1;
        public long carrotVideoDay = -1;
        public int carrotVideos;
        // bonus chest & skips
        public int chestProgress;
        public List<string> skipped = new List<string>();

        [NonSerialized] Dictionary<string, LevelRecord> _index;

        public LevelRecord Record(string id, bool create = false)
        {
            if (_index == null)
            {
                _index = new Dictionary<string, LevelRecord>();
                foreach (var r in levels) if (r != null && r.id != null) _index[r.id] = r;
            }
            if (_index.TryGetValue(id, out var rec)) return rec;
            if (!create) return null;
            rec = new LevelRecord { id = id };
            levels.Add(rec);
            _index[id] = rec;
            return rec;
        }

        public int StarsOf(string id) => Record(id)?.stars ?? 0;
        public bool IsCompleted(string id) => StarsOf(id) > 0;
    }

    /// <summary>Local JSON persistence with atomic writes and a backup copy.</summary>
    public sealed class SaveService
    {
        public SaveData Data { get; private set; }
        readonly string _path, _backup, _tmp;

        public SaveService(string dir = null)
        {
            dir = dir ?? Application.persistentDataPath;
            _path = Path.Combine(dir, "save.json");
            _backup = Path.Combine(dir, "save.bak");
            _tmp = Path.Combine(dir, "save.tmp");
        }

        public void Load()
        {
            Data = TryRead(_path);
            if (Data == null)
            {
                // Primary missing or corrupt: never let a corrupt file overwrite the good backup.
                try { if (File.Exists(_path)) File.Delete(_path); } catch { }
                Data = TryRead(_backup) ?? new SaveData();
            }
            Migrate(Data);
            if (Data.firstLaunchUtc == 0) Data.firstLaunchUtc = Clock.UtcSeconds;
            Data.sessions++;
            Save();
        }

        static SaveData TryRead(string p)
        {
            try
            {
                if (!File.Exists(p)) return null;
                var json = File.ReadAllText(p);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BT] Save read failed " + p + ": " + e.Message);
                return null;
            }
        }

        static void Migrate(SaveData d)
        {
            if (d.levels == null) d.levels = new List<LevelRecord>();
            if (d.owned == null) d.owned = new List<string>();
            if (d.equipped == null) d.equipped = new List<string>();
            if (d.tutorials == null) d.tutorials = new List<string>();
            if (d.passClaimedFree == null) d.passClaimedFree = new List<int>();
            if (d.passClaimedGolden == null) d.passClaimedGolden = new List<int>();
            if (d.skipped == null) d.skipped = new List<string>();
            if (d.coins < 0) d.coins = 0;
            if (d.hints < 0) d.hints = 0;
            d.version = SaveData.CurrentVersion;
        }

        public void Save()
        {
            if (Data == null) return;
            try
            {
                var json = JsonUtility.ToJson(Data);
                File.WriteAllText(_tmp, json);
                if (File.Exists(_path)) File.Copy(_path, _backup, true);
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(_tmp, _path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BT] Save failed: " + e.Message);
            }
        }

        public void ResetAll()
        {
            Data = new SaveData { firstLaunchUtc = Clock.UtcSeconds };
            Save();
        }
    }

    public static class Clock
    {
        /// <summary>Overridable for tests.</summary>
        public static Func<DateTime> Now = () => DateTime.UtcNow;
        public static long UtcSeconds => (long)(Now() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        public static long LocalDay => (long)(Now().ToLocalTime().Date - new DateTime(1970, 1, 1)).TotalDays;
        public static float Realtime => Time.realtimeSinceStartup;
    }
}
