using System;

namespace BunnyTrail.Core
{
    public enum Dir { Up = 0, Right = 1, Down = 2, Left = 3 }

    [Flags]
    public enum DirMask
    {
        None = 0,
        Up = 1 << 0,
        Right = 1 << 1,
        Down = 1 << 2,
        Left = 1 << 3,
        Vertical = Up | Down,
        Horizontal = Left | Right,
        All = Up | Right | Down | Left,
    }

    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y) { X = x; Y = y; }

        public static GridPos operator +(GridPos a, GridPos b) => new GridPos(a.X + b.X, a.Y + b.Y);
        public static GridPos operator -(GridPos a, GridPos b) => new GridPos(a.X - b.X, a.Y - b.Y);
        public static GridPos operator *(GridPos a, int k) => new GridPos(a.X * k, a.Y * k);
        public static bool operator ==(GridPos a, GridPos b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(GridPos a, GridPos b) => !(a == b);

        public int Manhattan(GridPos o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
        public bool Equals(GridPos other) => this == other;
        public override bool Equals(object obj) => obj is GridPos p && this == p;
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => "(" + X + "," + Y + ")";
    }

    public static class DirUtil
    {
        public static readonly Dir[] All = { Dir.Up, Dir.Right, Dir.Down, Dir.Left };

        public static GridPos Delta(this Dir d)
        {
            switch (d)
            {
                case Dir.Up: return new GridPos(0, 1);
                case Dir.Right: return new GridPos(1, 0);
                case Dir.Down: return new GridPos(0, -1);
                default: return new GridPos(-1, 0);
            }
        }

        public static Dir Opposite(this Dir d) => (Dir)(((int)d + 2) % 4);
        public static DirMask ToMask(this Dir d) => (DirMask)(1 << (int)d);
        public static bool Has(this DirMask m, Dir d) => (m & d.ToMask()) != 0;
        public static bool IsHorizontal(this Dir d) => d == Dir.Left || d == Dir.Right;
    }
}
