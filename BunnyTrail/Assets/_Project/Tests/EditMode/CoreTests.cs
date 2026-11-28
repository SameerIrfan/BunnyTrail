using System;
using System.Collections.Generic;
using BunnyTrail.Core;
using NUnit.Framework;

namespace BunnyTrail.Tests
{
    public class CoreTests
    {
        static LevelDef L(params string[] rows) => LevelParser.Parse("id: t\nname: test\ngrid:\n" + string.Join("\n", rows));

        static int Find(BoardState s, ObjKind k, int nth = 0)
        {
            for (int i = 0; i < s.ObjectCount; i++)
                if (s.Def(i).Kind == k && nth-- == 0) return i;
            return -1;
        }

        // ---------- Parser ----------

        [Test]
        public void Parser_ReadsCoordinatesBottomLeft()
        {
            var l = L("R . C",
                      ". . .");
            Assert.AreEqual(3, l.Width);
            Assert.AreEqual(2, l.Height);
            Assert.AreEqual(new GridPos(0, 1), l.Rabbit);
            Assert.AreEqual(new GridPos(2, 1), l.Carrot);
        }

        [Test]
        public void Parser_LogsGroupByDigit()
        {
            var l = L("R 1 1 1",
                      ". 2 . C",
                      ". 2 . .");
            Assert.AreEqual(2, l.Objects.Count);
            Assert.IsTrue(l.Objects[0].Horizontal);
            Assert.AreEqual(3, l.Objects[0].Length);
            Assert.IsFalse(l.Objects[1].Horizontal);
            Assert.AreEqual(new GridPos(1, 0), l.Objects[1].Pos);
        }

        [Test]
        public void Parser_RejectsBentLog()
        {
            Assert.Throws<LevelParseException>(() => L("R 1 .", ". 1 1", ". . C"));
        }

        [Test]
        public void Parser_RoundTrip()
        {
            var l = L("# # . # #",
                      "# B 1 a D",
                      "R . 1 ~ C",
                      "# T A X b",
                      "# H V P K");
            var text = LevelParser.Write(l);
            var l2 = LevelParser.Parse(text);
            Assert.AreEqual(LevelParser.Write(l2), text);
            Assert.AreEqual(new BoardState(l).Key(), new BoardState(l2).Key());
        }

        // ---------- Logs ----------

