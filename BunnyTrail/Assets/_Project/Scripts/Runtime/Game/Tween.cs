using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BunnyTrail
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, InCubic, OutCubic, OutBack, OutBackStrong, InBack, OutElastic, InOutSine, OutBounce }

    public sealed class Tween
    {
        internal float Time, Duration, Delay;
        internal Action<float> Setter;
        internal Ease Ease;
        internal Action Done;
        internal object Owner;
        internal bool Dead;
        internal bool Started;
        internal Action OnStart;

        public Tween Then(Action a) { Done += a; return this; }
        public void Kill() => Dead = true;
        public bool IsAlive => !Dead;
    }

    /// <summary>Tiny, allocation-light tween engine (no third-party dependency).</summary>
    public sealed class TweenRunner : MonoBehaviour
    {
        static TweenRunner _inst;
        readonly List<Tween> _list = new List<Tween>(64);
        readonly List<Tween> _add = new List<Tween>(16);

        internal static TweenRunner Inst
        {
            get
            {
                if (_inst == null)
                {
                    var go = new GameObject("TweenRunner");
                    DontDestroyOnLoad(go);
                    _inst = go.AddComponent<TweenRunner>();
                }
                return _inst;
            }
        }

        internal void Add(Tween t) => _add.Add(t);

        internal void KillOwner(object owner)
        {
            foreach (var t in _list) if (ReferenceEquals(t.Owner, owner)) t.Dead = true;
            foreach (var t in _add) if (ReferenceEquals(t.Owner, owner)) t.Dead = true;
        }

        void Update()
        {
            if (_add.Count > 0) { _list.AddRange(_add); _add.Clear(); }
            float dt = UnityEngine.Time.unscaledDeltaTime;
            if (dt > 0.1f) dt = 0.1f;
            for (int i = 0; i < _list.Count; i++)
            {
                var t = _list[i];
                if (t.Dead) continue;
                if (t.Delay > 0) { t.Delay -= dt; if (t.Delay > 0) continue; }
                if (!t.Started) { t.Started = true; t.OnStart?.Invoke(); }
                t.Time += dt;
                float k = t.Duration <= 0 ? 1 : Mathf.Clamp01(t.Time / t.Duration);
                try { t.Setter?.Invoke(Tw.Evaluate(t.Ease, k)); }
                catch (MissingReferenceException) { t.Dead = true; continue; }
                catch (NullReferenceException) { t.Dead = true; continue; }
                if (k >= 1)
                {
                    t.Dead = true;
                    try { t.Done?.Invoke(); }
                    catch (Exception e) { Debug.LogException(e); }
                }
            }
            _list.RemoveAll(x => x.Dead);
        }
    }

    public static class Tw
    {
        public static Tween Value(float from, float to, float dur, Action<float> set, Ease ease = Ease.OutQuad, float delay = 0, object owner = null)
        {
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = owner };
            t.Setter = k => set(Mathf.LerpUnclamped(from, to, k));
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Delay(float seconds, Action a, object owner = null)
        {
            var t = new Tween { Duration = 0, Delay = seconds, Owner = owner, Ease = Ease.Linear };
            t.Done = a;
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Move(Transform tr, Vector3 to, float dur, Ease ease = Ease.OutQuad, float delay = 0)
        {
            Vector3 from = Vector3.zero;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = tr };
            t.OnStart = () => { if (tr) from = tr.localPosition; };
            t.Setter = k => { if (tr) tr.localPosition = Vector3.LerpUnclamped(from, to, k); };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Scale(Transform tr, Vector3 to, float dur, Ease ease = Ease.OutQuad, float delay = 0)
        {
            Vector3 from = Vector3.one;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = tr };
            t.OnStart = () => { if (tr) from = tr.localScale; };
            t.Setter = k => { if (tr) tr.localScale = Vector3.LerpUnclamped(from, to, k); };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Scale(Transform tr, float to, float dur, Ease ease = Ease.OutQuad, float delay = 0) =>
            Scale(tr, new Vector3(to, to, 1), dur, ease, delay);

        public static Tween Rotate(Transform tr, float toZ, float dur, Ease ease = Ease.OutQuad, float delay = 0)
        {
            float from = 0;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = tr };
            t.OnStart = () => { if (tr) from = NormalizeAngle(tr.localEulerAngles.z); };
            t.Setter = k => { if (tr) tr.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(from, toZ, k)); };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Fade(SpriteRenderer sr, float to, float dur, Ease ease = Ease.Linear, float delay = 0)
        {
            float from = 1;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = sr };
            t.OnStart = () => { if (sr) from = sr.color.a; };
            t.Setter = k => { if (sr) { var c = sr.color; c.a = Mathf.LerpUnclamped(from, to, k); sr.color = c; } };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Fade(CanvasGroup g, float to, float dur, Ease ease = Ease.Linear, float delay = 0)
        {
            float from = 1;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = g };
            t.OnStart = () => { if (g) from = g.alpha; };
            t.Setter = k => { if (g) g.alpha = Mathf.LerpUnclamped(from, to, k); };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Fade(Graphic gr, float to, float dur, Ease ease = Ease.Linear, float delay = 0)
        {
            float from = 1;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = gr };
            t.OnStart = () => { if (gr) from = gr.color.a; };
            t.Setter = k => { if (gr) { var c = gr.color; c.a = Mathf.LerpUnclamped(from, to, k); gr.color = c; } };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static Tween Anchored(RectTransform rt, Vector2 to, float dur, Ease ease = Ease.OutQuad, float delay = 0)
        {
            Vector2 from = Vector2.zero;
            var t = new Tween { Duration = dur, Delay = delay, Ease = ease, Owner = rt };
            t.OnStart = () => { if (rt) from = rt.anchoredPosition; };
            t.Setter = k => { if (rt) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k); };
            TweenRunner.Inst.Add(t);
            return t;
        }

        /// <summary>Squash & stretch punch on scale (returns to base).</summary>
        public static Tween Punch(Transform tr, Vector3 baseScale, float amount = 0.15f, float dur = 0.3f, float delay = 0)
        {
            var t = new Tween { Duration = dur, Delay = delay, Ease = Ease.Linear, Owner = tr };
            t.Setter = k =>
            {
                if (!tr) return;
                float s = Mathf.Sin(k * Mathf.PI * 2.5f) * (1 - k) * amount;
                tr.localScale = new Vector3(baseScale.x * (1 + s), baseScale.y * (1 - s), baseScale.z);
            };
            t.Done = () => { if (tr) tr.localScale = baseScale; };
            TweenRunner.Inst.Add(t);
            return t;
        }

        public static void Kill(object owner) { if (owner != null) TweenRunner.Inst.KillOwner(owner); }

        static float NormalizeAngle(float a) { a %= 360f; if (a > 180f) a -= 360f; return a; }

        public static float Evaluate(Ease e, float k)
        {
            switch (e)
            {
                case Ease.InQuad: return k * k;
                case Ease.OutQuad: return 1 - (1 - k) * (1 - k);
                case Ease.InOutQuad: return k < 0.5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;
                case Ease.InCubic: return k * k * k;
                case Ease.OutCubic: return 1 - Mathf.Pow(1 - k, 3);
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(k - 1, 3) + c1 * Mathf.Pow(k - 1, 2); }
                case Ease.OutBackStrong: { const float c1 = 2.6f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(k - 1, 3) + c1 * Mathf.Pow(k - 1, 2); }
                case Ease.InBack: { const float c1 = 1.70158f, c3 = c1 + 1; return c3 * k * k * k - c1 * k * k; }
                case Ease.OutElastic:
                    if (k <= 0 || k >= 1) return k;
                    return Mathf.Pow(2, -10 * k) * Mathf.Sin((k * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * k) - 1) / 2;
                case Ease.OutBounce:
                    {
                        const float n1 = 7.5625f, d1 = 2.75f;
                        if (k < 1 / d1) return n1 * k * k;
                        if (k < 2 / d1) { k -= 1.5f / d1; return n1 * k * k + 0.75f; }
                        if (k < 2.5f / d1) { k -= 2.25f / d1; return n1 * k * k + 0.9375f; }
                        k -= 2.625f / d1; return n1 * k * k + 0.984375f;
                    }
                default: return k;
            }
        }
    }
}
