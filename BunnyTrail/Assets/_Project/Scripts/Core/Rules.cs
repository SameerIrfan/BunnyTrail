using System.Collections.Generic;

namespace BunnyTrail.Core
{
    public enum ActionKind : byte { Move, Ignite }

    public readonly struct PuzzleAction
    {
        public readonly ActionKind Kind;
        public readonly int Obj;
        public readonly Dir Dir;

        public PuzzleAction(ActionKind kind, int obj, Dir dir) { Kind = kind; Obj = obj; Dir = dir; }
        public static PuzzleAction Move(int obj, Dir d) => new PuzzleAction(ActionKind.Move, obj, d);
        public static PuzzleAction Ignite(int obj) => new PuzzleAction(ActionKind.Ignite, obj, Dir.Up);
        public override string ToString() => Kind == ActionKind.Move ? "Move#" + Obj + ":" + Dir : "Ignite#" + Obj;
    }

    public enum FailReason : byte { None, NotMovable, DirectionNotAllowed, Blocked, Dead }

    public enum BoardEventKind : byte { Moved, Sank, Exploded, Destroyed }

    public struct BoardEvent
    {
        public BoardEventKind Kind;
        public int Obj;
        public GridPos From;
        public GridPos To;
        public int Distance;
    }

    public sealed class ActionResult
    {
        public bool Success;
        public FailReason Fail;
        public readonly List<BoardEvent> Events = new List<BoardEvent>(4);

        public void Clear() { Success = false; Fail = FailReason.None; Events.Clear(); }
    }

    /// <summary>All puzzle rules. Pure functions operating on a BoardState (mutating it on success).</summary>
    public static class Rules
    {
        public static bool CanMoveDir(BoardState s, int obj, Dir d) => s.Def(obj).AllowedDirs.Has(d);

        /// <summary>Apply an action in place. Returns false (and leaves state untouched) if invalid.</summary>
        public static bool Apply(BoardState s, PuzzleAction a, ActionResult result = null)
        {
            result?.Clear();
            bool ok = a.Kind == ActionKind.Move ? TryMove(s, a.Obj, a.Dir, result) : TryIgnite(s, a.Obj, result);
            if (result != null) result.Success = ok;
            return ok;
        }

        static bool Fail(ActionResult r, FailReason f)
        {
            if (r != null) r.Fail = f;
            return false;
        }

        public static bool TryMove(BoardState s, int obj, Dir d, ActionResult r = null)
        {
            if (obj < 0 || obj >= s.ObjectCount || !s.Alive[obj]) return Fail(r, FailReason.Dead);
            var def = s.Def(obj);
            if (!def.IsMovable) return Fail(r, FailReason.NotMovable);
            if (!def.AllowedDirs.Has(d)) return Fail(r, FailReason.DirectionNotAllowed);

            var from = s.PosOf(obj);
            var delta = d.Delta();

            if (def.Kind == ObjKind.Log || def.Kind == ObjKind.Ice)
            {
                int steps = 0;
                var anchor = from;
                while (true)
                {
                    var next = anchor + delta;
                    if (!FitsAt(s, obj, next)) break;
                    anchor = next;
                    steps++;
                    // Move incrementally so gates the log enters hold themselves open.
                    s.X[obj] = anchor.X; s.Y[obj] = anchor.Y;
                    s.RebuildOccupancy();
                }
                if (steps == 0) return Fail(r, FailReason.Blocked);
                r?.Events.Add(new BoardEvent { Kind = BoardEventKind.Moved, Obj = obj, From = from, To = anchor, Distance = steps });
                return true;
            }

            // Single-cell objects move exactly one cell.
            var target = from + delta;
            if (def.Kind == ObjKind.Crate && s.Level.InBounds(target))
            {
                int ti = s.Level.Index(target);
                if (s.IsGapOpen(ti) && target != s.Level.Rabbit && target != s.Level.Carrot)
                {
                    s.Alive[obj] = false;
                    s.Bridged[ti] = true;
                    s.X[obj] = target.X; s.Y[obj] = target.Y;
                    s.RebuildOccupancy();
                    r?.Events.Add(new BoardEvent { Kind = BoardEventKind.Sank, Obj = obj, From = from, To = target, Distance = 1 });
                    return true;
                }
            }
            if (!s.IsFreeFor(obj, target)) return Fail(r, FailReason.Blocked);
            s.X[obj] = target.X; s.Y[obj] = target.Y;
            s.RebuildOccupancy();
            r?.Events.Add(new BoardEvent { Kind = BoardEventKind.Moved, Obj = obj, From = from, To = target, Distance = 1 });
            return true;
        }

        static bool FitsAt(BoardState s, int obj, GridPos anchor)
        {
            int len = s.Def(obj).Length;
            for (int k = 0; k < len; k++)
                if (!s.IsFreeFor(obj, s.CellOf(obj, anchor, k))) return false;
            return true;
        }

        public static bool TryIgnite(BoardState s, int obj, ActionResult r = null)
        {
            if (obj < 0 || obj >= s.ObjectCount || !s.Alive[obj]) return Fail(r, FailReason.Dead);
            if (s.Def(obj).Kind != ObjKind.Acorn) return Fail(r, FailReason.NotMovable);
            var at = s.PosOf(obj);
            s.Alive[obj] = false;
            r?.Events.Add(new BoardEvent { Kind = BoardEventKind.Exploded, Obj = obj, From = at, To = at });
            foreach (var d in DirUtil.All)
            {
                var c = at + d.Delta();
                int victim = s.ObjectAt(c);
                if (victim >= 0 && victim != obj && s.Def(victim).IsDestructible)
                {
                    s.Alive[victim] = false;
                    r?.Events.Add(new BoardEvent { Kind = BoardEventKind.Destroyed, Obj = victim, From = c, To = c });
                }
            }
            s.RebuildOccupancy();
            return true;
        }

        /// <summary>Number of destructible objects an ignite would destroy right now.</summary>
        public static int IgniteTargets(BoardState s, int obj)
        {
            if (!s.Alive[obj] || s.Def(obj).Kind != ObjKind.Acorn) return 0;
            int n = 0;
            var at = s.PosOf(obj);
            foreach (var d in DirUtil.All)
            {
                int v = s.ObjectAt(at + d.Delta());
                if (v >= 0 && v != obj && s.Def(v).IsDestructible) n++;
            }
            return n;
        }

        /// <summary>Enumerate every action that changes the state (used by solver and hints).</summary>
        public static void EnumerateActions(BoardState s, List<PuzzleAction> into, bool includeUselessIgnites = false)
        {
            into.Clear();
            for (int o = 0; o < s.ObjectCount; o++)
            {
                if (!s.Alive[o]) continue;
                var def = s.Def(o);
                var allowed = def.AllowedDirs;
                if (allowed != DirMask.None)
                    foreach (var d in DirUtil.All)
                        if (allowed.Has(d)) into.Add(PuzzleAction.Move(o, d));
                if (def.Kind == ObjKind.Acorn && (includeUselessIgnites || IgniteTargets(s, o) > 0))
                    into.Add(PuzzleAction.Ignite(o));
            }
        }
    }
}
