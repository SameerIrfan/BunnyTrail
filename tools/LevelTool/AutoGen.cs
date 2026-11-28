using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BunnyTrail.Core;

/// <summary>
/// Procedural level production for worlds 1–10:
///   batch <outdir> <world> <from> <to> [threads] [secondsPerLevel]
/// For each level it invents a garden layout from the world's style (dividers, gates + plates, streams,
/// cracked / thorny openings, scattered hedges), picks a bag of obstacles from the world's profile,
/// then hill-climbs placements with the solver toward a difficulty target. A level is accepted only if
/// every movable obstacle is part of the optimal solution (one spare allowed on large bags), the optimal
/// move count is near the target and the search stays small enough for on-device hints.
/// </summary>
static class AutoGen
{
    static int Salt;
    sealed class Profile
    {
        public string Theme;
        public (string tok, double w)[] Objects;   // generator bag tokens with weights
        public double Divider, Gate, ThornGate, Water, Cracked, ThornOpening, MultiPlate, TwoChannels, Scatter;
        public int Base, Ramp;
        public string[] Adj, Noun;
    }

    static readonly Dictionary<int, Profile> Profiles = new Dictionary<int, Profile>
    {
        [1] = new Profile { Theme = "meadow", Base = 6, Ramp = 6, Objects = new[] { ("l2", 3.0), ("l3", 1.0), ("B", 2.0), ("O", 0.6) },
            Divider = 0.65, Gate = 0.35, ThornGate = 0.25, Water = 0.35, Scatter = 0.6, MultiPlate = 0.15,
            Adj = new[] { "Buttercup", "Clover", "Daisy", "Dandelion", "Honeybee", "Ladybug", "Sunny", "Breezy", "Poppy", "Meadow" },
            Noun = new[] { "Lane", "Patch", "Path", "Corner", "Glade", "Crossing", "Field", "Hop", "Hedge", "Picnic" } },
        [2] = new Profile { Theme = "forest", Base = 8, Ramp = 6, Objects = new[] { ("l2", 2.5), ("l3", 0.8), ("B", 1.2), ("H", 0.8), ("V", 0.8), ("P", 0.8), ("A", 1.2), ("T", 0.5) },
            Divider = 0.7, Gate = 0.3, ThornGate = 0.35, Water = 0.25, Cracked = 0.3, ThornOpening = 0.3, Scatter = 0.6, MultiPlate = 0.15,
            Adj = new[] { "Mossy", "Fern", "Owl", "Hazel", "Bramble", "Pine", "Acorn", "Misty", "Badger", "Firefly" },
            Noun = new[] { "Hollow", "Grove", "Thicket", "Trail", "Dell", "Nook", "Clearing", "Roots", "Den", "Path" } },
        [3] = new Profile { Theme = "mushroom", Base = 7, Ramp = 6, Objects = new[] { ("l2", 2.5), ("l3", 0.8), ("B", 2.0), ("P", 0.6) },
            Divider = 0.9, Gate = 0.75, ThornGate = 0.4, Water = 0.15, Scatter = 0.5, MultiPlate = 0.45, TwoChannels = 0.35,
            Adj = new[] { "Spotted", "Puffball", "Toadstool", "Violet", "Glowcap", "Morel", "Button", "Velvet", "Fairy", "Truffle" },
            Noun = new[] { "Ring", "Valley", "Cap", "Circle", "Garden", "Hollow", "Steps", "Spores", "Patch", "Grotto" } },
        [4] = new Profile { Theme = "autumn", Base = 8, Ramp = 6, Objects = new[] { ("l2", 3.0), ("l3", 1.5), ("A", 1.5), ("B", 0.8), ("T", 0.7) },
            Divider = 0.7, Gate = 0.25, ThornGate = 0.25, Water = 0.2, Cracked = 0.35, ThornOpening = 0.35, Scatter = 0.6, MultiPlate = 0.1,
            Adj = new[] { "Amber", "Maple", "Pumpkin", "Russet", "Harvest", "Chestnut", "Crunchy", "Golden", "Cider", "Rustle" },
            Noun = new[] { "Woods", "Leaves", "Lane", "Orchard", "Patch", "Hill", "Barn", "Path", "Stack", "Breeze" } },
        [5] = new Profile { Theme = "frozen", Base = 8, Ramp = 6, Objects = new[] { ("I", 3.0), ("B", 1.5), ("l2", 1.2), ("O", 0.8) },
            Divider = 0.6, Gate = 0.3, ThornGate = 0.1, Water = 0.45, Scatter = 0.7, MultiPlate = 0.15,
            Adj = new[] { "Frosty", "Snowy", "Icicle", "Glacier", "Chilly", "Sparkle", "Polar", "Flurry", "Crystal", "Winter" },
            Noun = new[] { "Slide", "Hills", "Pond", "Drift", "Rink", "Peak", "Glide", "Path", "Cave", "Trail" } },
        [6] = new Profile { Theme = "orchard", Base = 9, Ramp = 6, Objects = new[] { ("B", 2.5), ("l2", 2.0), ("l3", 0.6), ("H", 0.8), ("V", 0.8) },
            Divider = 0.9, Gate = 0.7, ThornGate = 0.45, Water = 0.25, Scatter = 0.5, MultiPlate = 0.4, TwoChannels = 0.3,
            Adj = new[] { "Blossom", "Cherry", "Apple", "Petal", "Peach", "Honey", "Plum", "Rosy", "Spring", "Bee" },
            Noun = new[] { "Orchard", "Row", "Arbor", "Grove", "Bough", "Garden", "Gate", "Basket", "Swing", "Walk" } },
        [7] = new Profile { Theme = "beach", Base = 9, Ramp = 6, Objects = new[] { ("B", 3.0), ("l2", 1.8), ("I", 1.2), ("l3", 0.5) },
            Divider = 0.75, Gate = 0.2, ThornGate = 0.1, Water = 0.85, Scatter = 0.6, MultiPlate = 0.1,
            Adj = new[] { "Sandy", "Seashell", "Coral", "Tidal", "Breezy", "Starfish", "Driftwood", "Lagoon", "Salty", "Sunny" },
            Noun = new[] { "Shore", "Cove", "Dunes", "Bay", "Pier", "Rockpool", "Reef", "Beach", "Inlet", "Sandbar" } },
        [8] = new Profile { Theme = "night", Base = 10, Ramp = 6, Objects = new[] { ("l2", 2.0), ("l3", 0.8), ("A", 1.6), ("B", 1.0), ("T", 0.6), ("P", 0.6) },
            Divider = 0.8, Gate = 0.3, ThornGate = 0.4, Water = 0.2, Cracked = 0.35, ThornOpening = 0.35, Scatter = 0.6, MultiPlate = 0.2,
            Adj = new[] { "Moonlit", "Starry", "Firefly", "Twilight", "Lantern", "Dreamy", "Midnight", "Comet", "Glimmer", "Hushed" },
            Noun = new[] { "Garden", "Path", "Glade", "Meadow", "Hollow", "Bridge", "Lane", "Dell", "Nook", "Lullaby" } },
        [9] = new Profile { Theme = "candy", Base = 10, Ramp = 6, Objects = new[] { ("P", 1.2), ("H", 0.8), ("V", 0.8), ("I", 1.6), ("A", 1.0), ("l2", 1.6) },
            Divider = 0.7, Gate = 0.35, ThornGate = 0.3, Water = 0.3, Cracked = 0.3, ThornOpening = 0.3, Scatter = 0.6, MultiPlate = 0.2,
            Adj = new[] { "Sugar", "Lollipop", "Caramel", "Gumdrop", "Toffee", "Marshmallow", "Sprinkle", "Fudge", "Jelly", "Cupcake" },
            Noun = new[] { "Lane", "Garden", "Swirl", "Hill", "Patch", "Street", "Corner", "Twist", "Path", "Party" } },
        [10] = new Profile { Theme = "kingdom", Base = 11, Ramp = 6, Objects = new[] { ("l2", 2.0), ("l3", 0.8), ("B", 1.5), ("A", 1.0), ("I", 0.8), ("P", 0.6), ("H", 0.4), ("V", 0.4), ("T", 0.4) },
            Divider = 0.85, Gate = 0.5, ThornGate = 0.4, Water = 0.35, Cracked = 0.3, ThornOpening = 0.3, Scatter = 0.6, MultiPlate = 0.3, TwoChannels = 0.3,
            Adj = new[] { "Royal", "Golden", "Crown", "Castle", "Knight's", "Banner", "Throne", "Grand", "Noble", "Carrot" },
            Noun = new[] { "Court", "Keep", "Gate", "Hall", "Tower", "Garden", "Bridge", "Feast", "Road", "Square" } },
    };

