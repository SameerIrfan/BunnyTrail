using System.Collections.Generic;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>Lightweight pooled sprite particles (cheaper and simpler than ParticleSystem for our needs).</summary>
    public sealed class Fx : MonoBehaviour
    {
        struct P
        {
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public float Life, Age, Gravity, Spin, Scale0, Scale1, Drag;
            public Color Color;
            public bool FadeOut;
        }

        static Fx _inst;
        readonly List<P> _live = new List<P>(128);
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();

        public static Fx Inst
        {
            get
            {
                if (_inst == null)
                {
                    var go = new GameObject("Fx");
                    _inst = go.AddComponent<Fx>();
                }
                return _inst;
            }
        }

        SpriteRenderer Get(Sprite s, int order)
        {
            SpriteRenderer sr;
            if (_pool.Count > 0) { sr = _pool.Pop(); sr.gameObject.SetActive(true); }
            else sr = Res.NewSprite("p", s, transform, order);
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        public void Emit(Sprite sprite, Vector3 pos, Vector2 vel, float life, Color color, float scale0, float scale1,
            float gravity = 0, float spin = 0, int order = 900, float drag = 0, bool fadeOut = true)
        {
            var sr = Get(sprite, order);
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * scale0;
            sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            sr.color = color;
            _live.Add(new P { Sr = sr, Vel = vel, Life = life, Gravity = gravity, Spin = spin, Scale0 = scale0, Scale1 = scale1, Color = color, Drag = drag, FadeOut = fadeOut });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += dt;
                if (p.Age >= p.Life || p.Sr == null)
                {
                    if (p.Sr) { p.Sr.gameObject.SetActive(false); _pool.Push(p.Sr); }
                    _live.RemoveAt(i);
                    continue;
                }
                float k = p.Age / p.Life;
                p.Vel.y -= p.Gravity * dt;
                p.Vel *= 1 - p.Drag * dt;
                var tr = p.Sr.transform;
                tr.position += (Vector3)(p.Vel * dt);
                tr.Rotate(0, 0, p.Spin * dt);
                float s = Mathf.Lerp(p.Scale0, p.Scale1, k);
                tr.localScale = new Vector3(s, s, 1);
                var c = p.Color;
                if (p.FadeOut) c.a *= 1 - Mathf.Pow(k, 2.2f);
                p.Sr.color = c;
                _live[i] = p;
            }
        }

        public void Clear()
        {
            foreach (var p in _live) if (p.Sr) { p.Sr.gameObject.SetActive(false); _pool.Push(p.Sr); }
            _live.Clear();
        }

        // ------------------------------------------------ presets

        public static void Dust(Vector3 pos, int n = 6, float spread = 0.5f)
        {
            var s = Res.Board("fx_puff");
            for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1.1f) * spread;
                Inst.Emit(s, pos + (Vector3)(Random.insideUnitCircle * 0.15f), v, Random.Range(0.35f, 0.55f),
                    new Color(1, 0.97f, 0.9f, 0.85f), 0.25f, 0.55f, 0, Random.Range(-60f, 60f), 850, 2.5f);
            }
        }

        public static void Leaves(Vector3 pos, int n, Color tint)
        {
            var s = Res.Board("fx_leaf");
            for (int i = 0; i < n; i++)
            {
                var v = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.0f, 2.8f));
                Inst.Emit(s, pos, v, Random.Range(0.7f, 1.1f), tint, 0.9f, 0.6f, 5.5f, Random.Range(-360f, 360f), 860, 0.8f);
            }
        }

        public static void Chips(Vector3 pos, int n)
        {
            var s = Res.Board("fx_chip");
            for (int i = 0; i < n; i++)
            {
                var v = new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(1.2f, 3f));
                Inst.Emit(s, pos, v, Random.Range(0.5f, 0.8f), Color.white, 1f, 0.7f, 7f, Random.Range(-500f, 500f), 860);
            }
        }

        public static void Sparkles(Vector3 pos, int n, float radius = 0.6f, Color? tint = null)
        {
            var s = Res.Board("fx_spark");
            var c = tint ?? new Color(1f, 0.95f, 0.6f);
            for (int i = 0; i < n; i++)
            {
                var dir = Random.insideUnitCircle.normalized;
                Inst.Emit(s, pos + (Vector3)(dir * Random.Range(0, radius * 0.4f)), dir * Random.Range(0.6f, 1.8f) * radius,
                    Random.Range(0.4f, 0.8f), c, Random.Range(0.25f, 0.45f), 0.05f, 0, Random.Range(-200f, 200f), 880, 2f);
            }
        }

        public static void Splash(Vector3 pos)
        {
            var s = Res.Board("fx_soft");
            for (int i = 0; i < 14; i++)
            {
                var v = new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(1.5f, 3.4f));
                Inst.Emit(s, pos, v, Random.Range(0.45f, 0.7f), new Color(0.75f, 0.9f, 1f, 0.95f), 0.35f, 0.15f, 8f, 0, 870);
            }
            Ring(pos, new Color(0.85f, 0.95f, 1f, 0.9f), 1.2f);
        }

        public static void Ring(Vector3 pos, Color c, float size)
        {
            var s = Res.Board("select_ring");
            Inst.Emit(s, pos, Vector2.zero, 0.45f, c, size * 0.3f, size, 0, 40, 845, 0);
        }

        public static void Hearts(Vector3 pos, int n)
        {
            var s = Res.Board("fx_heart");
            for (int i = 0; i < n; i++)
            {
                var v = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.9f, 1.6f));
                Inst.Emit(s, pos + new Vector3(Random.Range(-0.2f, 0.2f), 0), v, Random.Range(0.9f, 1.3f), Color.white, 0.35f, 0.55f, -0.3f, Random.Range(-40f, 40f), 950, 0.5f);
            }
        }

        public static void Confetti(Vector3 pos, int n, float width = 4f)
        {
            var s = Res.Board("fx_confetti");
            Color[] cols = { Palette.Pink, Palette.Yellow, Palette.Blue, Palette.Green, Palette.Purple, Palette.Orange };
            for (int i = 0; i < n; i++)
            {
                var p = pos + new Vector3(Random.Range(-width / 2, width / 2), Random.Range(0, 1f));
                var v = new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 1.5f));
                Inst.Emit(s, p, v, Random.Range(1.6f, 2.6f), cols[Random.Range(0, cols.Length)], 0.7f, 0.6f, 1.6f, Random.Range(-400f, 400f), 960, 0.3f);
            }
        }

        public static void Boom(Vector3 pos)
        {
            var puff = Res.Board("fx_puff");
            for (int i = 0; i < 12; i++)
            {
                var dir = Quaternion.Euler(0, 0, i * 30) * Vector3.right;
                Inst.Emit(puff, pos, (Vector2)dir * Random.Range(1.8f, 2.6f), Random.Range(0.4f, 0.6f), new Color(1f, 0.93f, 0.8f, 0.95f), 0.4f, 0.9f, 0, 120, 880, 4f);
            }
            Sparkles(pos, 14, 1.2f, new Color(1f, 0.82f, 0.35f));
            Ring(pos, new Color(1f, 0.85f, 0.45f, 1f), 2.6f);
        }
    }
}
