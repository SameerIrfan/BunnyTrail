using System;
using System.Collections.Generic;
using BunnyTrail.Core;
using Terrain = BunnyTrail.Core.Terrain;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>Renders a BoardState and animates changes. Never owns puzzle logic.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        public LevelDef Level { get; private set; }
        public string Theme { get; private set; }
        public RabbitView Rabbit { get; private set; }
        public SpriteRenderer Carrot { get; private set; }

        SpriteRenderer[] _objs;
        Vector3[] _objScale;
        readonly Dictionary<int, SpriteRenderer> _plates = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _gates = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _gateTags = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _bridges = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, bool> _plateState = new Dictionary<int, bool>();
        readonly Dictionary<int, bool> _gateState = new Dictionary<int, bool>();
        readonly List<GameObject> _selection = new List<GameObject>();
        readonly List<(SpriteRenderer sr, Dir dir)> _arrows = new List<(SpriteRenderer, Dir)>();
        SpriteRenderer _ignite;
        int _selectedObj = -1;
        readonly List<GameObject> _hint = new List<GameObject>();
        BoardState _shown;

        public int SelectedObject => _selectedObj;
        public int W => Level.Width;
        public int H => Level.Height;

        // ------------------------------------------------------------------ coordinates

        public Vector3 CellCenter(GridPos p) => transform.position + new Vector3(p.X - (W - 1) / 2f, p.Y - (H - 1) / 2f, 0);
        public Vector3 CellLocal(GridPos p) => new Vector3(p.X - (W - 1) / 2f, p.Y - (H - 1) / 2f, 0);

        public bool TryCell(Vector3 world, out GridPos p)
        {
            var local = world - transform.position;
            int x = Mathf.RoundToInt(local.x + (W - 1) / 2f);
            int y = Mathf.RoundToInt(local.y + (H - 1) / 2f);
            p = new GridPos(x, y);
            return Level.InBounds(p);
        }

        public Vector3 ObjectLocal(int obj, GridPos anchor)
        {
            var d = Level.Objects[obj];
            var last = d.Horizontal ? new GridPos(anchor.X + d.Length - 1, anchor.Y) : new GridPos(anchor.X, anchor.Y + d.Length - 1);
            return (CellLocal(anchor) + CellLocal(last)) / 2f;
        }

        public Vector3 ObjectWorld(int obj) => transform.TransformPoint(ObjectLocal(obj, _shown.PosOf(obj)));

        int OrderFor(int y) => 100 + (H - y) * 10;

        // ------------------------------------------------------------------ build

        public void Build(LevelDef lvl, BoardState state, string theme)
        {
            Level = lvl;
            Theme = theme;
            _shown = state.Clone();
            foreach (Transform c in transform) Destroy(c.gameObject);
            _plates.Clear(); _gates.Clear(); _gateTags.Clear(); _bridges.Clear(); _plateState.Clear(); _gateState.Clear();

            var baseSr = Res.NewSprite("Base", Res.Board("9s_70_board_" + theme), transform, -300);
            baseSr.drawMode = SpriteDrawMode.Sliced;
            baseSr.size = new Vector2(W + 0.62f, H + 0.62f);
            baseSr.transform.localPosition = new Vector3(0.02f, -0.03f, 0);

            int seed = lvl.Id.GetHashCode();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new GridPos(x, y);
                    int i = lvl.Index(p);
                    var t = lvl.Terrain[i];
                    var local = CellLocal(p);
                    int variant = ((x + y) % 2) * 1 + (Hash(seed, x, y) % 5 == 0 ? 2 : 0);
                    if (t == Terrain.Gap)
                    {
                        Res.NewSprite("Water", Res.Board("tile_water"), transform, -190, local);
                        var br = Res.NewSprite("Bridge", Res.Board("bridge"), transform, -150, local);
                        br.gameObject.SetActive(false);
                        _bridges[i] = br;
                        continue;
                    }
                    Res.NewSprite("Tile", Res.Board("tile_" + theme + "_" + (variant % 4)), transform, -200, local);
                    if (t == Terrain.Wall)
                    {
                        var decoSprite = Res.Board("deco_" + theme + "_" + Hash(seed, x * 7, y * 13) % 3);
                        float hpx = decoSprite ? decoSprite.rect.height : 240;
                        var deco = Res.NewSprite("Wall", decoSprite, transform, OrderFor(y) + 2, local + new Vector3(0, -0.40f + hpx * 0.36f / 192f, 0));
                        deco.flipX = Hash(seed, x, y * 3) % 2 == 0;
                    }
                    else if (t == Terrain.Plate)
                    {
                        var pl = Res.NewSprite("Plate", Res.Board("plate_up"), transform, -180, local);
                        var em = Res.NewSprite("Emblem", Res.Board("plate_emblem"), pl.transform, -179, new Vector3(0, 0.03f, 0));
                        em.color = Palette.Channels[Mathf.Clamp(lvl.Channel[i], 0, 2)];
                        em.transform.localScale = Vector3.one * 0.8f;
                        _plates[i] = pl;
                    }
                    else if (t == Terrain.Gate)
                    {
                        var g = Res.NewSprite("Gate", null, transform, OrderFor(y) + 1, local + new Vector3(0, 0.06f, 0));
                        _gates[i] = g;
                        var tag = Res.NewSprite("Tag", Res.Board("gate_tag"), g.transform, OrderFor(y) + 6, new Vector3(0, 0.32f, 0));
                        tag.color = Palette.Channels[Mathf.Clamp(lvl.Channel[i], 0, 2)];
                        tag.transform.localScale = Vector3.one * 0.75f;
                        _gateTags[i] = tag;
                    }
                }

            // Carrot
            Carrot = Res.NewSprite("Carrot", Res.Board("carrot"), transform, OrderFor(lvl.Carrot.Y) + 4, CellLocal(lvl.Carrot) + new Vector3(0, 0.02f, 0));
            Carrot.transform.localScale = Vector3.one * 0.92f;

            // Objects
            int n = lvl.Objects.Count;
            _objs = new SpriteRenderer[n];
            _objScale = new Vector3[n];
            for (int o = 0; o < n; o++)
            {
                var d = lvl.Objects[o];
                var sr = Res.NewSprite("Obj" + o + "_" + d.Kind, Res.Board(SpriteFor(d)), transform, 0, ObjectLocal(o, state.PosOf(o)));
                _objScale[o] = Vector3.one * (d.Kind == ObjKind.Log ? 0.98f : 0.95f);
                sr.transform.localScale = _objScale[o];
                _objs[o] = sr;
                sr.sortingOrder = OrderFor(state.Y[o]) + 3;
                if (!state.Alive[o]) sr.gameObject.SetActive(false);
            }

            // Rabbit
            var rgo = new GameObject("Rabbit");
            rgo.transform.SetParent(transform, false);
            Rabbit = rgo.AddComponent<RabbitView>();
            Rabbit.Build(App.I != null ? App.I.Economy.EquippedSprites() : new List<string>());
            Rabbit.transform.localPosition = RabbitSpot(lvl.Rabbit);
            Rabbit.SetOrder(OrderFor(lvl.Rabbit.Y) + 5);
            Rabbit.Face(lvl.Carrot.X >= lvl.Rabbit.X ? 1 : -1);

            RefreshMechanisms(state, false);
            RefreshBridges(state, false);
        }

        public Vector3 RabbitSpot(GridPos p) => CellLocal(p) + new Vector3(0, -0.34f, 0);
        public int RabbitOrder(GridPos p) => OrderFor(p.Y) + 5;

        static int Hash(int seed, int x, int y)
        {
            unchecked
            {
                int h = seed ^ (x * 73856093) ^ (y * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h & 0x7fffffff;
            }
        }

        static string SpriteFor(ObjDef d)
        {
            switch (d.Kind)
            {
                case ObjKind.Log: return (d.Horizontal ? "log_h" : "log_v") + d.Length;
                case ObjKind.Crate: return "crate";
                case ObjKind.Rock:
                    if (d.Push == DirMask.All) return "rock_p";
                    if (d.Push == DirMask.Horizontal) return "rock_h";
                    if (d.Push == DirMask.Vertical) return "rock_v";
                    return "rock";
                case ObjKind.Thorn: return "thorn";
                case ObjKind.Cracked: return "cracked";
                case ObjKind.Ice: return "ice";
                default: return "acorn";
            }
        }

        // ------------------------------------------------------------------ mechanisms

        void RefreshMechanisms(BoardState s, bool animate)
        {
            bool anyOn = false, anyOff = false, gateOpened = false, gateClosed = false;
            foreach (var kv in _plates)
            {
                bool pressed = s.IsPlatePressed(kv.Key);
                bool had = _plateState.TryGetValue(kv.Key, out var prev);
                _plateState[kv.Key] = pressed;
                kv.Value.sprite = Res.Board(pressed ? "plate_down" : "plate_up");
                if (had && prev != pressed && animate)
                {
                    if (pressed) anyOn = true; else anyOff = true;
                    Tw.Punch(kv.Value.transform, Vector3.one, 0.18f, 0.3f);
                }
            }
            foreach (var kv in _gates)
            {
                bool open = s.IsGateOpen(kv.Key);
                bool had = _gateState.TryGetValue(kv.Key, out var prev);
                _gateState[kv.Key] = open;
                bool thorn = Level.Gates[kv.Key] == GateStyle.Thorn;
                string spr = (thorn ? "gate_thorn_" : "gate_wood_") + (open ? "open" : "closed");
                var g = kv.Value;
                if (had && prev != open && animate)
                {
                    if (open) gateOpened = true; else gateClosed = true;
                    var tr = g.transform;
                    Tw.Scale(tr, new Vector3(1.1f, 0.2f, 1), 0.12f, Ease.InQuad).Then(() =>
                    {
                        if (!g) return;
                        g.sprite = Res.Board(spr);
                        g.sortingOrder = open ? -170 : OrderFor(Level.PosOf(kv.Key).Y) + 1;
                        Tw.Scale(tr, Vector3.one, 0.25f, Ease.OutBack);
                    });
                    var pos = transform.TransformPoint(CellLocal(Level.PosOf(kv.Key)));
                    if (thorn) Fx.Leaves(pos, 8, Palette.Thorn); else Fx.Dust(pos, 5);
                }
                else
                {
                    g.sprite = Res.Board(spr);
                    g.sortingOrder = open ? -170 : OrderFor(Level.PosOf(kv.Key).Y) + 1;
                }
                _gateTags[kv.Key].gameObject.SetActive(!open);
            }
            var a = App.I?.Audio;
            if (a != null)
            {
                if (anyOn) a.Play("sfx_plate_on");
                if (anyOff) a.Play("sfx_plate_off");
                if (gateOpened) a.Play("sfx_gate_open", 0.9f);
                if (gateClosed) a.Play("sfx_gate_close", 0.8f);
            }
        }

        void RefreshBridges(BoardState s, bool animate)
        {
            foreach (var kv in _bridges)
            {
                bool on = s.Bridged[kv.Key];
                var go = kv.Value.gameObject;
                if (on && !go.activeSelf)
                {
                    go.SetActive(true);
                    if (animate)
                    {
                        go.transform.localScale = Vector3.one * 0.3f;
                        Tw.Scale(go.transform, Vector3.one, 0.35f, Ease.OutBack);
                    }
                    else go.transform.localScale = Vector3.one;
                }
                else if (!on && go.activeSelf) go.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ animation of results

        /// <summary>Animate a successful action. Calls done when visuals have settled.</summary>
        public float PlayResult(ActionResult r, BoardState after)
        {
            float duration = 0.2f;
            var audio = App.I?.Audio;
            foreach (var e in r.Events)
            {
                var sr = _objs[e.Obj];
                var d = Level.Objects[e.Obj];
                switch (e.Kind)
                {
                    case BoardEventKind.Moved:
                        {
                            bool slides = d.Kind == ObjKind.Log || d.Kind == ObjKind.Ice;
                            float dur = slides ? 0.12f + 0.07f * e.Distance : 0.17f;
                            var target = ObjectLocal(e.Obj, e.To);
                            Tw.Kill(sr.transform);
                            sr.transform.localScale = _objScale[e.Obj];
                            Tw.Move(sr.transform, target, dur, slides ? Ease.OutCubic : Ease.OutQuad);
                            sr.sortingOrder = OrderFor(Mathf.Min(e.From.Y, e.To.Y)) + 3;
                            int finalOrder = OrderFor(e.To.Y) + 3;
                            var dirv = new Vector3(e.To.X - e.From.X, e.To.Y - e.From.Y, 0).normalized;
                            Tw.Delay(dur, () =>
                            {
                                if (!sr) return;
                                sr.sortingOrder = finalOrder;
                                Tw.Punch(sr.transform, _objScale[e.Obj], 0.1f, 0.25f);
                                Fx.Dust(transform.TransformPoint(target - dirv * 0.1f) + dirv * (d.Length * 0.5f), 4, 0.4f);
                            });
                            if (audio != null)
                            {
                                if (d.Kind == ObjKind.Log) audio.Play("sfx_slide");
                                else if (d.Kind == ObjKind.Ice) audio.Play("sfx_slide", 0.9f, 0.05f, 1.35f);
                                else if (d.Kind == ObjKind.Rock) audio.Play("sfx_rock");
                                else audio.Play("sfx_push");
                            }
                            duration = Mathf.Max(duration, dur + 0.05f);
                            break;
                        }
                    case BoardEventKind.Sank:
                        {
                            var target = ObjectLocal(e.Obj, e.To);
                            Tw.Move(sr.transform, target, 0.16f, Ease.OutQuad);
                            audio?.Play("sfx_push");
                            Tw.Scale(sr.transform, new Vector3(0.6f, 0.6f, 1), 0.22f, Ease.InBack, 0.16f).Then(() =>
                            {
                                if (!sr) return;
                                sr.gameObject.SetActive(false);
                                sr.transform.localScale = _objScale[e.Obj];
                                Fx.Splash(transform.TransformPoint(target));
                                audio?.Play("sfx_splash");
                                RefreshBridges(after, true);
                            });
                            duration = Mathf.Max(duration, 0.55f);
                            break;
                        }
                    case BoardEventKind.Exploded:
                        {
                            sr.sprite = Res.Board("acorn_lit");
                            audio?.Play("sfx_fuse");
                            var baseS = _objScale[e.Obj];
                            Tw.Value(0, 1, 0.45f, k =>
                            {
                                if (!sr) return;
                                float s = 1 + 0.12f * Mathf.Sin(k * 40f) * k;
                                sr.transform.localScale = baseS * (1 + 0.25f * k) * s;
                            }, Ease.Linear).Then(() =>
                            {
                                if (!sr) return;
                                var wpos = sr.transform.position;
                                sr.gameObject.SetActive(false);
                                sr.sprite = Res.Board("acorn");
                                sr.transform.localScale = baseS;
                                Fx.Boom(wpos);
                                audio?.Play("sfx_explode");
                                Haptics.Medium();
                                CameraRig.Inst?.Shake(0.12f, 0.25f);
                            });
                            duration = Mathf.Max(duration, 0.95f);
                            break;
                        }
                    case BoardEventKind.Destroyed:
                        {
                            var baseS = _objScale[e.Obj];
                            Tw.Delay(0.45f, () =>
                            {
                                if (!sr) return;
                                var wpos = sr.transform.position;
                                if (d.Kind == ObjKind.Thorn) { Fx.Leaves(wpos, 12, Palette.Thorn); audio?.Play("sfx_rustle"); }
                                else { Fx.Chips(wpos, 10); Fx.Dust(wpos, 6); }
                                Tw.Scale(sr.transform, Vector3.zero, 0.25f, Ease.InBack).Then(() =>
                                {
                                    if (!sr) return;
                                    sr.gameObject.SetActive(false);
                                    sr.transform.localScale = baseS;
                                });
                            });
                            break;
                        }
                }
            }
            var snapshot = after.Clone();
            Tw.Delay(Mathf.Min(duration, 0.3f), () => { if (this) RefreshMechanisms(snapshot, true); });
            _shown = after.Clone();
            return duration;
        }

        /// <summary>Jump the view to a state (undo / reset), animating differences.</summary>
        public float SyncTo(BoardState s, bool animate)
        {
            float dur = 0;
            for (int o = 0; o < _objs.Length; o++)
            {
                var sr = _objs[o];
                var target = ObjectLocal(o, s.PosOf(o));
                bool alive = s.Alive[o];
                Tw.Kill(sr.transform);
                sr.transform.localScale = _objScale[o];
                if (Level.Objects[o].Kind == ObjKind.Acorn) sr.sprite = Res.Board("acorn");
                if (!alive)
                {
                    sr.gameObject.SetActive(false);
                    continue;
                }
                if (!sr.gameObject.activeSelf)
                {
                    sr.gameObject.SetActive(true);
                    sr.transform.localPosition = target;
                    if (animate)
                    {
                        sr.transform.localScale = Vector3.zero;
                        Tw.Scale(sr.transform, _objScale[o], 0.3f, Ease.OutBack);
                        dur = Mathf.Max(dur, 0.3f);
                    }
                }
                else if ((sr.transform.localPosition - target).sqrMagnitude > 0.0001f)
                {
                    if (animate) { Tw.Move(sr.transform, target, 0.22f, Ease.OutCubic); dur = Mathf.Max(dur, 0.22f); }
                    else sr.transform.localPosition = target;
                }
                sr.sortingOrder = OrderFor(s.Y[o]) + 3;
            }
            RefreshBridges(s, animate);
            RefreshMechanisms(s, animate);
            _shown = s.Clone();
            return dur;
        }

        public void Bump(int obj, Dir d)
        {
            if (obj < 0 || obj >= _objs.Length) return;
            var sr = _objs[obj];
            var basePos = ObjectLocal(obj, _shown.PosOf(obj));
            var delta = new Vector3(d.Delta().X, d.Delta().Y, 0) * 0.12f;
            Tw.Kill(sr.transform);
            sr.transform.localPosition = basePos;
            sr.transform.localScale = _objScale[obj];
            Tw.Move(sr.transform, basePos + delta, 0.07f, Ease.OutQuad).Then(() =>
            {
                if (sr) Tw.Move(sr.transform, basePos, 0.18f, Ease.OutBack);
            });
            App.I?.Audio.Play("sfx_bump", 0.8f);
        }

        public void Wiggle(int obj)
        {
            if (obj < 0 || obj >= _objs.Length) return;
            var tr = _objs[obj].transform;
            Tw.Kill(tr);
            tr.localRotation = Quaternion.identity;
            Tw.Value(0, 1, 0.35f, k => { if (tr) tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 6) * 7 * (1 - k)); }, Ease.Linear);
        }

        public void ObjectPulse(int obj)
        {
            if (obj < 0 || obj >= _objs.Length) return;
            Tw.Punch(_objs[obj].transform, _objScale[obj], 0.08f, 0.22f);
        }

        // ------------------------------------------------------------------ selection & hints

        public void ShowSelection(int obj, IList<Dir> legal, bool canIgnite)
        {
            ClearSelection();
            _selectedObj = obj;
            var center = ObjectLocal(obj, _shown.PosOf(obj));
            var d = Level.Objects[obj];
            var ring = Res.NewSprite("SelRing", Res.Board("select_ring"), transform, 990, center);
            float rs = d.Kind == ObjKind.Log ? 0.55f + 0.5f * (d.Length - 1) : 0.62f;
            ring.transform.localScale = new Vector3(d.Horizontal || d.Length == 1 ? rs : 0.62f, d.Horizontal || d.Length == 1 ? (d.Length == 1 ? rs : 0.62f) : rs, 1);
            var ringTr = ring.transform;
            Tw.Value(0, 1, 100f, k => { if (ringTr) ringTr.Rotate(0, 0, 20 * Time.unscaledDeltaTime); }, Ease.Linear, 0, ringTr);
            _selection.Add(ring.gameObject);
            ObjectPulse(obj);
            foreach (var dir in legal)
            {
                var dv = new Vector3(dir.Delta().X, dir.Delta().Y, 0);
                float extent = (d.Horizontal == dir.IsHorizontal() ? d.Length : 1) * 0.5f;
                var pos = center + dv * (extent + 0.42f);
                var arrow = Res.NewSprite("Arrow" + dir, Res.Board("arrow_" + dir.ToString().ToLowerInvariant()), transform, 995, pos);
                arrow.transform.localScale = Vector3.one * 0.62f;
                var basePos = pos;
                var tr = arrow.transform;
                Tw.Value(0, 1, 100f, k => { if (tr) tr.localPosition = basePos + dv * (0.07f * Mathf.Sin(Time.unscaledTime * 6f)); }, Ease.Linear, 0, tr);
                _arrows.Add((arrow, dir));
                _selection.Add(arrow.gameObject);
            }
            if (canIgnite)
            {
                _ignite = Res.NewSprite("Ignite", Res.Board("ignite"), transform, 996, center + new Vector3(0.62f, 0.62f, 0));
                _ignite.transform.localScale = Vector3.zero;
                Tw.Scale(_ignite.transform, 0.7f, 0.25f, Ease.OutBack);
                _selection.Add(_ignite.gameObject);
            }
        }

        public void ClearSelection()
        {
            foreach (var g in _selection) if (g) { Tw.Kill(g.transform); Destroy(g); }
            _selection.Clear();
            _arrows.Clear();
            _ignite = null;
            _selectedObj = -1;
        }

        public bool HitArrow(Vector3 world, out Dir dir)
        {
            dir = Dir.Up;
            float best = 0.42f;
            bool found = false;
            foreach (var (sr, d) in _arrows)
            {
                if (!sr) continue;
                float dist = Vector2.Distance(sr.transform.position, world);
                if (dist < best) { best = dist; dir = d; found = true; }
            }
            return found;
        }

        public bool HitIgnite(Vector3 world) => _ignite && Vector2.Distance(_ignite.transform.position, world) < 0.42f;

        public void ShowHint(PuzzleAction a)
        {
            ClearHint();
            var center = ObjectLocal(a.Obj, _shown.PosOf(a.Obj));
            var d = Level.Objects[a.Obj];
            var ring = Res.NewSprite("HintRing", Res.Board("select_ring"), transform, 985, center);
            ring.color = new Color(1f, 0.85f, 0.3f);
            ring.transform.localScale = Vector3.one * (d.Length > 1 ? 0.55f + 0.5f * (d.Length - 1) : 0.62f);
            var rtr = ring.transform;
            var rbase = rtr.localScale;
            Tw.Value(0, 1, 100f, k => { if (rtr) rtr.localScale = rbase * (1 + 0.08f * Mathf.Sin(Time.unscaledTime * 5)); }, Ease.Linear, 0, rtr);
            _hint.Add(ring.gameObject);
            if (a.Kind == ActionKind.Move)
            {
                var dv = new Vector3(a.Dir.Delta().X, a.Dir.Delta().Y, 0);
                float extent = (d.Horizontal == a.Dir.IsHorizontal() ? d.Length : 1) * 0.5f;
                var pos = center + dv * (extent + 0.45f);
                var arrow = Res.NewSprite("HintArrow", Res.Board("arrow_" + a.Dir.ToString().ToLowerInvariant()), transform, 986, pos);
                arrow.transform.localScale = Vector3.one * 0.75f;
                var tr = arrow.transform;
                Tw.Value(0, 1, 100f, k => { if (tr) tr.localPosition = pos + dv * (0.12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f))); }, Ease.Linear, 0, tr);
                _hint.Add(arrow.gameObject);
            }
            else
            {
                var ig = Res.NewSprite("HintIgnite", Res.Board("ignite"), transform, 986, center + new Vector3(0.62f, 0.62f, 0));
                var tr = ig.transform;
                Tw.Value(0, 1, 100f, k => { if (tr) tr.localScale = Vector3.one * (0.7f + 0.08f * Mathf.Sin(Time.unscaledTime * 6)); }, Ease.Linear, 0, tr);
                _hint.Add(ig.gameObject);
            }
            Fx.Sparkles(transform.TransformPoint(center), 10, 0.8f);
        }

        public void ClearHint()
        {
            foreach (var g in _hint) if (g) { Tw.Kill(g.transform); Destroy(g); }
            _hint.Clear();
        }

        public bool HasHint => _hint.Count > 0;

        public Vector3 BoardSize => new Vector3(W + 0.62f, H + 0.62f, 0);

        public void PlayIntro()
        {
            var tr = transform;
            var basePos = tr.localPosition;
            tr.localScale = Vector3.one * 0.9f;
            Tw.Scale(tr, Vector3.one, 0.45f, Ease.OutBack);
            for (int o = 0; o < _objs.Length; o++)
            {
                if (!_objs[o].gameObject.activeSelf) continue;
                var s = _objs[o].transform;
                var target = _objScale[o];
                s.localScale = Vector3.zero;
                Tw.Scale(s, target, 0.35f, Ease.OutBack, 0.15f + o * 0.03f);
            }
            Carrot.transform.localScale = Vector3.zero;
            Tw.Scale(Carrot.transform, Vector3.one * 0.92f, 0.4f, Ease.OutBackStrong, 0.35f);
        }

        public void CarrotBitten()
        {
            Carrot.sprite = Res.Board("carrot_bitten");
            Tw.Punch(Carrot.transform, Carrot.transform.localScale, 0.2f, 0.3f);
        }

        public void HideCarrot()
        {
            Tw.Scale(Carrot.transform, Vector3.zero, 0.3f, Ease.InBack);
        }
    }
}