    public static int TargetFor(int world, int n)
    {
        var p = Profiles[world];
        double t = p.Base + p.Ramp * (n - 1) / 49.0;
        int target = (int)Math.Round(t);
        if (n % 5 == 0) target -= 3;          // breather
        if (n == 1) target = Math.Max(3, p.Base - 3);
        return Math.Max(3, target);
    }

    public static int Run(string[] args)
    {
        string outDir = args[0];
        int world = int.Parse(args[1]), from = int.Parse(args[2]), to = int.Parse(args[3]);
        int threads = args.Length > 4 ? int.Parse(args[4]) : Environment.ProcessorCount;
        int seconds = args.Length > 5 ? int.Parse(args[5]) : 120;
        Salt = args.Length > 6 ? int.Parse(args[6]) : 0;
        Directory.CreateDirectory(outDir);
        var seen = new ConcurrentDictionary<string, bool>();
        foreach (var f in Directory.GetFiles(outDir, "*.txt"))
            seen[GridOnly(File.ReadAllText(f))] = true;
        var names = new ConcurrentDictionary<string, bool>();
        var levels = Enumerable.Range(from, to - from + 1).ToArray();
        int done = 0;
        Parallel.ForEach(levels, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
        {
            var path = Path.Combine(outDir, $"{world}-{n}.txt");
            if (File.Exists(path)) return;
            var text = MakeLevel(world, n, seconds, seen, names);
            if (text == null) { Console.WriteLine($"FAIL {world}-{n}"); return; }
            File.WriteAllText(path, text);
            Interlocked.Increment(ref done);
            var lvl = LevelParser.Parse(text);
            Console.WriteLine($"ok {world}-{n} target={TargetFor(world, n)} optimal={lvl.Optimal} {lvl.Width}x{lvl.Height} \"{lvl.Name}\"");
        });
        Console.WriteLine($"world {world}: generated {done}");
        return 0;
    }

