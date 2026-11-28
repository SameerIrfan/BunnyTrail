using UnityEngine;

namespace BunnyTrail
{
    /// <summary>Orthographic camera that fits the board between the HUD bars (honouring the safe area)
    /// and a full-screen paper background with drifting clouds.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public static CameraRig Inst { get; private set; }
        public Camera Cam { get; private set; }

        SpriteRenderer _bg;
        readonly SpriteRenderer[] _clouds = new SpriteRenderer[3];
        Vector3 _basePos;
        float _shake, _shakeTime;

        // Fractions of screen height reserved for HUD (top) and controls (bottom).
        public float TopReserve = 0.15f;
        public float BottomReserve = 0.21f;

        public void Init()
        {
            Inst = this;
            Cam = gameObject.AddComponent<Camera>();
            Cam.orthographic = true;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Palette.C(190, 226, 236);
            Cam.nearClipPlane = -50;
            Cam.farClipPlane = 50;
            Cam.orthographicSize = 6;
            tag = "MainCamera";
            transform.position = new Vector3(0, 0, -10);
            _basePos = transform.position;
            gameObject.AddComponent<AudioListener>();

            _bg = Res.NewSprite("Background", null, transform, -1000, new Vector3(0, 0, 20));
            for (int i = 0; i < _clouds.Length; i++)
            {
                _clouds[i] = Res.NewSprite("Cloud" + i, Res.Bg("cloud_" + (i % 2)), transform, -990, new Vector3(0, 0, 19));
                _clouds[i].color = new Color(1, 1, 1, 0.9f);
            }
        }

        public void SetTheme(string theme)
        {
            _bg.sprite = Res.Bg("bg_" + theme);
            bool illustratedMenu = theme == "menu" && _bg.sprite != null;
            if (theme == "menu" && !illustratedMenu) _bg.sprite = Res.Bg("bg_meadow");
            bool clouds = !illustratedMenu && theme != "forest" && theme != "night";
            foreach (var c in _clouds) c.gameObject.SetActive(clouds);
            Cam.backgroundColor = theme == "forest" ? Palette.C(160, 200, 196) : theme == "night" ? Palette.C(40, 48, 90) : Palette.C(242, 233, 197);
            FitBackground();
        }

        void FitBackground()
        {
            if (_bg == null || _bg.sprite == null) return;
            float h = Cam.orthographicSize * 2;
            float w = h * Cam.aspect;
            var size = _bg.sprite.bounds.size;
            float s = Mathf.Max(w / size.x, h / size.y);
            _bg.transform.localScale = new Vector3(s, s, 1);
            _bg.transform.localPosition = new Vector3(0, 0, 20);
            for (int i = 0; i < _clouds.Length; i++)
            {
                var c = _clouds[i];
                c.transform.localScale = Vector3.one * (h / 12f) * (i == 0 ? 1f : 0.8f);
                c.transform.localPosition = new Vector3((i - 1) * w * 0.35f, h * (0.36f - i * 0.08f), 19);
            }
        }

        /// <summary>Fit the camera so a board of the given world size sits in the playable area.</summary>
        public void FitBoard(Vector2 boardSize, Vector3 boardCenter)
        {
            var safe = Screen.safeArea;
            float sh = Mathf.Max(1, Screen.height), sw = Mathf.Max(1, Screen.width);
            float topInset = (sh - safe.yMax) / sh;
            float bottomInset = safe.yMin / sh;
            float top = TopReserve + topInset;
            float bottom = BottomReserve + bottomInset;
            float usable = 1 - top - bottom;
            float aspect = sw / sh;
            float sizeForWidth = (boardSize.x + 0.5f) / (2f * aspect);
            float sizeForHeight = (boardSize.y + 0.4f) / (2f * usable);
            float size = Mathf.Max(sizeForWidth, sizeForHeight, 3.5f);
            Cam.orthographicSize = size;
            // Center of usable band in viewport y
            float bandCenter = bottom + usable / 2f;
            float offset = (bandCenter - 0.5f) * 2f * size;
            _basePos = new Vector3(boardCenter.x, boardCenter.y - offset, -10);
            transform.position = _basePos;
            FitBackground();
        }

        public void FitMenu()
        {
            Cam.orthographicSize = 8f;
            _basePos = new Vector3(0, 0, -10);
            transform.position = _basePos;
            FitBackground();
        }

        public void Shake(float amount, float time)
        {
            _shake = amount;
            _shakeTime = time;
        }

        float _lastAspect;

        void LateUpdate()
        {
            if (Cam != null && Mathf.Abs(Cam.aspect - _lastAspect) > 0.001f) { _lastAspect = Cam.aspect; FitBackground(); }
            if (_shakeTime > 0)
            {
                _shakeTime -= Time.deltaTime;
                float k = Mathf.Clamp01(_shakeTime / 0.25f);
                transform.position = _basePos + (Vector3)(Random.insideUnitCircle * _shake * k);
                if (_shakeTime <= 0) transform.position = _basePos;
            }
            float h = Cam.orthographicSize * 2, w = h * Cam.aspect;
            for (int i = 0; i < _clouds.Length; i++)
            {
                var c = _clouds[i];
                if (!c.gameObject.activeSelf) continue;
                var p = c.transform.localPosition;
                p.x += Time.deltaTime * (0.12f + i * 0.05f) * (h / 12f);
                if (p.x > w * 0.75f) p.x = -w * 0.75f;
                c.transform.localPosition = p;
            }
        }

        public Vector3 ScreenToWorld(Vector2 screen)
        {
            var p = Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
            p.z = 0;
            return p;
        }
    }
}
