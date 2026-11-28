using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BunnyTrail.Core;

/// <summary>
/// Design assistant: takes a template (terrain, rabbit, carrot, optional fixed objects) and a bag of objects
/// to place, then hill-climbs placements to find puzzles whose optimal solution length is close to a target
/// and which use as many of the objects as possible. Output is candidate level text for human curation.
///
///   gen <template.txt> <target> [iterations] [seed] [restarts]
/// Template header:  bag: 2=log2h 1=log3v B=2 A=1 ...  (see ParseBag)
/// </summary>
static class Generator
{
    internal sealed class Item
    {
        public char Code;     // 'L' log, or grid char B O H V P T K A
        public int Len = 1;
        public bool Horizontal = true;
        public int X, Y;
        public bool Fixed;
    }

    public static int Run(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("gen <template> <target> [iterations] [seed] [restarts]"); return 2; }
        var text = File.ReadAllText(args[0]);
        int target = int.Parse(args[1]);
        int iters = args.Length > 2 ? int.Parse(args[2]) : 400;
        int seed = args.Length > 3 ? int.Parse(args[3]) : Environment.TickCount;
        int restarts = args.Length > 4 ? int.Parse(args[4]) : 6;

        var (header, rows) = Split(text);
        string bag = header.TryGetValue("bag", out var b) ? b : "";
        int h = rows.Count, w = rows[0].Length;
        var baseGrid = new char[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) baseGrid[y, x] = rows[y][x];
        var free = new List<(int x, int y)>();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (baseGrid[y, x] == '.') free.Add((x, y));
        // '?' marks cells that are free but may not hold generated objects
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (baseGrid[y, x] == '?') baseGrid[y, x] = '.';

