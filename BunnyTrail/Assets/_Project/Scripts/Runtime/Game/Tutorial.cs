using System;
using System.Collections.Generic;
using BunnyTrail.Core;

namespace BunnyTrail
{
    /// <summary>
    /// Data-driven, contextual tutorial tips. A level's "tutorial:" header lists one or more tip ids
    /// (comma separated). Each tip shows once per install; level 1 also guides the first move and GO.
    /// </summary>
    public sealed class Tutorial
    {
        public static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
        {
            { "swipe_log", "Bunny is hungry! Swipe the log out of the way." },
            { "go", "The way is clear! Press GO to hop to the carrot." },
            { "orientation", "Logs only slide along their length, until they bump into something." },
            { "stars", "Fewer moves earn more stars. The star targets are shown at the top!" },
            { "undo", "Oops? Use Undo to take back a move, or Reset to start over." },
            { "crate", "Crates move one step in any direction." },
            { "gap", "Bunny can't swim! Push a crate into the water to make a bridge." },
            { "rock", "Grey rocks never move. Use them to stop sliding logs!" },
            { "plate", "Put something on the flower button to open the gate with the same colour." },
            { "multi_plate", "This gate only opens when ALL of its coloured buttons are pressed." },
            { "pushrock", "Carved rocks can be pushed one step in the directions shown." },
            { "thorn", "Thorn bushes can't be moved... but they don't like acorns!" },
            { "acorn", "Move an acorn next to thorns, tap it, then press the flame to pop it!" },
            { "cracked", "Cracked stones crumble when an acorn pops right next to them." },
            { "hint", "Stuck? The light bulb shows a helpful next move." },
            { "thorn_gate", "Bramble hedges shrink away while their coloured button is pressed." },
            { "forest", "Welcome to the Enchanted Forest! Think a few moves ahead here." },
            { "mushroom", "Mushroom Valley is full of buttons and gates. Decide which button to press first!" },
            { "autumn", "Autumn Woods: long logs and crunchy brambles. Acorns will be handy!" },
            { "frozen", "Ice blocks slide in any direction until they bump into something. Brrr!" },
            { "orchard", "Blossom Orchard: some gates need two buttons pressed at the same time." },
            { "beach", "Sunny Shore has lots of water. Crates make bridges, but ice won't sink!" },
            { "night", "Starlight Garden: everything you've learned, under the stars." },
            { "candy", "Candy Garden: carved rocks, ice and acorns. Sweet puzzles ahead!" },
            { "kingdom", "The Carrot Kingdom! The trickiest gardens of all. Bunny believes in you!" },
        };

        readonly GameController _game;
        readonly List<string> _ids = new List<string>();
        bool _guidedFirstMove;
        bool _disposed;

        public Tutorial(GameController game)
        {
            _game = game;
            var t = game.Session.Level.Tutorial;
            if (!string.IsNullOrEmpty(t))
                foreach (var id in t.Split(','))
                    if (id.Trim().Length > 0) _ids.Add(id.Trim());
            _game.ActionApplied += OnAction;
            _game.GoFailed += OnGoFailed;
        }

        public void Dispose()
        {
            _disposed = true;
            _game.ActionApplied -= OnAction;
            _game.GoFailed -= OnGoFailed;
            App.I?.UI.GetScreen<GameScreen>()?.HideTip();
        }

        bool Seen(string id) => App.I.Save.Data.tutorials.Contains(id);

        void MarkSeen(string id)
        {
            var d = App.I.Save.Data;
            if (!d.tutorials.Contains(id)) { d.tutorials.Add(id); App.I.Save.Save(); }
        }

        string NextUnseen()
        {
            foreach (var id in _ids) if (!Seen(id)) return id;
            return null;
        }

        public void OnStart()
        {
            if (_disposed) return;
            var id = NextUnseen();
            if (id == null) return;
            Show(id);
            if (id == "swipe_log")
            {
                _guidedFirstMove = true;
                var res = Solver.Solve(_game.Session.State.Clone(), 20000, 10);
                if (res.Solved && res.Solution.Count > 0) _game.Board.ShowHint(res.Solution[0]);
            }
        }

        void Show(string id)
        {
            if (!Tips.TryGetValue(id, out var text)) return;
            MarkSeen(id);
            App.I.UI.GetScreen<GameScreen>().ShowTip(text, id == "go");
        }

        void OnAction(PuzzleAction a)
        {
            if (_disposed) return;
            if (_guidedFirstMove)
            {
                _guidedFirstMove = false;
                if (Pathfinder.HasPath(_game.Session.State)) { Show("go"); return; }
            }
            if (Pathfinder.HasPath(_game.Session.State) && !Seen("go")) { Show("go"); return; }
            var next = NextUnseen();
            if (next != null && _game.Session.Moves >= 1) Show(next);
            else App.I.UI.GetScreen<GameScreen>().HideTip();
        }

        void OnGoFailed()
        {
            if (_disposed) return;
            if (!Seen("undo")) Show("undo");
        }

        public void OnWin()
        {
            if (_disposed) return;
            App.I.UI.GetScreen<GameScreen>().HideTip();
        }
    }
}
