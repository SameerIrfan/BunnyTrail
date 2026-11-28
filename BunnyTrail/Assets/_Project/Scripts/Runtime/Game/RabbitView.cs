using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>
    /// The rabbit, assembled from paper cut-out parts and animated procedurally
    /// (breathing, blinking, ear twitches, hops with squash & stretch, eating, celebrating).
    /// </summary>
    public sealed class RabbitView : MonoBehaviour
    {
        Transform _rig;      // flips for facing; carries squash
        Transform _body, _head, _earF, _earB, _tail, _foot, _paw;
        SpriteRenderer _eye, _bubble;
        readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
        readonly Dictionary<SpriteRenderer, int> _orderOffset = new Dictionary<SpriteRenderer, int>();
        SpriteRenderer _shadow;
        int _baseOrder;
        int _facing = 1;
        float _nextBlink, _nextTwitch, _nextIdleAct;
        bool _busy;
        bool _happyEyes;
        public float Scale = 0.92f;
        public bool IdleSounds;

        public bool Busy => _busy;
        public int Facing => _facing;

        public void Build(List<string> cosmetics)
        {
            _rig = new GameObject("Rig").transform;
            _rig.SetParent(transform, false);
            _rig.localScale = new Vector3(Scale, Scale, 1);

            _shadow = Res.NewSprite("Shadow", Res.Board("shadow"), transform, 0, new Vector3(0.02f, 0.02f, 0));
            _shadow.transform.localScale = new Vector3(0.55f, 0.5f, 1);

            _earB = Part("rb_ear_back", RabbitLayout.RbEarBack, 0);
            _foot = Part("rb_foot", RabbitLayout.RbFoot, 1);
            _tail = Part("rb_tail", RabbitLayout.RbTail, 2);
            _body = Part("rb_body", RabbitLayout.RbBody, 3);
            _paw = Part("rb_paw", RabbitLayout.RbPaw, 5);
            _head = Part("rb_head", RabbitLayout.RbHead, 7);
            _eye = Part("rb_eye", RabbitLayout.RbEye, 8, _head).GetComponent<SpriteRenderer>();
            _earF = Part("rb_ear_front", RabbitLayout.RbEarFront, 9, _head);
            // ear back belongs to head too so it moves with it
            _earB.SetParent(_head, true);
            SetCosmetics(cosmetics);
            _nextBlink = Time.time + UnityEngine.Random.Range(1.5f, 3.5f);
            _nextTwitch = Time.time + UnityEngine.Random.Range(2f, 5f);
            _nextIdleAct = Time.time + UnityEngine.Random.Range(4f, 7f);
        }

        Transform Part(string sprite, Vector2 offset, int order, Transform parent = null)
        {
            parent = parent ?? _rig;
            var sr = Res.NewSprite(sprite, Res.Rabbit(sprite), _rig, order);
            sr.transform.localPosition = offset;
            if (parent != _rig) sr.transform.SetParent(parent, true);
            _parts.Add(sr);
            _orderOffset[sr] = order;
            return sr.transform;
        }

        readonly List<GameObject> _cos = new List<GameObject>();

        public void SetCosmetics(List<string> sprites)
        {
            foreach (var g in _cos) if (g) Destroy(g);
            _cos.Clear();
            foreach (var s in sprites)
            {
                Vector2 off; int order; Transform parent;
                switch (s)
                {
                    case "cos_flower_crown": off = RabbitLayout.CosFlowerCrown; order = 10; parent = _head; break;
                    case "cos_straw_hat": off = RabbitLayout.CosStrawHat; order = 10; parent = _head; break;
                    case "cos_acorn_cap": off = RabbitLayout.CosAcornCap; order = 10; parent = _head; break;
                    case "cos_gold_crown": off = RabbitLayout.CosFlowerCrown + new Vector2(0, 14f) / RabbitLayout.PPU; order = 10; parent = _head; break;
                    case "cos_bow_tie": off = RabbitLayout.CosBowTie; order = 6; parent = _body; break;
                    case "cos_scarf": off = RabbitLayout.CosScarf; order = 6; parent = _body; break;
                    case "cos_carrot_pack": off = RabbitLayout.CosCarrotPack; order = 4; parent = _body; break;
                    default: continue;
                }
                var t = Part(s, off, order, parent);
                _cos.Add(t.gameObject);
            }
            SetOrder(_baseOrder);
        }

        public void SetOrder(int baseOrder)
        {
            _baseOrder = baseOrder;
            foreach (var p in _parts) if (p) p.sortingOrder = baseOrder + _orderOffset[p];
            if (_shadow) _shadow.sortingOrder = baseOrder - 4;
            if (_bubble) _bubble.sortingOrder = baseOrder + 40;
        }

        public void Face(int dir)
        {
            if (dir == 0) return;
            _facing = dir > 0 ? 1 : -1;
            var s = _rig.localScale;
            _rig.localScale = new Vector3(Mathf.Abs(s.x) * _facing, s.y, 1);
        }

        void SetEye(string sprite) { if (_eye) _eye.sprite = Res.Rabbit(sprite); }

        // ------------------------------------------------------------------ idle

        void Update()
        {
            if (_rig == null) return;
            float t = Time.time;
            if (!_busy)
            {
                float breathe = Mathf.Sin(t * 2.4f) * 0.022f;
                _body.localScale = new Vector3(1 - breathe * 0.4f, 1 + breathe, 1);
                _head.localPosition = (Vector3)RabbitLayout.RbHead + new Vector3(0, breathe * 0.25f, 0);
                if (t > _nextTwitch)
                {
                    _nextTwitch = t + UnityEngine.Random.Range(2.5f, 6f);
                    var ear = UnityEngine.Random.value < 0.6f ? _earF : _earB;
                    Tw.Kill(ear);
                    Tw.Value(0, 1, 0.45f, k => { if (ear) ear.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 3) * 14 * (1 - k)); }, Ease.Linear, 0, ear);
                }
                if (t > _nextIdleAct)
                {
                    _nextIdleAct = t + UnityEngine.Random.Range(5f, 9f);
                    if (UnityEngine.Random.value < 0.5f) StartCoroutine(Sniff());
                    else StartCoroutine(LookAround());
                }
            }
            if (t > _nextBlink && !_happyEyes)
            {
                _nextBlink = t + UnityEngine.Random.Range(2f, 5f);
                SetEye("rb_eye_blink");
                Tw.Delay(0.12f, () => { if (!_happyEyes) SetEye("rb_eye"); }, this);
            }
        }

        IEnumerator Sniff()
        {
            if (IdleSounds) App.I?.Audio.Play("sfx_sniff", 0.35f);
            for (int i = 0; i < 3 && !_busy; i++)
            {
                Tw.Rotate(_head, -5f, 0.08f, Ease.OutQuad);
                yield return new WaitForSeconds(0.09f);
                Tw.Rotate(_head, 0f, 0.08f, Ease.OutQuad);
                yield return new WaitForSeconds(0.1f);
            }
        }

        IEnumerator LookAround()
        {
            int f = _facing;
            Face(-f);
            yield return new WaitForSeconds(0.7f);
            if (!_busy) Face(f);
        }

        // ------------------------------------------------------------------ actions

        /// <summary>Hop along world-local points (each point = one hop).</summary>
        public IEnumerator HopPath(IList<Vector3> localPoints, IList<int> orders, Action<int> onHop = null, float hopTime = 0.24f)
        {
            _busy = true;
            for (int i = 0; i < localPoints.Count; i++)
            {
                var from = transform.localPosition;
                var to = localPoints[i];
                if (Mathf.Abs(to.x - from.x) > 0.01f) Face(to.x > from.x ? 1 : -1);
                if (orders != null) SetOrder(Mathf.Max(orders[i], _baseOrder));
                yield return Hop(from, to, hopTime);
                if (orders != null) SetOrder(orders[i]);
                onHop?.Invoke(i);
            }
            _busy = false;
        }

        IEnumerator Hop(Vector3 from, Vector3 to, float dur)
        {
            App.I?.Audio.Play("sfx_hop", 0.55f, 0.12f);
            // anticipation squash
            yield return Squash(0.06f, 0.86f);
            float t = 0;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float h = Mathf.Sin(k * Mathf.PI) * 0.3f;
                transform.localPosition = Vector3.Lerp(from, to, k) + new Vector3(0, 0, 0);
                _rig.localPosition = new Vector3(0, h, 0);
                float stretch = 1 + 0.12f * Mathf.Sin(k * Mathf.PI);
                _body.localScale = new Vector3(1 / stretch, stretch, 1);
                float earRot = Mathf.Sin(k * Mathf.PI) * 22f;
                _earF.localRotation = Quaternion.Euler(0, 0, earRot);
                _earB.localRotation = Quaternion.Euler(0, 0, earRot * 0.8f);
                if (_shadow) _shadow.transform.localScale = new Vector3(0.55f, 0.5f, 1) * (1 - h * 0.8f);
                yield return null;
            }
            _rig.localPosition = Vector3.zero;
            _earF.localRotation = Quaternion.identity;
            _earB.localRotation = Quaternion.identity;
            yield return Squash(0.07f, 0.88f);
            _body.localScale = Vector3.one;
        }

        IEnumerator Squash(float dur, float amount)
        {
            float t = 0;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float sy = 1 - (1 - amount) * k;
                var s = _rig.localScale;
                _rig.localScale = new Vector3(Mathf.Sign(s.x) * Scale * (1 + (1 - sy) * 0.6f), Scale * sy, 1);
                yield return null;
            }
            _rig.localScale = new Vector3(_facing * Scale, Scale, 1);
        }

        public void ShowBubble(string sprite, float seconds)
        {
            if (_bubble) Destroy(_bubble.gameObject);
            _bubble = Res.NewSprite("Bubble", Res.Board(sprite), transform, _baseOrder + 40, new Vector3(0.42f, 1.32f, 0));
            var tr = _bubble.transform;
            tr.localScale = Vector3.zero;
            Tw.Scale(tr, 0.55f, 0.3f, Ease.OutBackStrong);
            var b = _bubble;
            Tw.Delay(seconds, () => { if (b) Tw.Scale(b.transform, 0f, 0.2f, Ease.InBack).Then(() => { if (b) Destroy(b.gameObject); }); }, this);
        }

        public IEnumerator Confused()
        {
            _busy = true;
            App.I?.Audio.Play("sfx_confused", 0.8f);
            ShowBubble("bubble_q", 1.4f);
            for (int i = 0; i < 2; i++)
            {
                Tw.Rotate(_head, 12f, 0.18f, Ease.OutQuad);
                yield return new WaitForSeconds(0.3f);
                Tw.Rotate(_head, -6f, 0.18f, Ease.OutQuad);
                yield return new WaitForSeconds(0.3f);
            }
            Tw.Rotate(_head, 0f, 0.15f);
            // droopy ears
            Tw.Rotate(_earF, -25f, 0.2f);
            Tw.Rotate(_earB, -20f, 0.2f);
            yield return new WaitForSeconds(0.5f);
            Tw.Rotate(_earF, 0f, 0.3f, Ease.OutBack);
            Tw.Rotate(_earB, 0f, 0.3f, Ease.OutBack);
            yield return new WaitForSeconds(0.2f);
            _busy = false;
        }

        public IEnumerator Excited()
        {
            _busy = true;
            ShowBubble("bubble_x", 0.9f);
            yield return Squash(0.1f, 0.8f);
            yield return Hop(transform.localPosition, transform.localPosition, 0.22f);
            _busy = false;
        }

        public IEnumerator Eat(BoardView board)
        {
            _busy = true;
            var audio = App.I?.Audio;
            audio?.Play("sfx_sniff", 0.6f);
            for (int i = 0; i < 2; i++)
            {
                Tw.Rotate(_head, -6f, 0.08f);
                yield return new WaitForSeconds(0.1f);
                Tw.Rotate(_head, 0f, 0.08f);
                yield return new WaitForSeconds(0.1f);
            }
            for (int bite = 0; bite < 3; bite++)
            {
                Tw.Rotate(_head, -14f, 0.09f, Ease.OutQuad);
                yield return new WaitForSeconds(0.1f);
                audio?.Play("sfx_eat", 0.9f, 0.1f);
                if (bite == 0) board.CarrotBitten();
                Haptics.Light();
                Tw.Rotate(_head, 2f, 0.12f, Ease.OutBack);
                Tw.Punch(_head, Vector3.one, 0.08f, 0.2f);
                yield return new WaitForSeconds(0.2f);
            }
            board.HideCarrot();
            _happyEyes = true;
            SetEye("rb_eye_happy");
            Fx.Hearts(transform.position + new Vector3(0.2f, 1.0f, 0), 4);
            // ear wiggle
            Tw.Value(0, 1, 0.8f, k =>
            {
                if (!_earF) return;
                _earF.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 6) * 16 * (1 - k * 0.5f));
                _earB.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(k * Mathf.PI * 6) * 12 * (1 - k * 0.5f));
            }, Ease.Linear, 0, _earF);
            yield return new WaitForSeconds(0.8f);
            _busy = false;
        }

        public IEnumerator Celebrate(int jumps = 2)
        {
            _busy = true;
            _happyEyes = true;
            SetEye("rb_eye_happy");
            for (int i = 0; i < jumps; i++)
            {
                yield return Squash(0.08f, 0.8f);
                float t = 0, dur = 0.34f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / dur);
                    _rig.localPosition = new Vector3(0, Mathf.Sin(k * Mathf.PI) * 0.5f, 0);
                    _rig.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 2) * 8 * _facing);
                    _earF.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * 30);
                    _earB.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * 24);
                    yield return null;
                }
                _rig.localPosition = Vector3.zero;
                _rig.localRotation = Quaternion.identity;
                Fx.Sparkles(transform.position + new Vector3(0, 0.5f, 0), 6, 0.8f);
            }
            yield return Squash(0.08f, 0.85f);
            _busy = false;
        }

        public void ResetPose()
        {
            _happyEyes = false;
            SetEye("rb_eye");
            if (_rig) { _rig.localPosition = Vector3.zero; _rig.localRotation = Quaternion.identity; }
            if (_head) _head.localRotation = Quaternion.identity;
            if (_earF) _earF.localRotation = Quaternion.identity;
            if (_earB) _earB.localRotation = Quaternion.identity;
            _busy = false;
        }
    }
}
