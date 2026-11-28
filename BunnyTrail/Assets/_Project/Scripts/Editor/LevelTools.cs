using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BunnyTrail.Core;
using UnityEditor;
using UnityEngine;

namespace BunnyTrail.EditorTools
{
    /// <summary>Level validation (solver) and a small visual level editor.</summary>
    public static class LevelTools
    {
        public const string LevelsDir = "Assets/_Project/Resources/Levels";

        [MenuItem("Bunny Trail/Validate All Levels")]
        public static void ValidateAllMenu() => ValidateAll(true);

        /// <summary>Headless: -executeMethod BunnyTrail.EditorTools.LevelTools.ValidateAllBatch</summary>
        public static void ValidateAllBatch()
        {
            bool ok = ValidateAll(true);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool ValidateAll(bool writeBack)
        {
            int bad = 0, count = 0;
            foreach (var f in Directory.GetFiles(LevelsDir, "*.txt", SearchOption.AllDirectories).OrderBy(x => x))
            {
                count++;
                var text = File.ReadAllText(f);
                LevelDef lvl;
                try { lvl = LevelParser.Parse(text); }
                catch (LevelParseException e) { Debug.LogError("[BT] " + f + ": " + e.Message); bad++; continue; }
                var rep = LevelValidator.Validate(lvl, 2000000);
                if (!rep.Ok)
                {
                    bad++;
                    Debug.LogError("[BT] " + f + ": " + string.Join("; ", rep.Errors));
                    continue;
                }
                foreach (var w in rep.Warnings) Debug.LogWarning("[BT] " + f + ": " + w);
                if (writeBack)
                {
                    text = SetKey(text, "optimal", rep.Solve.Optimal.ToString());
                    text = SetKey(text, "par", rep.SuggestedPar.ToString());
                    File.WriteAllText(f, text);
                }
                Debug.Log("[BT] ok " + Path.GetFileName(f) + " optimal=" + rep.Solve.Optimal + " par=" + rep.SuggestedPar);
            }
            AssetDatabase.Refresh();
            Debug.Log("[BT] Validated " + count + " levels, " + bad + " failed");
            return bad == 0;
        }

        static string SetKey(string text, string key, string value)
        {
            var rx = new Regex("^" + key + @":.*$", RegexOptions.Multiline);
            if (rx.IsMatch(text)) return rx.Replace(text, key + ": " + value, 1);
            int g = text.IndexOf("grid:", System.StringComparison.Ordinal);
            return text.Insert(g, key + ": " + value + "\n");
        }
    }

    public sealed class LevelEditorWindow : EditorWindow
    {
        string _path = "";
        string _id = "", _name = "", _tutorial = "";
        int _w = 6, _h = 8;
        char[,] _grid;
        char _brush = '.';
        string _status = "";
        Vector2 _scroll;

        static readonly (char c, string label)[] Palette =
        {
            ('.', "Grass"), ('#', "Wall"), ('~', "Water"), ('R', "Rabbit"), ('C', "Carrot"),
            ('B', "Crate"), ('O', "Rock"), ('H', "Rock ↔"), ('V', "Rock ↕"), ('P', "Rock ✥"),
            ('T', "Thorn"), ('K', "Cracked"), ('A', "Acorn"),
            ('1', "Log 1"), ('2', "Log 2"), ('3', "Log 3"), ('4', "Log 4"), ('5', "Log 5"), ('6', "Log 6"),
            ('a', "Plate a"), ('b', "Plate b"), ('c', "Plate c"),
            ('D', "Gate a"), ('E', "Gate b"), ('F', "Gate c"), ('X', "Bramble a"), ('Y', "Bramble b"), ('Z', "Bramble c"),
        };

        [MenuItem("Bunny Trail/Level Editor")]
        public static void Open() => GetWindow<LevelEditorWindow>("Level Editor");

        void OnEnable() { if (_grid == null) NewGrid(); }

