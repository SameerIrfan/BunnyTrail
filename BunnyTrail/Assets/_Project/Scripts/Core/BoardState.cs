using System;
using System.Text;

namespace BunnyTrail.Core
{
    /// <summary>
    /// Mutable puzzle state: object positions/alive flags and bridged gaps.
    /// Everything else (plates, gates) is derived from it.
    /// </summary>
    public sealed class BoardState
    {
        public readonly LevelDef Level;
        public readonly int[] X;
        public readonly int[] Y;
        public readonly bool[] Alive;
        public readonly bool[] Bridged;
        readonly int[] _occ;

        public int ObjectCount => X.Length;

        public BoardState(LevelDef level)
        {
            Level = level;
            int n = level.Objects.Count;
            X = new int[n];
            Y = new int[n];
            Alive = new bool[n];
            Bridged = new bool[level.CellCount];
            _occ = new int[level.CellCount];
            for (int i = 0; i < n; i++)
            {
                X[i] = level.Objects[i].Pos.X;
                Y[i] = level.Objects[i].Pos.Y;
                Alive[i] = true;
            }
            RebuildOccupancy();
        }

        BoardState(BoardState src)
        {
            Level = src.Level;
            X = (int[])src.X.Clone();
            Y = (int[])src.Y.Clone();
            Alive = (bool[])src.Alive.Clone();
            Bridged = (bool[])src.Bridged.Clone();
            _occ = (int[])src._occ.Clone();
        }

        public BoardState Clone() => new BoardState(this);

        public void CopyFrom(BoardState src)
        {
            if (src.Level != Level) throw new ArgumentException("Different level");
            Array.Copy(src.X, X, X.Length);
            Array.Copy(src.Y, Y, Y.Length);
            Array.Copy(src.Alive, Alive, Alive.Length);
            Array.Copy(src.Bridged, Bridged, Bridged.Length);
            Array.Copy(src._occ, _occ, _occ.Length);
        }

        public ObjDef Def(int obj) => Level.Objects[obj];
        public GridPos PosOf(int obj) => new GridPos(X[obj], Y[obj]);

        /// <summary>Cell k (0..len-1) of an object anchored at <paramref name="anchor"/>.</summary>
        public GridPos CellOf(int obj, GridPos anchor, int k)
        {
            var d = Def(obj);
            return d.Horizontal ? new GridPos(anchor.X + k, anchor.Y) : new GridPos(anchor.X, anchor.Y + k);
        }

        public int ObjectAt(GridPos p) => Level.InBounds(p) ? _occ[Level.Index(p)] : -1;
        public int ObjectAtIndex(int cell) => _occ[cell];

        public void RebuildOccupancy()
        {
            for (int i = 0; i < _occ.Length; i++) _occ[i] = -1;
            for (int o = 0; o < X.Length; o++)
            {
                if (!Alive[o]) continue;
                var d = Def(o);
                var a = new GridPos(X[o], Y[o]);
                for (int k = 0; k < d.Length; k++)
                {
                    var c = CellOf(o, a, k);
                    if (Level.InBounds(c)) _occ[Level.Index(c)] = o;
                }
            }
        }

        // ---------------- Derived mechanism state ----------------

        /// <summary>Plate pressed by any object other than <paramref name="ignoreObj"/>.</summary>
        public bool IsPlatePressed(int cell, int ignoreObj = -1)
        {
            int o = _occ[cell];
            return o >= 0 && o != ignoreObj;
        }

        /// <summary>A channel is on when every plate of that channel is pressed.</summary>
        public bool IsChannelOn(int channel, int ignoreObj = -1)
        {
            var plates = Level.PlatesOfChannel(channel);
            if (plates.Length == 0) return false;
            foreach (var p in plates)
                if (!IsPlatePressed(p, ignoreObj)) return false;
            return true;
        }

        /// <summary>Gate open if its channel is on, or an object (other than ignoreObj) stands in it.
        /// The moving object itself keeps a gate open while it is inside it.</summary>
        public bool IsGateOpen(int cell, int ignoreObj = -1, bool selfHolds = true)
        {
            if (Level.Terrain[cell] != Terrain.Gate) return true;
            if (IsChannelOn(Level.Channel[cell], ignoreObj)) return true;
            int o = _occ[cell];
            if (o >= 0 && (o != ignoreObj || selfHolds)) return true;
            return false;
        }

        public bool IsGapOpen(int cell) => Level.Terrain[cell] == Terrain.Gap && !Bridged[cell];

        /// <summary>Can the rabbit stand on / walk through this cell right now?</summary>
        public bool IsWalkable(GridPos p)
        {
            if (!Level.InBounds(p)) return false;
            int i = Level.Index(p);
            switch (Level.Terrain[i])
            {
                case Terrain.Wall: return false;
                case Terrain.Gap: if (!Bridged[i]) return false; break;
                case Terrain.Gate: if (!IsGateOpen(i)) return false; break;
            }
            return _occ[i] < 0;
        }

        /// <summary>Can object <paramref name="obj"/> occupy cell <paramref name="p"/>?
        /// The object is considered lifted off the board while moving (its own plates don't count).</summary>
        public bool IsFreeFor(int obj, GridPos p)
        {
            if (!Level.InBounds(p)) return false;
            if (p == Level.Rabbit || p == Level.Carrot) return false;
            int i = Level.Index(p);
            switch (Level.Terrain[i])
            {
                case Terrain.Wall: return false;
                case Terrain.Gap: if (!Bridged[i]) return false; break;
                case Terrain.Gate:
                    if (_occ[i] != obj && !IsChannelOn(Level.Channel[i], obj)) return false;
                    break;
            }
            int o = _occ[i];
            return o < 0 || o == obj;
        }

        /// <summary>Compact key identifying this state (used by solver & tests).</summary>
        public string Key()
        {
            var sb = new StringBuilder(X.Length + 8);
            for (int o = 0; o < X.Length; o++)
                sb.Append(Alive[o] ? (char)(1 + X[o] + Y[o] * 16) : (char)0);
            sb.Append('|');
            for (int i = 0; i < Bridged.Length; i++)
                if (Bridged[i]) sb.Append((char)(1 + i));
            return sb.ToString();
        }
    }
}
