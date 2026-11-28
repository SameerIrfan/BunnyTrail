using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunnyTrail
{
    /// <summary>Code-first uGUI construction helpers using the generated paper UI kit.</summary>
    public static class UIKit
    {
        public static readonly Vector2 TopLeft = new Vector2(0, 1), Top = new Vector2(0.5f, 1), TopRight = new Vector2(1, 1);
        public static readonly Vector2 Left = new Vector2(0, 0.5f), Center = new Vector2(0.5f, 0.5f), Right = new Vector2(1, 0.5f);
        public static readonly Vector2 BottomLeft = new Vector2(0, 0), Bottom = new Vector2(0.5f, 0), BottomRight = new Vector2(1, 0);

        public static RectTransform Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Node(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Vector2 anchor, Vector2 size, Vector2 pos, Color? color = null, bool raycast = false)
        {
            var rt = Node(sprite ? sprite.name : "Image", parent, anchor, size, pos);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.preserveAspect = sprite != null && sprite.border == Vector4.zero;
            return img;
        }

        public static Image Fill(Transform parent, Color color, bool raycast = true)
        {
            var rt = Stretch("Fill", parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 rectSize, Vector2 pos,
            TextAnchor align = TextAnchor.MiddleCenter, bool black = true, Color? outline = null, float outlineSize = 4f, Font font = null)
        {
            var rt = Node("Label", parent, anchor, rectSize, pos);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font ? font : (black ? Res.FontBlack : Res.FontBold);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = size;
            t.resizeTextMinSize = Mathf.Max(10, size / 2);
            t.lineSpacing = 0.95f;
            if (outline.HasValue)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = outline.Value;
                o.effectDistance = new Vector2(outlineSize, -outlineSize);
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(outline.Value.r, outline.Value.g, outline.Value.b, 0.6f);
                sh.effectDistance = new Vector2(0, -outlineSize * 1.6f);
            }
            return t;
        }

        public static Color ControlInk(string color) => color == "green" ? Palette.Cream : Palette.Ink;

        public static Button Button(Transform parent, string color, string label, Vector2 anchor, Vector2 size, Vector2 pos, Action onClick,
            string icon = null, int fontSize = 64)
        {
            var img = Img(parent, Res.UI("9s_64_btn_" + color), anchor, size, pos, null, true);
            img.type = Image.Type.Sliced;
            img.gameObject.name = "Btn_" + label;
            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            img.gameObject.AddComponent<PressFx>();
            btn.onClick.AddListener(() => { App.I?.Audio.Play("sfx_tap", 0.8f); onClick?.Invoke(); });
            var textColor = ControlInk(color);
            float iconW = 0;
            if (!string.IsNullOrEmpty(icon))
            {
                iconW = size.y * 0.55f;
                var ic = Img(img.transform, Res.UI(icon), Left, new Vector2(iconW, iconW), new Vector2(size.y * 0.42f + iconW * 0.3f, 4));
                ic.preserveAspect = true;
                if (icon.StartsWith("ic_", StringComparison.Ordinal)) ic.color = textColor;
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(img.transform, label, fontSize, textColor, Center, new Vector2(size.x - 40 - iconW * 1.2f, size.y * 0.8f),
                    new Vector2(iconW * 0.55f, 6), TextAnchor.MiddleCenter, true);
                t.name = "Text";
            }
            return btn;
        }

        public static Button RoundButton(Transform parent, string color, string icon, Vector2 anchor, float size, Vector2 pos, Action onClick, float iconScale = 0.5f)
        {
            var img = Img(parent, Res.UI("round_" + color), anchor, new Vector2(size, size * 176f / 170f), pos, null, true);
            img.preserveAspect = true;
            img.gameObject.name = "Round_" + icon;
            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            img.gameObject.AddComponent<PressFx>();
            btn.onClick.AddListener(() => { App.I?.Audio.Play("sfx_tap", 0.8f); onClick?.Invoke(); });
            if (icon != null)
            {
                var ic = Img(img.transform, Res.UI(icon), Center, new Vector2(size * iconScale, size * iconScale), new Vector2(0, size * 0.03f));
                ic.name = "Icon";
                ic.preserveAspect = true;
                if (icon.StartsWith("ic_", StringComparison.Ordinal)) ic.color = ControlInk(color);
            }
            return btn;
        }

        /// <summary>Small round count badge (e.g. remaining undos / hints).</summary>
        public static Text Badge(Transform parent, Vector2 pos, Color color, float size = 64)
        {
            var bg = Img(parent, Res.UI("round_" + (color == Palette.Pink ? "pink" : "purple")), TopRight, new Vector2(size, size), pos);
            bg.name = "Badge";
            var t = Label(bg.transform, "0", (int)(size * 0.5f), Palette.Ink, Center, new Vector2(size, size), new Vector2(0, 3));
            return t;
        }

        public static void SetText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t) t.text = text;
        }

        public static void SetInteractable(Button b, bool on)
        {
            b.interactable = on;
            var cg = b.GetComponent<CanvasGroup>() ?? b.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = on ? 1f : 0.5f;
        }

        public static RectTransform Row(Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, float spacing)
        {
            var rt = Node("Row", parent, anchor, size, pos);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = false;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return rt;
        }

        public static void PopIn(Transform t, float delay = 0f, float from = 0.6f)
        {
            t.localScale = Vector3.one * from;
            Tw.Scale(t, Vector3.one, 0.35f, Ease.OutBack, delay);
        }
    }

    /// <summary>Squishy press feedback for buttons.</summary>
    public sealed class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 _base = Vector3.one;
        bool _pressed;

        void Awake() { _base = transform.localScale; }

        public void OnPointerDown(PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b && !b.interactable) return;
            _pressed = true;
            Tw.Kill(transform);
            Tw.Scale(transform, new Vector3(_base.x * 1.04f, _base.y * 0.9f, 1), 0.08f, Ease.OutQuad);
            Haptics.Light();
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (_pressed) Release(); }

        void Release()
        {
            _pressed = false;
            Tw.Kill(transform);
            Tw.Scale(transform, _base, 0.25f, Ease.OutBackStrong);
        }
    }

    /// <summary>Keeps a RectTransform inside Screen.safeArea.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        Rect _last;
        RectTransform _rt;

        void Awake() { _rt = (RectTransform)transform; Apply(); }
        void Update() { if (_last != Screen.safeArea) Apply(); }

        void Apply()
        {
            _last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var min = _last.position;
            var max = _last.position + _last.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = _rt.offsetMax = Vector2.zero;
        }
    }
}