        void NewGrid()
        {
            _grid = new char[_h, _w];
            for (int y = 0; y < _h; y++) for (int x = 0; x < _w; x++) _grid[y, x] = '.';
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open...")) Load();
            if (GUILayout.Button("Save")) Save(false);
            if (GUILayout.Button("Save As...")) Save(true);
            if (GUILayout.Button("Validate")) Validate();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("File", string.IsNullOrEmpty(_path) ? "(unsaved)" : _path);
            _id = EditorGUILayout.TextField("Id", _id);
            _name = EditorGUILayout.TextField("Name", _name);
            _tutorial = EditorGUILayout.TextField("Tutorial tips", _tutorial);
            EditorGUILayout.BeginHorizontal();
            int nw = EditorGUILayout.IntSlider("Width", _w, 3, 8);
            int nh = EditorGUILayout.IntSlider("Height", _h, 3, 10);
            EditorGUILayout.EndHorizontal();
            if (nw != _w || nh != _h) Resize(nw, nh);

            EditorGUILayout.Space();
            int perRow = 7;
            for (int i = 0; i < Palette.Length; i += perRow)
            {
                EditorGUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + perRow, Palette.Length); k++)
                {
                    var (c, label) = Palette[k];
                    var style = new GUIStyle(GUI.skin.button) { fontStyle = c == _brush ? FontStyle.Bold : FontStyle.Normal };
                    if (GUILayout.Toggle(c == _brush, c + " " + label, style)) _brush = c;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.Space();
            for (int y = 0; y < _h; y++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int x = 0; x < _w; x++)
                {
                    var c = _grid[y, x];
                    var prev = GUI.backgroundColor;
                    GUI.backgroundColor = ColorFor(c);
                    if (GUILayout.Button(c.ToString(), GUILayout.Width(40), GUILayout.Height(40))) _grid[y, x] = _brush;
                    GUI.backgroundColor = prev;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.HelpBox(_status, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        static Color ColorFor(char c)
        {
            switch (c)
            {
                case '#': return new Color(0.3f, 0.6f, 0.3f);
                case '~': return new Color(0.5f, 0.75f, 1f);
                case 'R': return Color.white;
                case 'C': return new Color(1f, 0.6f, 0.2f);
                case 'B': return new Color(0.8f, 0.55f, 0.3f);
                case 'T': case 'X': case 'Y': case 'Z': return new Color(0.4f, 0.55f, 0.35f);
                case 'A': return new Color(0.85f, 0.6f, 0.3f);
                case 'a': case 'b': case 'c': return new Color(1f, 0.9f, 0.4f);
                case 'D': case 'E': case 'F': return new Color(0.7f, 0.45f, 0.25f);
                default:
                    if (char.IsDigit(c)) return new Color(0.75f, 0.5f, 0.3f);
                    if ("OHVPK".IndexOf(c) >= 0) return new Color(0.65f, 0.65f, 0.65f);
                    return new Color(0.75f, 0.9f, 0.6f);
            }
        }

        void Resize(int w, int h)
        {
            var g = new char[h, w];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) g[y, x] = y < _h && x < _w ? _grid[y, x] : '.';
            _grid = g; _w = w; _h = h;
        }

        string ToText()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("id: ").Append(_id).Append('\n').Append("name: ").Append(_name).Append('\n');
            if (!string.IsNullOrEmpty(_tutorial)) sb.Append("tutorial: ").Append(_tutorial).Append('\n');
            sb.Append("grid:\n");
            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++) { if (x > 0) sb.Append(' '); sb.Append(_grid[y, x]); }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        void Load()
        {
            var p = EditorUtility.OpenFilePanel("Open level", LevelTools.LevelsDir, "txt");
            if (string.IsNullOrEmpty(p)) return;
            var lvl = LevelParser.Parse(File.ReadAllText(p));
            var text = LevelParser.Write(lvl);
            var rows = text.Substring(text.IndexOf("grid:") + 6).Trim().Split('\n');
            _h = rows.Length; _w = rows[0].Replace(" ", "").Length;
            _grid = new char[_h, _w];
            for (int y = 0; y < _h; y++) { var r = rows[y].Replace(" ", ""); for (int x = 0; x < _w; x++) _grid[y, x] = r[x]; }
            _id = lvl.Id; _name = lvl.Name; _tutorial = lvl.Tutorial; _path = p;
            _status = "Loaded";
        }

        void Save(bool askPath)
        {
            if (askPath || string.IsNullOrEmpty(_path))
            {
                var p = EditorUtility.SaveFilePanel("Save level", LevelTools.LevelsDir, "L00", "txt");
                if (string.IsNullOrEmpty(p)) return;
                _path = p;
            }
            File.WriteAllText(_path, ToText());
            AssetDatabase.Refresh();
            _status = "Saved " + _path;
        }

        void Validate()
        {
            try
            {
                var lvl = LevelParser.Parse(ToText());
                var rep = LevelValidator.Validate(lvl, 2000000);
                _status = rep.Ok ? "Valid! optimal=" + rep.Solve.Optimal + " par=" + rep.SuggestedPar + " (" + rep.Solve.Explored + " states)"
                    : "Problems: " + string.Join("; ", rep.Errors);
            }
            catch (LevelParseException e) { _status = "Parse error: " + e.Message; }
        }
    }
}
