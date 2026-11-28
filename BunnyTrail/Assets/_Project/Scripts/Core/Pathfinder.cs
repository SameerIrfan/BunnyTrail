using System.Collections.Generic;

namespace BunnyTrail.Core
{
    public static class Pathfinder
    {
        /// <summary>Shortest 4-directional path rabbit → carrot (inclusive), or null.</summary>
        public static List<GridPos> FindPath(BoardState s)
        {
            var lvl = s.Level;
            return FindPath(s, lvl.Rabbit, lvl.Carrot);
        }

        public static bool HasPath(BoardState s) => FindPath(s) != null;

        public static List<GridPos> FindPath(BoardState s, GridPos from, GridPos to)
        {
            var lvl = s.Level;
            int n = lvl.CellCount;
            var prev = new int[n];
            for (int i = 0; i < n; i++) prev[i] = -2;
            var q = new Queue<int>();
            int start = lvl.Index(from), goal = lvl.Index(to);
            prev[start] = -1;
            q.Enqueue(start);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (c == goal) break;
                var cp = lvl.PosOf(c);
                foreach (var d in DirUtil.All)
                {
                    var np = cp + d.Delta();
                    if (!lvl.InBounds(np)) continue;
                    int ni = lvl.Index(np);
                    if (prev[ni] != -2) continue;
                    if (ni != goal && !s.IsWalkable(np)) continue;
                    if (ni == goal && !IsGoalEnterable(s, np)) continue;
                    prev[ni] = c;
                    q.Enqueue(ni);
                }
            }
            if (prev[goal] == -2) return null;
            var path = new List<GridPos>();
            for (int c = goal; c != -1; c = prev[c]) path.Add(lvl.PosOf(c));
            path.Reverse();
            return path;
        }

        static bool IsGoalEnterable(BoardState s, GridPos p)
        {
            var t = s.Level.TerrainAt(p);
            return t != Terrain.Wall && s.ObjectAt(p) < 0;
        }

        /// <summary>All cells the rabbit can currently reach (BFS distances, -1 = unreachable).</summary>
        public static int[] Reachable(BoardState s)
        {
            var lvl = s.Level;
            var dist = new int[lvl.CellCount];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<int>();
            int start = lvl.Index(lvl.Rabbit);
            dist[start] = 0;
            q.Enqueue(start);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                var cp = lvl.PosOf(c);
                foreach (var d in DirUtil.All)
                {
                    var np = cp + d.Delta();
                    if (!lvl.InBounds(np)) continue;
                    int ni = lvl.Index(np);
                    if (dist[ni] >= 0 || !s.IsWalkable(np)) continue;
                    dist[ni] = dist[c] + 1;
                    q.Enqueue(ni);
                }
            }
            return dist;
        }

        /// <summary>Path to the reachable cell closest to the carrot (used for the "blocked" animation).</summary>
        public static List<GridPos> PathTowardCarrot(BoardState s)
        {
            var lvl = s.Level;
            var dist = Reachable(s);
            int best = lvl.Index(lvl.Rabbit);
            int bestScore = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                int score = lvl.PosOf(i).Manhattan(lvl.Carrot) * 100 + dist[i];
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return FindPath(s, lvl.Rabbit, lvl.PosOf(best)) ?? new List<GridPos> { lvl.Rabbit };
        }
    }
}