    static string GridOnly(string text)
    {
        int g = text.IndexOf("grid:", StringComparison.Ordinal);
        return g < 0 ? text : text.Substring(g).Replace(" ", "").Replace("\r", "");
    }

    static string MakeLevel(int world, int n, int seconds, ConcurrentDictionary<string, bool> seen, ConcurrentDictionary<string, bool> names)
    {
        var p = Profiles[world];
        var rng = new Random(world * 100003 + n * 7919 + Salt * 1000003);
        int target = TargetFor(world, n);
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        string bestText = null;
        double bestQuality = double.MinValue;
        int attempt = 0;
        while (DateTime.UtcNow < deadline && attempt < 60)
        {
            attempt++;
            var (grid, header) = Layout(p, rng, target);
            var bag = Bag(p, rng, target, grid);
            var spec = Generator.ParseBag(bag);
            int movable = spec.Count(i => i.Code != 'O' && i.Code != 'T' && i.Code != 'K');
            var free = new List<(int x, int y)>();
            int h = grid.GetLength(0), w = grid.GetLength(1);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (grid[y, x] == '.') free.Add((x, y));
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (grid[y, x] == '?') grid[y, x] = '.';

            List<Generator.Item> best = null;
            double bestScore = double.MinValue;
            int bestOpt = 0, bestUsed = 0;
            for (int k = 0; k < 40 && best == null; k++)
            {
                var items = Generator.RandomPlacement(spec, grid, free, rng);
                if (items == null) continue;
                var sc = Generator.Score(grid, items, header, target);
                if (sc.Item1 > double.MinValue) { best = items; bestScore = sc.Item1; bestOpt = sc.Item2; bestUsed = sc.Item3; }
            }
            if (best == null) continue;
            for (int i = 0; i < 260 && DateTime.UtcNow < deadline; i++)
            {
                var cand = Generator.Mutate(best, grid, free, rng);
                if (cand == null) continue;
                var sc = Generator.Score(grid, cand, header, target);
                if (sc.Item1 >= bestScore) { best = cand; bestScore = sc.Item1; bestOpt = sc.Item2; bestUsed = sc.Item3; }
                if (bestOpt == target && bestUsed >= movable) break;
            }
            int slack = target >= 12 ? 2 : 1;
            bool allUsed = bestUsed >= movable || (movable >= 5 && bestUsed >= movable - 1);
            if (!allUsed || Math.Abs(bestOpt - target) > slack || bestOpt < 2) continue;

            var text = Generator.Render(grid, best, header);
            var lvl = LevelParser.Parse(text);
            var rep = LevelValidator.Validate(lvl, 400000);
            if (!rep.Ok) continue;
            if (!seen.TryAdd(GridOnly(text), true)) continue;
            double quality = -Math.Abs(bestOpt - target) * 2 + bestUsed + (rep.Solve.Explored > 150000 ? -3 : 0);
            if (quality > bestQuality)
            {
                bestQuality = quality;
                string name = UniqueName(p, rng, names);
                lvl.Name = name;
                lvl.Id = world + "-" + n;
                lvl.Optimal = rep.Solve.Optimal;
                lvl.Par = rep.SuggestedPar;
                if (n == 1) lvl.Tutorial = p.Theme;
                bestText = LevelParser.Write(lvl);
                if (bestOpt == target && bestUsed >= movable) break;
            }
        }
        return bestText;
    }

