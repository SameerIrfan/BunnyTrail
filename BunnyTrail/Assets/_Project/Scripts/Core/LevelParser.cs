using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BunnyTrail.Core
{
    public sealed class LevelParseException : Exception
    {
        public LevelParseException(string msg) : base(msg) { }
    }

    /// <summary>
    /// Text level format (see docs/RULES.md §7). Grid rows are written top to bottom.
    /// </summary>
    public static class LevelParser
    {
        public static LevelDef Parse(string text)
        {
            var meta = new Dictionary<string, string>();
            var rows = new List<string>();
            bool inGrid = false;
            foreach (var raw in text.Replace("\r", "").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.TrimStart().StartsWith("//")) continue;
                if (!inGrid)
                {
                    if (line.Trim().Length == 0) continue;
                    int c = line.IndexOf(':');
                    if (c < 0) throw new LevelParseException("Expected 'key: value' but got: " + line);
                    var key = line.Substring(0, c).Trim().ToLowerInvariant();
                    var val = line.Substring(c + 1).Trim();
                    if (key == "grid") { inGrid = true; continue; }
                    meta[key] = val;
                }
                else
                {
                    var r = line.Replace(" ", "").Replace("\t", "");
                    if (r.Length == 0) continue;
                    rows.Add(r);
                }
            }
            if (rows.Count == 0) throw new LevelParseException("Level has no grid");
            int w = rows[0].Length, h = rows.Count;
            foreach (var r in rows)
                if (r.Length != w) throw new LevelParseException("Grid rows have different lengths");

            var lvl = LevelDef.CreateEmpty(w, h);
            lvl.Meta = meta;
            meta.TryGetValue("id", out lvl.Id);
            meta.TryGetValue("name", out lvl.Name);
            meta.TryGetValue("tutorial", out lvl.Tutorial);
            lvl.Id = lvl.Id ?? ""; lvl.Name = lvl.Name ?? ""; lvl.Tutorial = lvl.Tutorial ?? "";
            if (meta.TryGetValue("optimal", out var o)) lvl.Optimal = int.Parse(o, CultureInfo.InvariantCulture);
            if (meta.TryGetValue("par", out var p)) lvl.Par = int.Parse(p, CultureInfo.InvariantCulture);

            bool hasRabbit = false, hasCarrot = false;
            var logCells = new Dictionary<char, List<GridPos>>();

            for (int row = 0; row < h; row++)
            {
                int y = h - 1 - row;
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[row][x];
                    int i = lvl.Index(x, y);
                    var pos = new GridPos(x, y);
                    switch (ch)
                    {
                        case '.': break;
                        case '#': lvl.Terrain[i] = Terrain.Wall; break;
                        case '~': lvl.Terrain[i] = Terrain.Gap; break;
                        case 'R':
                            if (hasRabbit) throw new LevelParseException("Two rabbits");
                            hasRabbit = true; lvl.Rabbit = pos; break;
                        case 'C':
                            if (hasCarrot) throw new LevelParseException("Two carrots");
                            hasCarrot = true; lvl.Carrot = pos; break;
                        case 'a': case 'b': case 'c':
                            lvl.Terrain[i] = Terrain.Plate; lvl.Channel[i] = (sbyte)(ch - 'a'); break;
                        case 'D': case 'E': case 'F':
                            lvl.Terrain[i] = Terrain.Gate; lvl.Channel[i] = (sbyte)(ch - 'D'); lvl.Gates[i] = GateStyle.Wood; break;
                        case 'X': case 'Y': case 'Z':
                            lvl.Terrain[i] = Terrain.Gate; lvl.Channel[i] = (sbyte)(ch - 'X'); lvl.Gates[i] = GateStyle.Thorn; break;
                        case 'B': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Crate, Pos = pos }); break;
                        case 'O': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Rock, Pos = pos }); break;
                        case 'H': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Rock, Pos = pos, Push = DirMask.Horizontal }); break;
                        case 'V': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Rock, Pos = pos, Push = DirMask.Vertical }); break;
                        case 'P': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Rock, Pos = pos, Push = DirMask.All }); break;
                        case 'T': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Thorn, Pos = pos }); break;
                        case 'K': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Cracked, Pos = pos }); break;
                        case 'A': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Acorn, Pos = pos }); break;
                        case 'I': lvl.Objects.Add(new ObjDef { Kind = ObjKind.Ice, Pos = pos }); break;
                        default:
                            if (ch >= '1' && ch <= '9')
                            {
                                if (!logCells.TryGetValue(ch, out var list)) logCells[ch] = list = new List<GridPos>();
                                list.Add(pos);
                                break;
                            }
                            throw new LevelParseException("Unknown grid character '" + ch + "'");
                    }
                }
            }
            if (!hasRabbit) throw new LevelParseException("No rabbit (R)");
            if (!hasCarrot) throw new LevelParseException("No carrot (C)");

            var logKeys = new List<char>(logCells.Keys);
            logKeys.Sort();
            foreach (var key in logKeys)
            {
                var cells = logCells[key];
                if (cells.Count < 2 || cells.Count > 3) throw new LevelParseException("Log '" + key + "' must be 2 or 3 cells");
                int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
                foreach (var c in cells) { minX = Math.Min(minX, c.X); minY = Math.Min(minY, c.Y); maxX = Math.Max(maxX, c.X); maxY = Math.Max(maxY, c.Y); }
                bool horiz = minY == maxY;
                bool vert = minX == maxX;
                int span = horiz ? maxX - minX + 1 : maxY - minY + 1;
                if (!(horiz || vert) || span != cells.Count) throw new LevelParseException("Log '" + key + "' must be a straight contiguous line");
                lvl.Objects.Add(new ObjDef { Kind = ObjKind.Log, Pos = new GridPos(minX, minY), Length = cells.Count, Horizontal = horiz });
            }
            lvl.BuildCaches();
            return lvl;
        }

        /// <summary>Serialize back to text (header + grid).</summary>
        public static string Write(LevelDef lvl)
        {
            var grid = new char[lvl.Height, lvl.Width];
            for (int y = 0; y < lvl.Height; y++)
                for (int x = 0; x < lvl.Width; x++)
                {
                    int i = lvl.Index(x, y);
                    char ch = '.';
                    switch (lvl.Terrain[i])
                    {
                        case Terrain.Wall: ch = '#'; break;
                        case Terrain.Gap: ch = '~'; break;
                        case Terrain.Plate: ch = (char)('a' + lvl.Channel[i]); break;
                        case Terrain.Gate: ch = (char)((lvl.Gates[i] == GateStyle.Thorn ? 'X' : 'D') + lvl.Channel[i]); break;
                    }
                    grid[y, x] = ch;
                }
            grid[lvl.Rabbit.Y, lvl.Rabbit.X] = 'R';
            grid[lvl.Carrot.Y, lvl.Carrot.X] = 'C';
            char logId = '1';
            foreach (var o in lvl.Objects)
            {
                char ch;
                switch (o.Kind)
                {
                    case ObjKind.Crate: ch = 'B'; break;
                    case ObjKind.Thorn: ch = 'T'; break;
                    case ObjKind.Cracked: ch = 'K'; break;
                    case ObjKind.Acorn: ch = 'A'; break;
                    case ObjKind.Ice: ch = 'I'; break;
                    case ObjKind.Rock:
                        ch = o.Push == DirMask.All ? 'P' : o.Push == DirMask.Horizontal ? 'H' : o.Push == DirMask.Vertical ? 'V' : 'O';
                        break;
                    default: ch = logId++; break;
                }
                for (int k = 0; k < o.Length; k++)
                {
                    int x = o.Horizontal ? o.Pos.X + k : o.Pos.X;
                    int y = o.Horizontal ? o.Pos.Y : o.Pos.Y + k;
                    grid[y, x] = ch;
                }
            }

            var sb = new StringBuilder();
            sb.Append("id: ").Append(lvl.Id).Append('\n');
            sb.Append("name: ").Append(lvl.Name).Append('\n');
            if (!string.IsNullOrEmpty(lvl.Tutorial)) sb.Append("tutorial: ").Append(lvl.Tutorial).Append('\n');
            foreach (var kv in lvl.Meta)
            {
                if (kv.Key == "id" || kv.Key == "name" || kv.Key == "tutorial" || kv.Key == "optimal" || kv.Key == "par") continue;
                sb.Append(kv.Key).Append(": ").Append(kv.Value).Append('\n');
            }
            sb.Append("optimal: ").Append(lvl.Optimal.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("par: ").Append(lvl.Par.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("grid:\n");
            for (int y = lvl.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < lvl.Width; x++)
                {
                    if (x > 0) sb.Append(' ');
                    sb.Append(grid[y, x]);
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