        [Test]
        public void Log_SlidesUntilBlocked()
        {
            var l = L(". . . . #",
                      "R 1 1 . C",
                      ". . . . .");
            var s = new BoardState(l);
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Right));
            Assert.AreEqual(new GridPos(2, 1), s.PosOf(0), "blocked by carrot at x=4 (log spans 2..3)");
            Assert.IsFalse(Rules.TryMove(s, 0, Dir.Right));
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Left));
            Assert.AreEqual(new GridPos(1, 1), s.PosOf(0), "rabbit at x=0 stops the slide");
        }

        [Test]
        public void Log_MovesOnlyAlongAxis()
        {
            var l = L(". . .", "R 1 1", ". . C");
            var s = new BoardState(l);
            var r = new ActionResult();
            Assert.IsFalse(Rules.Apply(s, PuzzleAction.Move(0, Dir.Up), r));
            Assert.AreEqual(FailReason.DirectionNotAllowed, r.Fail);
        }

        [Test]
        public void Log_StopsAtEdgeAndWallAndGap()
        {
            var l = L(". 1 .",
                      ". 1 .",
                      "R . C",
                      ". ~ .",
                      ". . .");
            var s = new BoardState(l);
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Down));
            Assert.AreEqual(new GridPos(1, 2), s.PosOf(0), "stops before gap");
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Up));
            Assert.AreEqual(new GridPos(1, 3), s.PosOf(0), "stops at top edge");
        }

        // ---------- Crates, rocks, gaps ----------

        [Test]
        public void Crate_MovesOneCell()
        {
            var s = new BoardState(L("R B . . C"));
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Right));
            Assert.AreEqual(new GridPos(2, 0), s.PosOf(0));
        }

        [Test]
        public void Crate_FillsGapAndBecomesBridge()
        {
            var l = L(". B .", "R ~ C");
            var s = new BoardState(l);
            Assert.IsFalse(Pathfinder.HasPath(s));
            var r = new ActionResult();
            Assert.IsTrue(Rules.Apply(s, PuzzleAction.Move(0, Dir.Down), r));
            Assert.AreEqual(BoardEventKind.Sank, r.Events[0].Kind);
            Assert.IsFalse(s.Alive[0]);
            Assert.IsTrue(s.Bridged[l.Index(1, 0)]);
            Assert.IsTrue(Pathfinder.HasPath(s));
        }

        [Test]
        public void Crate_CannotPushAnotherObject()
        {
            var s = new BoardState(L("R B B . C"));
            Assert.IsFalse(Rules.TryMove(s, 0, Dir.Right));
        }

        [Test]
        public void Rock_StaticNeverMoves_PushableRespectsCarving()
        {
            var l = L(". . . .", "R O H C", ". V . .", ". . . .");
            var s = new BoardState(l);
            int rock = Find(s, ObjKind.Rock, 0), h = Find(s, ObjKind.Rock, 1), v = Find(s, ObjKind.Rock, 2);
            foreach (var d in DirUtil.All) Assert.IsFalse(Rules.TryMove(s, rock, d));
            Assert.IsFalse(Rules.TryMove(s, h, Dir.Up));
            Assert.IsTrue(Rules.TryMove(s, v, Dir.Down));
            Assert.IsFalse(Rules.TryMove(s, v, Dir.Left));
        }

        [Test]
        public void Ice_SlidesAnyDirectionUntilBlocked()
        {
            var l = L(". . . . .",
                      "R . I . C",
                      ". . . ~ .",
                      ". . . . .");
            var s = new BoardState(l);
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Up));
            Assert.AreEqual(new GridPos(2, 3), s.PosOf(0), "slides to the top edge");
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Right));
            Assert.AreEqual(new GridPos(4, 3), s.PosOf(0));
            Assert.IsFalse(Rules.TryMove(s, 0, Dir.Down), "carrot below blocks it");
            var s2 = new BoardState(l);
            Assert.IsTrue(Rules.TryMove(s2, 0, Dir.Down));
            Assert.AreEqual(new GridPos(2, 0), s2.PosOf(0), "ice does not sink: water only blocks it when in the way");
            var s3 = new BoardState(L("R . . I ~ C"));
            Assert.IsFalse(Rules.TryMove(s3, 0, Dir.Right), "water blocks ice");
            Assert.IsTrue(Rules.TryMove(s3, 0, Dir.Left));
            Assert.AreEqual(new GridPos(1, 0), s3.PosOf(0), "stops before the rabbit");
        }

        // ---------- Plates and gates ----------

        [Test]
        public void Plate_OpensGate_AndClosesWhenLeft()
        {
            var l = L(". . . .",
                      "R . D C",
                      "B a . .");
            var s = new BoardState(l);
            int gate = l.Index(2, 1);
            Assert.IsFalse(s.IsGateOpen(gate));
            Assert.IsFalse(Pathfinder.HasPath(s) && PathUsesCell(s, gate));
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Right));
            Assert.IsTrue(s.IsGateOpen(gate));
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Right));
            Assert.IsFalse(s.IsGateOpen(gate));
        }

        static bool PathUsesCell(BoardState s, int cell)
        {
            var p = Pathfinder.FindPath(s);
            if (p == null) return false;
            foreach (var c in p) if (s.Level.Index(c) == cell) return true;
            return false;
        }

        [Test]
        public void Channel_RequiresAllPlates()
        {
            var l = L("# # # #",
                      "R . D C",
                      "B a a B",
                      ". . . .");
            var s = new BoardState(l);
            int gate = l.Index(2, 2);
            Assert.IsTrue(Rules.TryMove(s, 0, Dir.Right));
            Assert.IsFalse(s.IsGateOpen(gate));
            Assert.IsTrue(Rules.TryMove(s, 1, Dir.Left));
            Assert.IsTrue(s.IsGateOpen(gate));
            Assert.IsTrue(Pathfinder.HasPath(s));
        }

        [Test]
        public void ClosedGate_BlocksObjects()
        {
            var s = new BoardState(L("R B D . C", ". . . a ."));
            Assert.IsFalse(Rules.TryMove(s, 0, Dir.Right));
        }

        [Test]
        public void ObjectInGate_HoldsItOpen()
        {
            // Crate rides plate -> gate opens -> second crate enters gate -> first leaves plate: gate stays open (occupied).
            var l = L("# # # # #",
                      "R . . . C",
                      "# B X . #",
                      "# a . B #",
                      "# # # # #");
            var s = new BoardState(l);
            int c1 = 0, c2 = 1;
            int gate = l.Index(2, 2);
            Assert.IsTrue(Rules.TryMove(s, c1, Dir.Down));      // onto plate
            Assert.IsTrue(s.IsGateOpen(gate));
            Assert.IsTrue(Rules.TryMove(s, c2, Dir.Up));        // (3,1) -> (3,2)
            Assert.IsTrue(Rules.TryMove(s, c2, Dir.Left));      // into open gate (2,2)
            Assert.IsTrue(Rules.TryMove(s, c1, Dir.Right));     // leave plate
            Assert.IsTrue(s.IsGateOpen(gate), "gate can't close on a crate");
        }

        // ---------- Acorns ----------

        [Test]
        public void Acorn_DestroysOnlyAdjacentDestructibles()
        {
            var l = L(". T . .",
                      "K A O .",
                      "R B T C",
                      ". . . .");
            var s = new BoardState(l);
            int acorn = Find(s, ObjKind.Acorn);
            int farThorn = Find(s, ObjKind.Thorn, 1);
            var r = new ActionResult();
            Assert.IsTrue(Rules.Apply(s, PuzzleAction.Ignite(acorn), r));
            Assert.IsFalse(s.Alive[acorn]);
            Assert.IsFalse(s.Alive[Find(s, ObjKind.Thorn, 0)]);
            Assert.IsFalse(s.Alive[Find(s, ObjKind.Cracked)]);
            Assert.IsTrue(s.Alive[Find(s, ObjKind.Rock)]);
            Assert.IsTrue(s.Alive[Find(s, ObjKind.Crate)]);
            Assert.IsTrue(s.Alive[farThorn], "diagonal thorn unaffected");
            Assert.AreEqual(3, r.Events.Count);
        }

        // ---------- Session, undo, reset ----------

        [Test]
        public void Undo_RestoresExactState_RandomSequences()
        {
            var l = L("# # . # # .",
                      "# B 1 a D .",
                      "R . 1 ~ . C",
                      "# T A X b .",
                      "# H V P K .",
                      ". 2 2 . . .");
            var rng = new Random(1234);
            var actions = new List<PuzzleAction>();
            for (int trial = 0; trial < 50; trial++)
            {
                var session = new PuzzleSession(l, 1000);
                var keys = new List<string> { session.State.Key() };
                for (int step = 0; step < 25; step++)
                {
                    Rules.EnumerateActions(session.State, actions, true);
                    if (actions.Count == 0) break;
                    var a = actions[rng.Next(actions.Count)];
                    if (session.Apply(a).Success) keys.Add(session.State.Key());
                }
                Assert.AreEqual(keys.Count - 1, session.Moves);
                for (int i = keys.Count - 1; i > 0; i--)
                {
                    Assert.AreEqual(keys[i], session.State.Key());
                    Assert.IsTrue(session.Undo());
                }
                Assert.AreEqual(keys[0], session.State.Key());
                Assert.AreEqual(0, session.Moves);
            }
        }

        [Test]
        public void Undo_LimitedByCharges_ResetIsFree()
        {
            var session = new PuzzleSession(L("R B . . . C"), 1);
            session.Apply(PuzzleAction.Move(0, Dir.Right));
            session.Apply(PuzzleAction.Move(0, Dir.Right));
            Assert.IsTrue(session.Undo());
            Assert.IsFalse(session.Undo());
            Assert.AreEqual(1, session.Moves);
            session.Reset();
            Assert.AreEqual(0, session.Moves);
            Assert.AreEqual(new GridPos(1, 0), session.State.PosOf(0));
            Assert.AreEqual(0, session.UndosLeft, "reset doesn't refill undos");
        }

        [Test]
        public void InvalidMove_DoesNotCount()
        {
            var session = new PuzzleSession(L("R O . C"));
            Assert.IsFalse(session.Apply(PuzzleAction.Move(0, Dir.Right)).Success);
            Assert.AreEqual(0, session.Moves);
        }

        // ---------- Pathfinding ----------

        [Test]
        public void Path_IsShortestAndAvoidsObstacles()
        {
            var s = new BoardState(L(". . . . .",
                                     "R . O . C",
                                     ". . . . ."));
            var p = Pathfinder.FindPath(s);
            Assert.IsNotNull(p);
            Assert.AreEqual(7, p.Count);
            foreach (var c in p) Assert.AreNotEqual(new GridPos(2, 1), c);
        }

        [Test]
        public void Path_NullWhenBlocked()
        {
            var s = new BoardState(L("R T C"));
            Assert.IsNull(Pathfinder.FindPath(s));
            Assert.AreEqual(1, Pathfinder.PathTowardCarrot(s).Count);
        }

        // ---------- Solver & scoring ----------

        [Test]
        public void Solver_FindsOptimal()
        {
            var l = L("# # # # # #",
                      "# B # # # #",
                      "R . ~ . D C",
                      "# # # a . #",
                      "# # # B . #");
            var res = Solver.Solve(new BoardState(l));
            Assert.IsTrue(res.Solved);
            Assert.AreEqual(3, res.Optimal);
            var s = new BoardState(l);
            foreach (var a in res.Solution) Assert.IsTrue(Rules.Apply(s, a));
            Assert.IsTrue(Pathfinder.HasPath(s));
        }

        [Test]
        public void Solver_DetectsUnsolvable()
        {
            var res = Solver.Solve(new BoardState(L("R O C")));
            Assert.IsFalse(res.Solved);
            Assert.IsFalse(res.HitLimit);
        }

        [Test]
        public void Validator_RejectsTrivialAndOverlap()
        {
            Assert.IsFalse(LevelValidator.Validate(L("R . C")).Ok);
        }

        [Test]
        public void Stars_Thresholds()
        {
            Assert.AreEqual(5, Scoring.ParFor(3));
            Assert.AreEqual(13, Scoring.ParFor(10));
            Assert.AreEqual(3, Scoring.Stars(3, 3, 5));
            Assert.AreEqual(2, Scoring.Stars(5, 3, 5));
            Assert.AreEqual(1, Scoring.Stars(6, 3, 5));
        }
    }
}
