using System.Collections.Generic;

namespace BunnyTrail.Core
{
    /// <summary>
    /// One play-through of a level: current state, move history (snapshots), undo/reset, GO.
    /// </summary>
    public sealed class PuzzleSession
    {
        public readonly LevelDef Level;
        public BoardState State { get; private set; }
        public int Moves => _history.Count;
        public int UndosLeft { get; set; }
        public bool CanUndo => _history.Count > 0 && UndosLeft > 0;
        public bool HasHistory => _history.Count > 0;

        readonly List<BoardState> _history = new List<BoardState>();
        readonly ActionResult _scratch = new ActionResult();

        public PuzzleSession(LevelDef level, int undos = 5)
        {
            Level = level;
            State = new BoardState(level);
            UndosLeft = undos;
        }

        /// <summary>Try an action. On success the previous state is pushed to history.</summary>
        public ActionResult Apply(PuzzleAction a, ActionResult result = null)
        {
            result = result ?? new ActionResult();
            var before = State.Clone();
            if (Rules.Apply(State, a, result))
                _history.Add(before);
            return result;
        }

        public bool IsLegal(PuzzleAction a)
        {
            var probe = State.Clone();
            return Rules.Apply(probe, a, _scratch);
        }

        /// <summary>Undo the last action. Consumes one undo charge.</summary>
        public bool Undo()
        {
            if (!CanUndo) return false;
            var last = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            State = last;
            UndosLeft--;
            return true;
        }

        public void Reset()
        {
            _history.Clear();
            State = new BoardState(Level);
        }

        public List<GridPos> TryGo() => Pathfinder.FindPath(State);
    }
}