        var spec = ParseBag(bag);
        var rng = new Random(seed);
        var results = new List<(double score, int opt, int used, string level)>();
        for (int r = 0; r < restarts; r++)
        {
            List<Item> best = null;
            double bestScore = double.MinValue;
            int bestOpt = 0, bestUsed = 0;
            for (int attempt = 0; attempt < 200 && best == null; attempt++)
            {
                var items = RandomPlacement(spec, baseGrid, free, rng);
                if (items == null) continue;
                var (s, opt, used) = Score(baseGrid, items, header, target);
                if (s > double.MinValue) { best = items; bestScore = s; bestOpt = opt; bestUsed = used; }
            }
            if (best == null) continue;
            for (int i = 0; i < iters; i++)
            {
                var cand = Mutate(best, baseGrid, free, rng);
                if (cand == null) continue;
                var (s, opt, used) = Score(baseGrid, cand, header, target);
                if (s >= bestScore)
                {
                    best = cand; bestScore = s; bestOpt = opt; bestUsed = used;
                }
            }
            results.Add((bestScore, bestOpt, bestUsed, Render(baseGrid, best, header)));
            Console.Error.WriteLine($"restart {r}: optimal={bestOpt} used={bestUsed} score={bestScore:0.0}");
        }
        foreach (var res in results.OrderByDescending(r => r.score).Take(3))
        {
            Console.WriteLine($"// optimal={res.opt} objectsUsed={res.used} score={res.score:0.0}");
            Console.WriteLine(res.level);
        }
        return 0;
    }

    static (Dictionary<string, string>, List<string>) Split(string text)
    {
        var header = new Dictionary<string, string>();
        var rows = new List<string>();
        bool grid = false;
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (!grid)
            {
                if (line.Trim().Length == 0) continue;
                int c = line.IndexOf(':');
                var k = line.Substring(0, c).Trim();
                if (k == "grid") { grid = true; continue; }
                header[k] = line.Substring(c + 1).Trim();
            }
            else
            {
                var r = line.Replace(" ", "");
                if (r.Length > 0) rows.Add(r);
            }
        }
        return (header, rows);
    }

    /// <summary>bag tokens: "B*2" crates, "A" acorn, "T" thorn, "K" cracked, "O" rock, "H","V","P" push rocks,
    /// "h2","h3","v2","v3" logs, "l2","l3" logs of random orientation.</summary>
    internal static List<Item> ParseBag(string bag)
    {
        var list = new List<Item>();
        foreach (var tok in bag.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = tok.Split('*');
            int n = parts.Length > 1 ? int.Parse(parts[1]) : 1;
            var t = parts[0];
            for (int i = 0; i < n; i++)
            {
                if (t.Length == 2 && "hvl".Contains(t[0]))
                    list.Add(new Item { Code = 'L', Len = t[1] - '0', Horizontal = t[0] == 'h' ? true : t[0] == 'v' ? false : (i % 2 == 0) });
                else list.Add(new Item { Code = t[0] });
            }
        }
        return list;
    }

    internal static List<Item> RandomPlacement(List<Item> spec, char[,] grid, List<(int x, int y)> free, Random rng)
    {
        var occ = new HashSet<(int, int)>();
        var items = new List<Item>();
        foreach (var s in spec)
        {
            var it = new Item { Code = s.Code, Len = s.Len, Horizontal = s.Horizontal };
            if (!Place(it, grid, free, occ, rng)) return null;
            items.Add(it);
        }
        return items;
    }

    static bool Place(Item it, char[,] grid, List<(int x, int y)> free, HashSet<(int, int)> occ, Random rng)
    {
        for (int tries = 0; tries < 60; tries++)
        {
            var (x, y) = free[rng.Next(free.Count)];
            bool ok = true;
            for (int k = 0; k < it.Len && ok; k++)
            {
                int cx = it.Horizontal ? x + k : x, cy = it.Horizontal ? y : y - k;
                if (cy < 0 || cx >= grid.GetLength(1) || grid[cy, cx] != '.' || occ.Contains((cx, cy))) ok = false;
            }
            if (!ok) continue;
            it.X = x; it.Y = y;
            for (int k = 0; k < it.Len; k++) occ.Add(it.Horizontal ? (x + k, y) : (x, y - k));
            return true;
        }
        return false;
    }

    internal static List<Item> Mutate(List<Item> items, char[,] grid, List<(int x, int y)> free, Random rng)
    {
        var copy = items.Select(i => new Item { Code = i.Code, Len = i.Len, Horizontal = i.Horizontal, X = i.X, Y = i.Y }).ToList();
        int n = rng.Next(1, 3);
        for (int m = 0; m < n; m++)
        {
            int idx = rng.Next(copy.Count);
            var occ = new HashSet<(int, int)>();
            for (int i = 0; i < copy.Count; i++)
                if (i != idx)
                    for (int k = 0; k < copy[i].Len; k++) occ.Add(copy[i].Horizontal ? (copy[i].X + k, copy[i].Y) : (copy[i].X, copy[i].Y - k));
            var it = copy[idx];
            if (it.Code == 'L' && rng.NextDouble() < 0.25) it.Horizontal = !it.Horizontal;
            if (!Place(it, grid, free, occ, rng)) return null;
        }
        return copy;
    }

    internal static string Render(char[,] grid, List<Item> items, Dictionary<string, string> header)
    {
        int h = grid.GetLength(0), w = grid.GetLength(1);
        var g = (char[,])grid.Clone();
        char logId = '1';
        foreach (var it in items)
        {
            char c = it.Code == 'L' ? logId++ : it.Code;
            for (int k = 0; k < it.Len; k++)
            {
                int cx = it.Horizontal ? it.X + k : it.X, cy = it.Horizontal ? it.Y : it.Y - k;
                g[cy, cx] = c;
            }
        }
        var sb = new StringBuilder();
        foreach (var kv in header) if (kv.Key != "bag") sb.Append(kv.Key).Append(": ").Append(kv.Value).Append('\n');
        sb.Append("grid:\n");
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++) { if (x > 0) sb.Append(' '); sb.Append(g[y, x]); }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    internal static (double, int, int) Score(char[,] grid, List<Item> items, Dictionary<string, string> header, int target)
    {
        LevelDef lvl;
        try { lvl = LevelParser.Parse(Render(grid, items, header)); }
        catch { return (double.MinValue, 0, 0); }
        var start = new BoardState(lvl);
        if (Pathfinder.HasPath(start)) return (double.MinValue, 0, 0);
        var res = Solver.Solve(start, 250000, 40);
        if (!res.Solved) return (double.MinValue, 0, 0);
        var used = new HashSet<int>(res.Solution.Select(a => a.Obj));
        int movable = 0;
        for (int i = 0; i < lvl.Objects.Count; i++) if (lvl.Objects[i].IsMovable || lvl.Objects[i].Kind == ObjKind.Acorn) movable++;
        int opt = res.Optimal;
        double s = -Math.Abs(opt - target) * 3.0 + used.Count * 1.5 - (movable - used.Count) * 2.0;
        // prefer more distinct first moves being wrong: count of legal first moves that lead to unsolvable is a plus (trap)
        return (s, opt, used.Count);
    }
}
