using System.Collections.Generic;

namespace BunnyTrail.Core
{
    public enum Terrain : byte { Grass, Wall, Gap, Plate, Gate }

    public enum GateStyle : byte { None, Wood, Thorn }

    public enum ObjKind : byte { Log, Crate, Rock, Thorn, Cracked, Acorn, Ice }

    /// <summary>Static description of an object at level start.</summary>
    public sealed class ObjDef
    {
        public ObjKind Kind;
        /// <summary>Anchor cell: bottom-left cell of the object.</summary>
        public GridPos Pos;
        public int Length = 1;
        public bool Horizontal = true;
        /// <summary>Directions the player may push it (rocks). Logs/crates/acorns derive their own.</summary>
        public DirMask Push = DirMask.None;

        public bool IsDestructible => Kind == ObjKind.Thorn || Kind == ObjKind.Cracked;

        public DirMask AllowedDirs
        {
            get
            {
                switch (Kind)
                {
                    case ObjKind.Log: return Horizontal ? DirMask.Horizontal : DirMask.Vertical;
                    case ObjKind.Crate:
                    case ObjKind.Acorn:
                    case ObjKind.Ice: return DirMask.All;
                    case ObjKind.Rock: return Push;
                    default: return DirMask.None;
                }
            }
        }

        public bool IsMovable => AllowedDirs != DirMask.None;

        public ObjDef Clone() => (ObjDef)MemberwiseClone();
    }

    /// <summary>Immutable level definition (terrain + starting objects + metadata).</summary>
    public sealed class LevelDef
    {
        public string Id = "";
        public string Name = "";
        public string Tutorial = "";
        public int Width;
        public int Height;
        public Terrain[] Terrain;
        /// <summary>Channel index 0..2 for plates and gates, -1 otherwise.</summary>
        public sbyte[] Channel;
        public GateStyle[] Gates;
        public GridPos Rabbit;
        public GridPos Carrot;
        public List<ObjDef> Objects = new List<ObjDef>();
        public int Optimal;
        public int Par;
        public Dictionary<string, string> Meta = new Dictionary<string, string>();

        // Precomputed plate lists per channel.
        int[][] _plates;

        public int CellCount => Width * Height;
        public int Index(int x, int y) => y * Width + x;
        public int Index(GridPos p) => p.Y * Width + p.X;
        public GridPos PosOf(int index) => new GridPos(index % Width, index / Width);
        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public Terrain TerrainAt(GridPos p) => Terrain[Index(p)];

        public int[] PlatesOfChannel(int channel)
        {
            if (_plates == null) BuildCaches();
            return channel >= 0 && channel < _plates.Length ? _plates[channel] : System.Array.Empty<int>();
        }

        public void BuildCaches()
        {
            var lists = new List<int>[3] { new List<int>(), new List<int>(), new List<int>() };
            for (int i = 0; i < CellCount; i++)
                if (Terrain[i] == Core.Terrain.Plate && Channel[i] >= 0 && Channel[i] < 3)
                    lists[Channel[i]].Add(i);
            _plates = new[] { lists[0].ToArray(), lists[1].ToArray(), lists[2].ToArray() };
        }

        public static LevelDef CreateEmpty(int w, int h)
        {
            var l = new LevelDef { Width = w, Height = h };
            l.Terrain = new Terrain[w * h];
            l.Channel = new sbyte[w * h];
            l.Gates = new GateStyle[w * h];
            for (int i = 0; i < w * h; i++) l.Channel[i] = -1;
            return l;
        }

        public bool HasKind(ObjKind k)
        {
            foreach (var o in Objects) if (o.Kind == k) return true;
            return false;
        }

        public bool HasTerrain(Terrain t)
        {
            foreach (var x in Terrain) if (x == t) return true;
            return false;
        }
    }
}
