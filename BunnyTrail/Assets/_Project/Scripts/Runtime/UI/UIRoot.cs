using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BunnyTrail
{
    public abstract class UIScreen
    {
        public RectTransform Root;
        protected UIRoot UI;

        public void Create(UIRoot ui, Transform layer, string name)
        {
            UI = ui;
            Root = UIKit.Stretch(name, layer);
            Build();
        }

        protected abstract void Build();
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        /// <summary>Return true if the back press was handled.</summary>
        public virtual bool OnBack() => false;
        public virtual void Refresh() { }
    }

    public class Popup
    {
        public RectTransform Root, Panel, Content;
        public bool Closable = true;
        public Action OnClosed;
        protected UIRoot UI;
        Image _dim;

        public void Create(UIRoot ui, Transform layer, string title, Vector2 size, string ribbonColor = "pink")
        {
            UI = ui;
            Root = UIKit.Stretch("Popup_" + title, layer);
            var dimColor = Palette.Pine;
            dimColor.a = 0.63f;
            _dim = UIKit.Fill(Root, dimColor, true);
            var safe = UIKit.Stretch("Safe popup area", Root);
            safe.gameObject.AddComponent<SafeArea>();
            var frame = UIKit.Node("Popup frame", safe, UIKit.Center, size, new Vector2(0, -20));
            Canvas.ForceUpdateCanvases();
            float fit = Mathf.Min(1f, (safe.rect.width - 90f) / size.x, (safe.rect.height - 145f) / size.y);
            frame.localScale = Vector3.one * Mathf.Max(0.1f, fit);
            Panel = UIKit.Node("Panel", frame, UIKit.Center, size, Vector2.zero);
            var bg = Panel.gameObject.AddComponent<Image>();
            bg.sprite = Res.UI("9s_70_panel");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;
            Content = UIKit.Stretch("Content", Panel);
            if (!string.IsNullOrEmpty(title))
            {
                var rib = UIKit.Img(Panel, Res.UI("9s_96_ribbon"), UIKit.Top, new Vector2(Mathf.Min(size.x + 60, 900), 170), new Vector2(0, 20));
                rib.type = Image.Type.Sliced;
                UIKit.Label(rib.transform, title, 64, Color.white, UIKit.Center, new Vector2(Mathf.Min(size.x - 160, 640), 110), new Vector2(0, 14), TextAnchor.MiddleCenter, true, font: Res.FontTitle);
            }
            Build();
        }

        protected virtual void Build() { }

        public void AddClose()
        {
            UIKit.RoundButton(Panel, "pink", "ic_close", UIKit.TopRight, 120, new Vector2(-24, -24), Close, 0.45f);
        }

        public virtual void Show()
        {
            Root.gameObject.SetActive(true);
            var dimColor = Palette.Pine;
            dimColor.a = 0f;
            _dim.color = dimColor;
            Tw.Fade(_dim, 0.63f, 0.2f);
            Panel.localScale = Vector3.one * 0.75f;
            Tw.Scale(Panel, Vector3.one, 0.35f, Ease.OutBack);
            App.I?.Audio.Play("sfx_pop", 0.7f);
        }

        public virtual void Close()
        {
            UI.RemovePopup(this);
            Tw.Fade(_dim, 0f, 0.15f);
            Tw.Scale(Panel, Vector3.one * 0.8f, 0.15f, Ease.InBack).Then(() =>
            {
                if (Root) UnityEngine.Object.Destroy(Root.gameObject);
                OnClosed?.Invoke();
            });
        }
    }

    /// <summary>Canvas, screen stack, popups, toasts and the Android back button.</summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform ScreensLayer, PopupLayer, TopLayer;
        readonly Dictionary<Type, UIScreen> _screens = new Dictionary<Type, UIScreen>();
        readonly List<Popup> _popups = new List<Popup>();
        UIScreen _current;
        CanvasScaler _scaler;
        Image _fade;
        RectTransform _toast;
        public bool InputBlocked;

        public UIScreen Current => _current;
        public bool HasPopup => _popups.Count > 0;

        public void Init()
        {
            var cgo = new GameObject("Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            Canvas = cgo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            _scaler = cgo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080, 1920);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            UpdateMatch();
            cgo.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var safe = UIKit.Stretch("Safe", cgo.transform);
            safe.gameObject.AddComponent<SafeArea>();
            ScreensLayer = UIKit.Stretch("Screens", safe);
            PopupLayer = UIKit.Stretch("Popups", cgo.transform);
            TopLayer = UIKit.Stretch("Top", cgo.transform);
            _fade = UIKit.Fill(TopLayer, new Color(1f, 0.97f, 0.9f, 0f), false);
        }

        void UpdateMatch()
        {
            float aspect = (float)Screen.height / Mathf.Max(1, Screen.width);
            _scaler.matchWidthOrHeight = aspect >= 16f / 9f - 0.01f ? 0f : 1f;
        }

        public T GetScreen<T>() where T : UIScreen, new()
        {
            if (_screens.TryGetValue(typeof(T), out var s)) return (T)s;
            var scr = new T();
            scr.Create(this, ScreensLayer, typeof(T).Name);
            scr.Root.gameObject.SetActive(false);
            _screens[typeof(T)] = scr;
            return scr;
        }

        public T Show<T>() where T : UIScreen, new()
        {
            var next = GetScreen<T>();
            if (_current != null && _current != next)
            {
                _current.OnHide();
                _current.Root.gameObject.SetActive(false);
            }
            _current = next;
            next.Root.gameObject.SetActive(true);
            var cg = next.Root.GetComponent<CanvasGroup>() ?? next.Root.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            Tw.Fade(cg, 1, 0.25f);
            next.OnShow();
            return next;
        }

        public T Popup<T>(string title, Vector2 size, string ribbon = "pink") where T : Popup, new()
        {
            var p = new T();
            p.Create(this, PopupLayer, title, size, ribbon);
            _popups.Add(p);
            p.Show();
            return p;
        }

        internal void RemovePopup(Popup p) => _popups.Remove(p);

        public void CloseAllPopups()
        {
            foreach (var p in _popups.ToArray()) p.Close();
        }

        public void Fade(Action mid, float dur = 0.22f)
        {
            InputBlocked = true;
            _fade.raycastTarget = true;
            Tw.Fade(_fade, 1f, dur, Ease.InQuad).Then(() =>
            {
                try { mid?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
                Tw.Fade(_fade, 0f, dur, Ease.OutQuad, 0.05f).Then(() => { _fade.raycastTarget = false; InputBlocked = false; });
            });
        }

        public void Toast(string message, float seconds = 2.2f)
        {
            if (_toast) Destroy(_toast.gameObject);
            var bg = UIKit.Img(TopLayer, Res.UI("9s_46_toast"), UIKit.Center, new Vector2(860, 150), new Vector2(0, 520));
            bg.type = Image.Type.Sliced;
            _toast = bg.rectTransform;
            UIKit.Label(bg.transform, message, 46, Color.white, UIKit.Center, new Vector2(780, 120), Vector2.zero, TextAnchor.MiddleCenter, false);
            var t = _toast;
            UIKit.PopIn(t, 0, 0.7f);
            Tw.Delay(seconds, () => { if (t) Tw.Scale(t, Vector3.zero, 0.2f, Ease.InBack).Then(() => { if (t) Destroy(t.gameObject); }); });
        }

        public void Message(string title, string body, string button = "OK", Action onOk = null)
        {
            var p = Popup<MessagePopup>(title, new Vector2(860, 620));
            p.Setup(body, button, onOk);
        }

        public void Confirm(string title, string body, string yes, string no, Action onYes)
        {
            var p = Popup<ConfirmPopup>(title, new Vector2(860, 640));
            p.Setup(body, yes, no, onYes);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !InputBlocked) Back();
        }

        public void Back()
        {
            if (_popups.Count > 0)
            {
                var top = _popups[_popups.Count - 1];
                if (top.Closable) top.Close();
                return;
            }
            if (_current != null && _current.OnBack()) return;
            Confirm("Leaving?", "Bunny will miss you! Close the game?", "Quit", "Stay", Application.Quit);
        }

        float _lastAspect;
        void LateUpdate()
        {
            float a = (float)UnityEngine.Screen.height / Mathf.Max(1, UnityEngine.Screen.width);
            if (Mathf.Abs(a - _lastAspect) > 0.001f) { _lastAspect = a; UpdateMatch(); }
        }
    }

    public sealed class MessagePopup : Popup
    {
        public void Setup(string body, string button, Action onOk)
        {
            UIKit.Label(Content, body, 50, Palette.Ink, UIKit.Center, new Vector2(740, 300), new Vector2(0, 50), TextAnchor.MiddleCenter, false);
            UIKit.Button(Content, "green", button, UIKit.Bottom, new Vector2(420, 150), new Vector2(0, 110), () => { Close(); onOk?.Invoke(); });
        }
    }

    public sealed class ConfirmPopup : Popup
    {
        public void Setup(string body, string yes, string no, Action onYes)
        {
            UIKit.Label(Content, body, 50, Palette.Ink, UIKit.Center, new Vector2(740, 300), new Vector2(0, 60), TextAnchor.MiddleCenter, false);
            UIKit.Button(Content, "cream", no, UIKit.Bottom, new Vector2(330, 150), new Vector2(-190, 110), Close);
            UIKit.Button(Content, "orange", yes, UIKit.Bottom, new Vector2(330, 150), new Vector2(190, 110), () => { Close(); onYes?.Invoke(); });
        }
    }
}
