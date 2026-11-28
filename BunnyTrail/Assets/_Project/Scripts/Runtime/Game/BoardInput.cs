using System;
using System.Collections.Generic;
using BunnyTrail.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BunnyTrail
{
    /// <summary>Tap-to-select and swipe-to-move input for the board (touch or mouse).</summary>
    public sealed class BoardInput : MonoBehaviour
    {
        public BoardView Board;
        public Func<bool> CanInteract = () => true;
        public Action<PuzzleAction> OnAction;
        public Action<int> OnSelect;          // object index or -1
        public Action<int> OnTapStatic;       // tapped a non-movable object
        public Func<int, Dir, bool> IsLegal;

        bool _down;
        Vector2 _downScreen;
        Vector3 _downWorld;
        int _downObj = -1;
        bool _consumed;
        readonly List<RaycastResult> _hits = new List<RaycastResult>();

        float SwipeThresholdPx => Mathf.Max(28f, (Screen.dpi > 0 ? Screen.dpi : 320f) * 0.12f);

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || Board == null || CameraRig.Inst == null) return;
            var pos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                if (!CanInteract() || OverUI(pos)) { _down = false; return; }
                _down = true;
                _consumed = false;
                _downScreen = pos;
                _downWorld = CameraRig.Inst.ScreenToWorld(pos);
                _downObj = ObjectAt(_downWorld);
            }
            else if (_down && pointer.press.isPressed && !_consumed)
            {
                var delta = pos - _downScreen;
                if (delta.magnitude > SwipeThresholdPx)
                {
                    int obj = _downObj >= 0 ? _downObj : Board.SelectedObject;
                    // Only allow swipes that start on an object, or anywhere when something is selected.
                    if (obj >= 0 && (_downObj >= 0 || NearSelected(_downWorld)))
                    {
                        var dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? Dir.Right : Dir.Left) : (delta.y > 0 ? Dir.Up : Dir.Down);
                        _consumed = true;
                        OnAction?.Invoke(PuzzleAction.Move(obj, dir));
                    }
                    else _consumed = true;
                }
            }
            else if (_down && pointer.press.wasReleasedThisFrame)
            {
                _down = false;
                if (_consumed || !CanInteract()) return;
                HandleTap(CameraRig.Inst.ScreenToWorld(pos));
            }
        }

        bool NearSelected(Vector3 world)
        {
            int s = Board.SelectedObject;
            if (s < 0) return false;
            return Vector2.Distance(Board.ObjectWorld(s), world) < 1.2f;
        }

        void HandleTap(Vector3 world)
        {
            int sel = Board.SelectedObject;
            if (sel >= 0)
            {
                if (Board.HitIgnite(world)) { OnAction?.Invoke(PuzzleAction.Ignite(sel)); return; }
                if (Board.HitArrow(world, out var dir)) { OnAction?.Invoke(PuzzleAction.Move(sel, dir)); return; }
            }
            int obj = ObjectAt(world);
            if (obj >= 0)
            {
                var def = Board.Level.Objects[obj];
                if (!def.IsMovable && def.Kind != ObjKind.Acorn)
                {
                    OnTapStatic?.Invoke(obj);
                    return;
                }
                if (obj == sel && def.Kind != ObjKind.Acorn) { OnSelect?.Invoke(-1); return; }
                OnSelect?.Invoke(obj);
                return;
            }
            OnSelect?.Invoke(-1);
        }

        int ObjectAt(Vector3 world)
        {
            if (!Board.TryCell(world, out var cell)) return -1;
            var s = App.I?.Game?.Session?.State;
            if (s == null) return -1;
            return s.ObjectAt(cell);
        }

        bool OverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            _hits.Clear();
            es.RaycastAll(data, _hits);
            return _hits.Count > 0;
        }
    }
}
