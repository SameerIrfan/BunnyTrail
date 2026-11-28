using System;

namespace BunnyTrail.Core
{
    public static class Scoring
    {
        public static int ParFor(int optimal) => optimal + Math.Max(2, (int)Math.Ceiling(optimal * 0.3));

        public static int Stars(int moves, int optimal, int par)
        {
            if (optimal > 0 && moves <= optimal) return 3;
            if (par > 0 && moves <= par) return 2;
            if (optimal <= 0 && par <= 0) return 3;
            return 1;
        }
    }
}
