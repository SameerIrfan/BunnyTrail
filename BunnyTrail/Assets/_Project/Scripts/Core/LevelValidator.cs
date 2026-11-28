using System.Collections.Generic;

namespace BunnyTrail.Core
{
    public sealed class ValidationReport
    {
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public SolveResult Solve;
        public bool Ok => Errors.Count == 0;
        public int SuggestedPar => Solve != null && Solve.Solved ? Scoring.ParFor(Solve.Optimal) : 0;
    }

    public static class LevelValidator
    {
        public static ValidationReport Validate(LevelDef lvl, int maxStates = 400000)
        {
            var rep = new ValidationReport();
            if (lvl.Width < 3 || lvl.Height < 3 || lvl.Width > 8 || lvl.Height > 10)
                rep.Errors.Add("Board size " + lvl.Width + "x" + lvl.Height + " outside 3..8 x 3..10");

            CheckCell(lvl, lvl.Rabbit, "Rabbit", rep);
            CheckCell(lvl, lvl.Carrot, "Carrot", rep);

            // Overlaps and illegal placements.
            var used = new int[lvl.CellCount];
            for (int i = 0; i < used.Length; i++) used[i] = -1;
            for (int o = 0; o < lvl.Objects.Count; o++)
            {
                var d = lvl.Objects[o];
                for (int k = 0; k < d.Length; k++)
                {
                    var c = d.Horizontal ? new GridPos(d.Pos.X + k, d.Pos.Y) : new GridPos(d.Pos.X, d.Pos.Y + k);
                    if (!lvl.InBounds(c)) { rep.Errors.Add("Object " + o + " out of bounds"); continue; }
                    int i = lvl.Index(c);
                    if (used[i] >= 0) rep.Errors.Add("Objects " + used[i] + " and " + o + " overlap at " + c);
                    used[i] = o;
                    var t = lvl.Terrain[i];
                    if (t == Terrain.Wall || t == Terrain.Gap || t == Terrain.Gate)
                        rep.Errors.Add("Object " + o + " placed on " + t + " at " + c);
                    if (c == lvl.Rabbit || c == lvl.Carrot) rep.Errors.Add("Object " + o + " on rabbit/carrot");
                }
            }

            // Channels: every gate needs at least one plate on its channel.
            for (int i = 0; i < lvl.CellCount; i++)
                if (lvl.Terrain[i] == Terrain.Gate && lvl.PlatesOfChannel(lvl.Channel[i]).Length == 0)
                    rep.Errors.Add("Gate at " + lvl.PosOf(i) + " has no plate on channel " + (char)('a' + lvl.Channel[i]));

            if (!rep.Ok) return rep;

            var start = new BoardState(lvl);
            if (Pathfinder.HasPath(start)) rep.Errors.Add("Carrot is reachable without any move");

            rep.Solve = Solver.Solve(start, maxStates);
            if (!rep.Solve.Solved)
                rep.Errors.Add(rep.Solve.HitLimit ? "Solver limit reached (" + rep.Solve.Explored + " states)" : "Level is unsolvable");
            else
            {
                if (lvl.Optimal != 0 && lvl.Optimal != rep.Solve.Optimal)
                    rep.Warnings.Add("Stored optimal " + lvl.Optimal + " differs from solver " + rep.Solve.Optimal);
                if (lvl.Par != 0 && lvl.Par < rep.Solve.Optimal)
                    rep.Errors.Add("Par " + lvl.Par + " is below optimal " + rep.Solve.Optimal);
            }
            return rep;
        }

        static void CheckCell(LevelDef lvl, GridPos p, string what, ValidationReport rep)
        {
            if (!lvl.InBounds(p)) { rep.Errors.Add(what + " out of bounds"); return; }
            var t = lvl.TerrainAt(p);
            if (t != Terrain.Grass) rep.Errors.Add(what + " must stand on grass, found " + t);
        }
    }
}
