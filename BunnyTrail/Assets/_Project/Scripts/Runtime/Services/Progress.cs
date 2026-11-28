using System.Collections.Generic;
using BunnyTrail.Core;
using UnityEngine;

namespace BunnyTrail
{
    public sealed class WorldInfo
    {
        public int Index;
        public string Name;
        public string Theme;   // meadow / forest
        public string Music;
        public int StarsToUnlock;
        public readonly List<LevelEntry> Levels = new List<LevelEntry>();
    }

    public sealed class LevelEntry
    {
        public WorldInfo World;
        public int GlobalIndex;   // 0-based across all worlds
        public int Number;        // 1-based within world
        public string Path;
        LevelDef _def;
        public string Id => World.Index + 1 + "-" + Number;

        public LevelDef Def
        {
            get
            {
                if (_def == null)
                {
                    var ta = Resources.Load<TextAsset>(Path);
                    _def = LevelParser.Parse(ta.text);
                }
                return _def;
            }
        }
    }

    /// <summary>Level catalog + unlock rules.</summary>
    public sealed class Progress
    {
        public readonly List<WorldInfo> Worlds = new List<WorldInfo>();
        public readonly List<LevelEntry> All = new List<LevelEntry>();
        readonly SaveService _save;

        public Progress(SaveService save)
        {
            _save = save;
            var worlds = new (string name, string theme)[]
            {
                ("Sunny Meadow", "meadow"), ("Enchanted Forest", "forest"), ("Mushroom Valley", "mushroom"),
                ("Autumn Woods", "autumn"), ("Frozen Hills", "frozen"), ("Blossom Orchard", "orchard"),
                ("Sunny Shore", "beach"), ("Starlight Garden", "night"), ("Candy Garden", "candy"), ("Carrot Kingdom", "kingdom"),
            };
            int before = 0;
            for (int i = 0; i < worlds.Length; i++)
            {
                // Unlock: previous world finished and an average of ~1.6 stars over all earlier levels.
                int stars = Mathf.FloorToInt(before * 1.6f);
                AddWorld(worlds[i].name, worlds[i].theme, "music_" + worlds[i].theme, stars, "Levels/W" + (i + 1));
                before += Worlds[i].Levels.Count;
            }
        }

        void AddWorld(string name, string theme, string music, int stars, string folder)
        {
            var w = new WorldInfo { Index = Worlds.Count, Name = name, Theme = theme, Music = music, StarsToUnlock = stars };
            var assets = Resources.LoadAll<TextAsset>(folder);
            var names = new List<string>();
            foreach (var a in assets) names.Add(a.name);
            names.Sort(System.StringComparer.Ordinal);
            foreach (var n in names)
            {
                var e = new LevelEntry { World = w, Number = w.Levels.Count + 1, GlobalIndex = All.Count, Path = folder + "/" + n };
                w.Levels.Add(e);
                All.Add(e);
            }
            Worlds.Add(w);
        }

        SaveData D => _save.Data;

        public int Stars(LevelEntry e) => D.StarsOf(e.Id);
        public bool IsCompleted(LevelEntry e) => D.IsCompleted(e.Id);

        public int StarsInWorld(WorldInfo w)
        {
            int s = 0;
            foreach (var e in w.Levels) s += Stars(e);
            return s;
        }

        public int TotalStars()
        {
            int s = 0;
            foreach (var w in Worlds) s += StarsInWorld(w);
            return s;
        }

        public int CompletedInWorld(WorldInfo w)
        {
            int n = 0;
            foreach (var e in w.Levels) if (IsCompleted(e)) n++;
            return n;
        }

        public bool IsWorldComplete(WorldInfo w) => w.Levels.Count > 0 && CompletedInWorld(w) == w.Levels.Count;

        /// <summary>World unlocked when previous world is fully completed and enough stars are collected.</summary>
        public bool IsWorldUnlocked(WorldInfo w)
        {
            if (w.Index == 0) return true;
            var prev = Worlds[w.Index - 1];
            return IsWorldComplete(prev) && TotalStars() >= w.StarsToUnlock;
        }

        public string WorldLockReason(WorldInfo w)
        {
            if (IsWorldUnlocked(w)) return null;
            var prev = Worlds[w.Index - 1];
            if (!IsWorldComplete(prev)) return "Finish " + prev.Name + " to open this world.";
            return "Collect " + w.StarsToUnlock + " stars to open this world (you have " + TotalStars() + ").";
        }

        public bool IsUnlocked(LevelEntry e)
        {
            if (!IsWorldUnlocked(e.World)) return false;
            if (e.Number == 1) return true;
            return IsCompleted(e.World.Levels[e.Number - 2]);
        }

        public LevelEntry Next(LevelEntry e) => e.GlobalIndex + 1 < All.Count ? All[e.GlobalIndex + 1] : null;

        /// <summary>The first unlocked, uncompleted level (or the last level).</summary>
        public LevelEntry Current()
        {
            foreach (var e in All)
                if (IsUnlocked(e) && !IsCompleted(e)) return e;
            for (int i = All.Count - 1; i >= 0; i--)
                if (IsUnlocked(All[i])) return All[i];
            return All.Count > 0 ? All[0] : null;
        }

        /// <summary>Skip a level with a rewarded video: it counts as completed with one star (no coins).</summary>
        public void Skip(LevelEntry e)
        {
            var r = D.Record(e.Id, true);
            if (r.stars < 1) r.stars = 1;
            if (!D.skipped.Contains(e.Id)) D.skipped.Add(e.Id);
            _save.Save();
        }

        /// <summary>Record a completion. Returns previous stars.</summary>
        public int Record(LevelEntry e, int stars, int moves)
        {
            var r = D.Record(e.Id, true);
            int prev = r.stars;
            if (stars > r.stars) r.stars = stars;
            if (r.best == 0 || moves < r.best) r.best = moves;
            D.totalCompleted++;
            _save.Save();
            return prev;
        }
    }
}
