using System.Collections.Generic;
using System.Threading;

namespace BunnyTrail.Core
{
    public sealed class SolveResult
    {
        public bool Solved;
        public bool HitLimit;
        public int Optimal = -1;
        public int Explored;
        public List<PuzzleAction> Solution = new List<PuzzleAction>();
        public override string ToString() =>
            Solved ? "solved in " + Optimal + " (explored " + Explored + ")" : (HitLimit ? "limit hit" : "unsolvable") + " (explored " + Explored + ")";
    }

    /// <summary>Breadth-first search over board states: finds the minimum number of moves
    /// after which the rabbit has a path to the carrot.</summary>
    public static class Solver
    {
        struct Node
        {
            public int Parent;
            public PuzzleAction Action;
            public int Depth;
        }

        public static SolveResult Solve(BoardState start, int maxStates = 400000, int maxDepth = 60, CancellationToken cancel = default)
        {
            var result = new SolveResult();
            if (Pathfinder.HasPath(start))
            {
                result.Solved = true;
                result.Optimal = 0;
                return result;
            }

            var nodes = new List<Node>(1024) { new Node { Parent = -1, Depth = 0 } };
            var states = new List<BoardState>(1024) { start.Clone() };
            var seen = new HashSet<string> { start.Key() };
            var actions = new List<PuzzleAction>(32);
            int head = 0;

            while (head < states.Count)
            {
                if (cancel.IsCancellationRequested) { result.HitLimit = true; break; }
                var cur = states[head];
                int curIdx = head;
                int depth = nodes[head].Depth;
                states[head] = null; // free memory once expanded
                head++;
                if (depth >= maxDepth) continue;

                Rules.EnumerateActions(cur, actions);
                foreach (var a in actions)
                {
                    var next = cur.Clone();
                    if (!Rules.Apply(next, a)) continue;
                    string key = next.Key();
                    if (!seen.Add(key)) continue;
                    nodes.Add(new Node { Parent = curIdx, Action = a, Depth = depth + 1 });
                    states.Add(next);
                    result.Explored = states.Count;
                    if (Pathfinder.HasPath(next))
                    {
                        result.Solved = true;
                        result.Optimal = depth + 1;
                        for (int n = nodes.Count - 1; n > 0; n = nodes[n].Parent)
                            result.Solution.Add(nodes[n].Action);
                        result.Solution.Reverse();
                        return result;
                    }
                    if (states.Count >= maxStates) { result.HitLimit = true; return result; }
                }
            }
            result.Explored = states.Count;
            return result;
        }
    }
}
