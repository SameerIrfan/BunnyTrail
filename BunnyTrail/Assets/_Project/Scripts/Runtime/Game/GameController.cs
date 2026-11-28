using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BunnyTrail.Core;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>Runs one level: input → rules → view, undo/reset/hint/GO, victory.</summary>
    public sealed class GameController : MonoBehaviour
    {
        public PuzzleSession Session { get; private set; }
        public LevelEntry Entry { get; private set; }
        public BoardView Board { get; private set; }
        public bool Busy { get; private set; }
        public bool Finished { get; private set; }
        public int HintsUsed { get; private set; }
        public event Action Changed;
        public event Action<PuzzleAction> ActionApplied;
        public event Action GoFailed;

        BoardInput _input;
        Tutorial _tutorial;
        CancellationTokenSource _hintCancel;
        readonly List<Dir> _legal = new List<Dir>(4);

        App A => App.I;

        public void StartLevel(LevelEntry e)
        {
            StopAllCoroutines();
            _hintCancel?.Cancel();
            Entry = e;
            Finished = false;
            Busy = false;
            HintsUsed = 0;
            Session = new PuzzleSession(e.Def, Economy.UndosPerLevel);
            if (Board == null)
            {
                var go = new GameObject("Board");
                Board = go.AddComponent<BoardView>();
                _input = go.AddComponent<BoardInput>();
                _input.Board = Board;
                _input.CanInteract = () => !Busy && !Finished && !A.UI.HasPopup && !A.UI.InputBlocked;
                _input.OnAction = Perform;
                _input.OnSelect = Select;
                _input.OnTapStatic = TapStatic;
            }
            Board.gameObject.SetActive(true);
            Board.transform.position = Vector3.zero;
            Board.Build(e.Def, Session.State, e.World.Theme);
            A.Cam.SetTheme(e.World.Theme);
            A.Cam.FitBoard(Board.BoardSize, Board.transform.position);
            Board.PlayIntro();
            A.Audio.PlayMusic(e.World.Music);
            Board.Rabbit.IdleSounds = false;
            _hintCancel = new CancellationTokenSource();
            PrecomputeSolution();
            _tutorial = new Tutorial(this);
            Analytics.Log("level_start", e.Id);
            Changed?.Invoke();
            Tw.Delay(0.6f, () => { if (this && Entry == e) _tutorial.OnStart(); }, this);
        }

        public void Hide()
        {
            StopAllCoroutines();
            _hintCancel?.Cancel();
            Tw.Kill(this);
            _tutorial?.Dispose();
            if (Board) { Board.ClearSelection(); Board.ClearHint(); Board.gameObject.SetActive(false); }
            Fx.Inst.Clear();
            Entry = null;
        }

        // ------------------------------------------------------------------ input

        void Select(int obj)
        {
            if (obj < 0) { Board.ClearSelection(); return; }
            _legal.Clear();
            foreach (var d in DirUtil.All)
                if (Session.IsLegal(PuzzleAction.Move(obj, d))) _legal.Add(d);
            var def = Session.Level.Objects[obj];
            bool canIgnite = def.Kind == ObjKind.Acorn;
            Board.ShowSelection(obj, _legal, canIgnite);
            A.Audio.Play("sfx_select", 0.7f);
            if (_legal.Count == 0 && !canIgnite) A.UI.Toast("This one is stuck right now. Try moving something else!", 1.8f);
        }

        void TapStatic(int obj)
        {
            Board.ClearSelection();
            Board.Wiggle(obj);
            A.Audio.Play("sfx_bump", 0.6f);
            var kind = Session.Level.Objects[obj].Kind;
            string msg = kind == ObjKind.Thorn ? "Prickly! Thorn bushes only go away with a pop from an acorn."
                : kind == ObjKind.Cracked ? "Cracked stone! An acorn pop next to it will break it."
                : "This rock is far too heavy to move.";
            A.UI.Toast(msg, 2.2f);
        }

        public void Perform(PuzzleAction a)
        {
            if (Busy || Finished) return;
            var result = Session.Apply(a);
            if (!result.Success)
            {
                if (a.Kind == ActionKind.Move) Board.Bump(a.Obj, a.Dir);
                Haptics.Light();
                return;
            }
            Board.ClearSelection();
            Board.ClearHint();
            Busy = true;
            Haptics.Light();
            float dur = Board.PlayResult(result, Session.State);
            Changed?.Invoke();
            ActionApplied?.Invoke(a);
            Tw.Delay(dur, () =>
            {
                Busy = false;
                Changed?.Invoke();
                // keep acorn selected after moving it, so the ignite button is right there
                if (a.Kind == ActionKind.Move && Session.State.Alive[a.Obj] && Session.Level.Objects[a.Obj].Kind == ObjKind.Acorn)
                    Select(a.Obj);
            }, this);
        }

        // ------------------------------------------------------------------ buttons

        public void Undo()
        {
            if (Busy || Finished) return;
            if (!Session.HasHistory) { A.UI.Toast("Nothing to undo yet!", 1.4f); return; }
            if (Session.UndosLeft <= 0)
            {
                A.UI.Popup<OutOfUndosPopup>("More Undos?", new Vector2(880, 820));
                return;
            }
            Session.Undo();
            Board.ClearSelection();
            Board.ClearHint();
            A.Audio.Play("sfx_undo");
            Busy = true;
            float d = Board.SyncTo(Session.State, true);
            Changed?.Invoke();
            Tw.Delay(d, () => { Busy = false; Changed?.Invoke(); }, this);
        }

        public void GrantUndos(int n)
        {
            Session.UndosLeft += n;
            Changed?.Invoke();
        }

        public void ResetBoard()
        {
            if (Busy || Finished) return;
            if (!Session.HasHistory) return;
            Session.Reset();
            Board.ClearSelection();
            Board.ClearHint();
            A.Audio.Play("sfx_reset");
            Busy = true;
            float d = Board.SyncTo(Session.State, true);
            Changed?.Invoke();
            Tw.Delay(d, () => { Busy = false; Changed?.Invoke(); }, this);
        }

        /// <summary>Called by the HUD hint button.</summary>
        public void RequestHint()
        {
            if (Busy || Finished) return;
            if (Board.HasHint) return;
            if (A.Economy.Hints > 0)
            {
                ComputeHint(() => A.Economy.UseHint());
                return;
            }
            A.UI.Popup<HintPopup>("Need a Hint?", new Vector2(880, 820));
        }

        // Known optimal continuations: state key -> next move. Seeded by a background solve at level start
        // (so even the hardest level gets instant hints) and extended by every successful hint search.
        readonly System.Collections.Concurrent.ConcurrentDictionary<string, PuzzleAction> _known =
            new System.Collections.Concurrent.ConcurrentDictionary<string, PuzzleAction>();

        void Learn(BoardState from, List<PuzzleAction> solution)
        {
            var s = from.Clone();
            foreach (var a in solution)
            {
                _known[s.Key()] = a;
                if (!Rules.Apply(s, a)) break;
            }
        }

        void PrecomputeSolution()
        {
            _known.Clear();
            var start = Session.State.Clone();
            var level = Session.Level;
            var token = _hintCancel.Token;
            Task.Run(() =>
            {
                var res = Solver.Solve(start, 3000000, 60, token);
                if (res.Solved && Session != null && Session.Level == level) Learn(start, res.Solution);
            }, token);
        }

        /// <summary>Show the next optimal move from the current state. Runs the solver on a worker thread if needed.
        /// <paramref name="onShown"/> runs when a hint was displayed, <paramref name="onFailed"/> when none could be shown.</summary>
        public void ComputeHint(Action onShown, Action onFailed = null)
        {
            if (_known.TryGetValue(Session.State.Key(), out var known))
            {
                ShowHintAction(known, onShown);
                return;
            }
            var token = _hintCancel.Token;
            var snapshot = Session.State.Clone();
            var level = Session.Level;
            Busy = true;
            Changed?.Invoke();
            Task.Run(() => Solver.Solve(snapshot, 150000, 40, token), token).ContinueWith(t =>
            {
                MainThread.Post(() =>
                {
                    if (this == null || token.IsCancellationRequested || Session == null || Session.Level != level) return;
                    Busy = false;
                    var res = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                    if (res != null && res.Solved && res.Solution.Count > 0)
                    {
                        Learn(snapshot, res.Solution);
                        ShowHintAction(res.Solution[0], onShown);
                    }
                    else if (res != null && res.Solved)
                    {
                        A.UI.Toast("The path is already clear. Press GO!", 2f);
                        onFailed?.Invoke();
                    }
                    else if (res != null && res.HitLimit)
                    {
                        A.UI.Toast("Hints work best from the start. Tap Reset, then ask again!", 2.6f);
                        onFailed?.Invoke();
                    }
                    else
                    {
                        A.UI.Toast("Hmm, this board can't be solved any more. Try Reset!", 2.4f);
                        onFailed?.Invoke();
                    }
                    Changed?.Invoke();
                });
            });
        }

        void ShowHintAction(PuzzleAction a, Action onShown)
        {
            Board.ShowHint(a);
            A.Audio.Play("sfx_hint");
            HintsUsed++;
            onShown?.Invoke();
            Analytics.Log("hint_used", Entry.Id);
            Changed?.Invoke();
        }

        public void Go()
        {
            if (Busy || Finished) return;
            Board.ClearSelection();
            StartCoroutine(GoRoutine());
        }

        IEnumerator GoRoutine()
        {
            Busy = true;
            Changed?.Invoke();
            var path = Session.TryGo();
            var rabbit = Board.Rabbit;
            if (path == null)
            {
                Analytics.Log("level_fail_go", Entry.Id);
                var partial = Pathfinder.PathTowardCarrot(Session.State);
                if (partial.Count > 1)
                {
                    yield return rabbit.HopPath(ToLocal(partial, 1, partial.Count - 1), Orders(partial, 1, partial.Count - 1));
                }
                yield return rabbit.Confused();
                A.UI.Toast("The path is still blocked!", 1.8f);
                GoFailed?.Invoke();
                if (partial.Count > 1)
                {
                    var back = new List<GridPos>(partial);
                    back.Reverse();
                    yield return rabbit.HopPath(ToLocal(back, 1, back.Count - 1), Orders(back, 1, back.Count - 1), null, 0.18f);
                }
                rabbit.Face(Session.Level.Carrot.X >= Session.Level.Rabbit.X ? 1 : -1);
                Busy = false;
                Changed?.Invoke();
                yield break;
            }

            Finished = true;
            Board.ClearHint();
            _tutorial?.OnWin();
            yield return rabbit.Excited();
            // hop to the cell before the carrot, then eat
            if (path.Count > 2) yield return rabbit.HopPath(ToLocal(path, 1, path.Count - 2), Orders(path, 1, path.Count - 2));
            var carrot = Session.Level.Carrot;
            var last = path[path.Count - 2];
            if (carrot.X != last.X) rabbit.Face(carrot.X > last.X ? 1 : -1);
            yield return rabbit.Eat(Board);
            StartCoroutine(rabbit.Celebrate(2));
            A.Audio.Play("sfx_win");
            Haptics.Success();
            Fx.Confetti(A.Cam.transform.position + new Vector3(0, A.Cam.Cam.orthographicSize * 0.9f, 10), 60, A.Cam.Cam.orthographicSize * A.Cam.Cam.aspect * 2);
            yield return new WaitForSeconds(0.9f);
            OnVictory();
        }

        List<Vector3> ToLocal(List<GridPos> path, int from, int to)
        {
            var list = new List<Vector3>();
            for (int i = from; i <= to && i < path.Count; i++) list.Add(Board.RabbitSpot(path[i]));
            return list;
        }

        List<int> Orders(List<GridPos> path, int from, int to)
        {
            var list = new List<int>();
            for (int i = from; i <= to && i < path.Count; i++) list.Add(Board.RabbitOrder(path[i]));
            return list;
        }

        void OnVictory()
        {
            var lvl = Session.Level;
            int moves = Session.Moves;
            int stars = Scoring.Stars(moves, lvl.Optimal, lvl.Par);
            bool worldWasComplete = A.Progress.IsWorldComplete(Entry.World);
            int prevStars = A.Progress.Record(Entry, stars, moves);
            int coins = Economy.CoinsForResult(prevStars, stars);
            bool worldNowComplete = !worldWasComplete && A.Progress.IsWorldComplete(Entry.World);
            if (worldNowComplete) coins += Economy.WorldCompleteBonus;
            if (coins > 0) A.Economy.AddCoins(coins);
            A.Ads.OnLevelCompleted();
            A.Rewards.OnLevelCompleted(stars);
            Analytics.Log("level_complete", Entry.Id + " stars=" + stars + " moves=" + moves + " hints=" + HintsUsed);
            var p = A.UI.Popup<VictoryPopup>(stars == 3 ? "Perfect!" : stars == 2 ? "Yummy!" : "Well Done!", new Vector2(900, 1330));
            p.Setup(Entry, stars, moves, coins, prevStars == 0, worldNowComplete);
        }

        void OnDestroy() => _hintCancel?.Cancel();
    }

    /// <summary>Runs callbacks from worker threads on the Unity main thread.</summary>
    public sealed class MainThread : MonoBehaviour
    {
        static MainThread _inst;
        static readonly Queue<Action> _queue = new Queue<Action>();

        public static void Init()
        {
            if (_inst) return;
            var go = new GameObject("MainThread");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<MainThread>();
        }

        public static void Post(Action a) { lock (_queue) _queue.Enqueue(a); }

        void Update()
        {
            while (true)
            {
                Action a;
                lock (_queue) { if (_queue.Count == 0) break; a = _queue.Dequeue(); }
                try { a(); } catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