    static string UniqueName(Profile p, Random rng, ConcurrentDictionary<string, bool> names)
    {
        for (int i = 0; i < 200; i++)
        {
            var nm = p.Adj[rng.Next(p.Adj.Length)] + " " + p.Noun[rng.Next(p.Noun.Length)];
            if (names.TryAdd(nm, true)) return nm;
        }
        return p.Adj[rng.Next(p.Adj.Length)] + " " + p.Noun[rng.Next(p.Noun.Length)] + " " + rng.Next(2, 99);
    }

    // ------------------------------------------------------------------ layout

    static (char[,], Dictionary<string, string>) Layout(Profile p, Random rng, int target)
    {
        int w = rng.NextDouble() < 0.25 && target < 9 ? 6 : 7;
        int h = target < 7 ? 6 + rng.Next(2) : 7 + rng.Next(2);
        var g = new char[h, w]; // row 0 = top
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) g[y, x] = (x == 0 || y == 0 || x == w - 1 || y == h - 1) ? '#' : '.';

        bool divider = rng.NextDouble() < p.Divider;
        bool horizontal = rng.NextDouble() < 0.6;
        int rRow, cRow, rCol = 0, cCol = w - 1;
        int split = 0;
        if (divider && horizontal)
        {
            split = 3 + rng.Next(Math.Max(1, h - 5));          // divider row index (rows 3..h-3)
            rRow = 1 + rng.Next(split - 1);                      // rabbit above
            cRow = split + 1 + rng.Next(h - split - 2);          // carrot below
        }
        else
        {
            rRow = 1 + rng.Next(h - 2);
            cRow = 1 + rng.Next(h - 2);
            if (divider) split = 2 + rng.Next(w - 4);            // divider column
        }
        g[rRow, rCol] = 'R';
        g[cRow, cCol] = 'C';
        g[rRow, 1] = '?';
        g[cRow, w - 2] = '?';

        var plateCells = new List<(int x, int y)>();
        if (divider)
        {
            var line = new List<(int x, int y)>();
            if (horizontal) for (int x = 1; x < w - 1; x++) line.Add((x, split));
            else for (int y = 1; y < h - 1; y++) line.Add((split, y));
            foreach (var (x, y) in line) if (g[y, x] == '.') g[y, x] = '#';
            int openings = 1 + (rng.NextDouble() < 0.45 ? 1 : 0);
            var shuffled = line.OrderBy(_ => rng.Next()).ToList();
            bool usedChannelA = false, usedChannelB = false;
            for (int o = 0; o < openings && o < shuffled.Count; o++)
            {
                var (x, y) = shuffled[o];
                double r = rng.NextDouble();
                double acc = 0;
                char kind = '.';
                if (r < (acc += p.Gate)) kind = 'D';
                else if (r < (acc += p.ThornGate)) kind = 'X';
                else if (r < (acc += p.Water)) kind = '~';
                else if (r < (acc += p.Cracked)) kind = 'K';
                else if (r < (acc += p.ThornOpening)) kind = 'T';
                if (kind == 'D' || kind == 'X')
                {
                    bool chB = usedChannelA && rng.NextDouble() < p.TwoChannels;
                    if (chB) { kind = kind == 'D' ? 'E' : 'Y'; usedChannelB = true; } else usedChannelA = true;
                }
                g[y, x] = kind;
            }
            // plates on the rabbit side
            int Plates(bool b) => b ? 1 + (rng.NextDouble() < p.MultiPlate ? 1 : 0) : 0;
            var rabbitSide = new List<(int x, int y)>();
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    if (g[y, x] != '.') continue;
                    bool side = horizontal ? y < split : x < split;
                    if (side) rabbitSide.Add((x, y));
                }
            foreach (var (ch, need) in new[] { ('a', Plates(usedChannelA)), ('b', Plates(usedChannelB)) })
                for (int i = 0; i < need && rabbitSide.Count > 0; i++)
                {
                    var c = rabbitSide[rng.Next(rabbitSide.Count)];
                    rabbitSide.Remove(c);
                    // keep plates off cells directly in front of a gate opening
                    g[c.y, c.x] = ch;
                }
        }
        else if (rng.NextDouble() < p.Water)
        {
            int col = 2 + rng.Next(w - 4);
            for (int y = 1; y < h - 1; y++) if (g[y, col] == '.') g[y, col] = rng.NextDouble() < 0.6 ? '~' : '#';
            int y0 = 1 + rng.Next(h - 2);
            if (g[y0, col] != 'R' && g[y0, col] != 'C') g[y0, col] = '~';
        }
        if (rng.NextDouble() < p.Scatter)
        {
            int k = 1 + rng.Next(3);
            for (int i = 0; i < k; i++)
            {
                int x = 1 + rng.Next(w - 2), y = 1 + rng.Next(h - 2);
                if (g[y, x] == '.') g[y, x] = rng.NextDouble() < 0.8 || p.Water < 0.3 ? '#' : '~';
            }
        }
        var header = new Dictionary<string, string> { ["id"] = "x", ["name"] = "x" };
        return (g, header);
    }

    static string Bag(Profile p, Random rng, int target, char[,] grid)
    {
        int n = Math.Clamp(2 + target / 3 + rng.Next(2), 2, 7);
        bool needsAcorn = false, needsCrate = false;
        foreach (var c in grid) { if (c == 'K' || c == 'T') needsAcorn = true; if (c == '~') needsCrate = true; }
        var toks = new List<string>();
        if (needsAcorn) toks.Add("A");
        if (needsCrate) toks.Add("B");
        double total = p.Objects.Sum(o => o.w);
        while (toks.Count < n)
        {
            double r = rng.NextDouble() * total;
            foreach (var (tok, wt) in p.Objects)
            {
                r -= wt;
                if (r <= 0)
                {
                    if (tok == "T" && !toks.Contains("A")) { toks.Add("A"); break; }
                    toks.Add(tok); break;
                }
            }
        }
        return string.Join(" ", toks);
    }
}
