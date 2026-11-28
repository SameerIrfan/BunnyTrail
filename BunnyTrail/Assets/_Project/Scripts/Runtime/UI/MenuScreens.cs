using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BunnyTrail
{
    /// <summary>Coin counter chip shared by several screens.</summary>
    public sealed class CoinChip
    {
        readonly Text _text;
        public readonly RectTransform Root;

        public CoinChip(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var bg = UIKit.Img(parent, Res.UI("9s_46_chip"), anchor, new Vector2(300, 104), pos, null, true);
            bg.type = Image.Type.Sliced;
            Root = bg.rectTransform;
            UIKit.Img(bg.transform, Res.UI("coin"), UIKit.Left, new Vector2(92, 92), new Vector2(40, 2));
            _text = UIKit.Label(bg.transform, "0", 50, Palette.Ink, UIKit.Center, new Vector2(160, 80), new Vector2(10, 2));
            var plus = UIKit.RoundButton(bg.transform, "green", "ic_plus", UIKit.Right, 74, new Vector2(-30, 2), () => App.I.UI.Popup<StorePopup>("Shop", new Vector2(920, 1700)), 0.5f);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => App.I.UI.Popup<StorePopup>("Shop", new Vector2(920, 1700)));
        }

        public void Refresh() { if (_text) _text.text = App.I.Economy.Coins.ToString(); }
    }

    public sealed class MainMenuScreen : UIScreen
    {
        CoinChip _coins;
        Button _gift, _free, _wheel, _pass;
        GameObject _giftDot, _wheelDot, _passDot;
        Text _playSub;
        static bool _autoCalendarShown;
        static App A => App.I;

        public static void OpenCalendar() => A.UI.Popup<CalendarPopup>("Daily Rewards", new Vector2(940, 1360));
        public static void OpenWheel() => A.UI.Popup<WheelPopup>("Lucky Wheel", new Vector2(940, 1460));
        public static void OpenPass() => A.UI.Popup<PassPopup>("Garden Pass", new Vector2(960, 1600));

        static GameObject Dot(Transform parent)
        {
            var d = UIKit.Img(parent, Res.UI("round_pink"), UIKit.TopRight, new Vector2(54, 56), new Vector2(-6, -6));
            UIKit.Label(d.transform, "!", 34, Palette.Ink, UIKit.Center, new Vector2(50, 50), new Vector2(0, 3));
            return d.gameObject;
        }

        Button SideButton(string color, string icon, string label, float y, System.Action act, out GameObject dot)
        {
            var b = UIKit.RoundButton(Root, color, icon, UIKit.TopLeft, 140, new Vector2(96, y), act, 0.5f);
            UIKit.Label(Root, label, 30, Palette.Cream, UIKit.TopLeft, new Vector2(190, 44), new Vector2(96, y - 92),
                TextAnchor.MiddleCenter, true, Palette.Pine, 3f);
            dot = Dot(b.transform);
            return b;
        }

        protected override void Build()
        {
            _coins = new CoinChip(Root, UIKit.TopLeft, new Vector2(180, -80));
            _gift = UIKit.RoundButton(Root, "pink", "ic_gift", UIKit.TopRight, 130, new Vector2(-84, -84), OpenCalendar, 0.5f);
            _giftDot = Dot(_gift.transform);
            _wheel = SideButton("yellow", "ic_wheel", "Spin", -660, OpenWheel, out _wheelDot);
            _pass = SideButton("green", "ic_pass", "Pass", -880, OpenPass, out _passDot);
            _free = UIKit.RoundButton(Root, "purple", "ic_video", UIKit.TopRight, 130, new Vector2(-234, -84), FreeCoins, 0.46f);
            UIKit.Img(_free.transform, Res.UI("coin"), UIKit.BottomRight, new Vector2(60, 60), new Vector2(-12, 12));

            var logo = UIKit.Img(Root, Res.UI("logo"), UIKit.Top, new Vector2(850, 434), new Vector2(0, -335));
            logo.name = "Logo";
            UIKit.Label(Root, "Clear the Way. Find the Carrot.", 39, Palette.Pine, UIKit.Top,
                new Vector2(860, 65), new Vector2(0, -524), font: Res.FontTitle);
            Tw.Value(0, 1, 100000f, k => { if (logo) logo.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.3f) * 1.5f); }, Ease.Linear, 0, logo.rectTransform);

            var play = UIKit.Button(Root, "green", "PLAY", UIKit.Bottom, new Vector2(620, 190), new Vector2(0, 408), () => A.PlayLevel(A.Progress.Current()), "ic_play", 96);
            var playLabel = play.transform.Find("Text").GetComponent<RectTransform>();
            playLabel.anchoredPosition += new Vector2(0, 18);
            _playSub = UIKit.Label(play.transform, "", 32, Palette.Cream, UIKit.Bottom,
                new Vector2(500, 46), new Vector2(32, 31), TextAnchor.MiddleCenter, false);
            var row = new[]
            {
                ("blue", "ic_levels", "Worlds", (System.Action)(() => A.GoToWorlds())),
                ("pink", "ic_wardrobe", "Bunny", (System.Action)(() => A.UI.Show<CollectionScreen>())),
                ("orange", "ic_cart", "Shop", (System.Action)(() => A.UI.Popup<StorePopup>("Shop", new Vector2(920, 1700)))),
                ("purple", "ic_gear", "Settings", (System.Action)(() => A.UI.Popup<SettingsPopup>("Settings", new Vector2(880, 1240)))),
            };
            for (int i = 0; i < row.Length; i++)
            {
                float x = (i - 1.5f) * 230;
                var (col, ic, label, act) = row[i];
                UIKit.RoundButton(Root, col, ic, UIKit.Bottom, 170, new Vector2(x, 200), act);
                UIKit.Label(Root, label, 35, Palette.Cream, UIKit.Bottom, new Vector2(220, 50), new Vector2(x, 88),
                    TextAnchor.MiddleCenter, true, Palette.Pine, 3f);
            }
        }

        void FreeCoins()
        {
            if (A.Economy.FreeCoinsLeft <= 0) { A.UI.Toast("No more free coins today. Come back tomorrow!"); return; }
            A.UI.Confirm("Free Coins", "Watch a short video to get " + Economy.FreeCoinsReward + " coins?\n(" + A.Economy.FreeCoinsLeft + " left today)", "Watch", "Later", () =>
            {
                A.Ads.ShowRewarded(Placements.FreeCoins, () =>
                {
                    A.Economy.GrantFreeCoins();
                    A.Audio.Play("sfx_reward");
                    A.UI.Toast("+" + Economy.FreeCoinsReward + " coins!");
                });
            });
        }

        public override void OnShow()
        {
            A.Economy.Changed -= Refresh;
            A.Economy.Changed += Refresh;
            A.Rewards.Changed -= Refresh;
            A.Rewards.Changed += Refresh;
            Refresh();
            if (!_autoCalendarShown && A.Rewards.CalendarAvailable && !AutoShot.Requested)
            {
                _autoCalendarShown = true;
                Tw.Delay(0.8f, () => { if (A.UI.Current == this && !A.UI.HasPopup) OpenCalendar(); });
            }
        }

        public override void OnHide()
        {
            A.Economy.Changed -= Refresh;
            A.Rewards.Changed -= Refresh;
        }

        public override void Refresh()
        {
            _coins.Refresh();
            var cur = A.Progress.Current();
            _playSub.text = cur != null ? "Level " + cur.Id : "";
            bool gift = A.Rewards.CalendarAvailable;
            _giftDot.SetActive(gift);
            _wheelDot.SetActive(A.Rewards.AnySpinWithoutAd);
            _passDot.SetActive(A.Rewards.Claimable > 0);
            Tw.Kill(_gift.transform);
            _gift.transform.localScale = Vector3.one;
            if (gift)
            {
                var t = _gift.transform;
                Tw.Value(0, 1, 100000f, k => { if (t) t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 6) * 8 * Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 1.5f))); }, Ease.Linear, 0, t);
            }
            else _gift.transform.localRotation = Quaternion.identity;
            _free.gameObject.SetActive(A.Economy.FreeCoinsLeft > 0);
        }
    }

    public sealed class WorldSelectScreen : UIScreen
    {
        readonly List<System.Action> _refreshers = new List<System.Action>();
        ScrollRect _scroll;
        static App A => App.I;

        protected override void Build()
        {
            UIKit.RoundButton(Root, "cream", "ic_back", UIKit.TopLeft, 130, new Vector2(90, -86), () => A.GoToMenu(), 0.45f)
                .transform.Find("Icon").GetComponent<Image>().color = Palette.InkSoft;
            var rib = UIKit.Img(Root, Res.UI("9s_96_ribbon"), UIKit.Top, new Vector2(700, 170), new Vector2(0, -90));
            rib.type = Image.Type.Sliced;
            UIKit.Label(rib.transform, "Worlds", 66, Color.white, UIKit.Center, new Vector2(480, 110), new Vector2(0, 14), TextAnchor.MiddleCenter, true, font: Res.FontTitle);

            var view = UIKit.Stretch("Scroll", Root);
            view.offsetMax = new Vector2(0, -190);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 30;
            int count = A.Progress.Worlds.Count;
            var content = UIKit.Node("Content", view, UIKit.Top, new Vector2(1080, 120 + count * 580), Vector2.zero, new Vector2(0.5f, 1));
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            _scroll.content = content;
            _scroll.viewport = view;
            for (int i = 0; i < count; i++)
            {
                var w = A.Progress.Worlds[i];
                float y = -300 - i * 580;
                var card = UIKit.Img(content, Res.UI("world_" + w.Theme), UIKit.Top, new Vector2(920, 492), new Vector2(0, y), null, true);
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                card.gameObject.AddComponent<PressFx>();
                var world = w;
                btn.onClick.AddListener(() =>
                {
                    A.Audio.Play("sfx_tap");
                    var reason = A.Progress.WorldLockReason(world);
                    if (reason != null) { A.UI.Message("Locked", reason); return; }
                    A.GoToLevelSelect(world);
                });
                var nameBg = UIKit.Img(card.transform, Res.UI("9s_46_chip"), UIKit.Bottom, new Vector2(620, 110), new Vector2(0, 30));
                nameBg.type = Image.Type.Sliced;
                UIKit.Label(nameBg.transform, (i + 1) + ". " + w.Name, 52, Palette.Ink, UIKit.Center, new Vector2(580, 90), new Vector2(0, 2), font: Res.FontTitle);
                var info = UIKit.Img(card.transform, Res.UI("9s_46_chip"), UIKit.TopRight, new Vector2(320, 96), new Vector2(-180, -70));
                info.type = Image.Type.Sliced;
                UIKit.Img(info.transform, Res.UI("star"), UIKit.Left, new Vector2(76, 76), new Vector2(46, 2));
                var stars = UIKit.Label(info.transform, "", 40, Palette.Ink, UIKit.Center, new Vector2(220, 70), new Vector2(30, 2));
                var pct = UIKit.Label(card.transform, "", 40, Color.white, UIKit.TopLeft, new Vector2(320, 70), new Vector2(190, -70), TextAnchor.MiddleCenter, true, Palette.InkSoft, 3f);
                var lockImg = UIKit.Img(card.transform, Res.UI("lock"), UIKit.Center, new Vector2(170, 170), new Vector2(0, 30));
                _refreshers.Add(() =>
                {
                    int s = A.Progress.StarsInWorld(world);
                    stars.text = s + "/" + world.Levels.Count * 3;
                    int done = A.Progress.CompletedInWorld(world);
                    pct.text = world.Levels.Count > 0 ? Mathf.RoundToInt(100f * done / world.Levels.Count) + "% done" : "";
                    bool unlocked = A.Progress.IsWorldUnlocked(world);
                    lockImg.gameObject.SetActive(!unlocked);
                    card.color = unlocked ? Color.white : new Color(0.75f, 0.75f, 0.75f, 1f);
                });
            }
        }

        public override void OnShow()
        {
            Refresh();
            // scroll to the newest unlocked world
            int idx = 0;
            for (int i = 0; i < A.Progress.Worlds.Count; i++) if (A.Progress.IsWorldUnlocked(A.Progress.Worlds[i])) idx = i;
            Canvas.ForceUpdateCanvases();
            float contentH = _scroll.content.rect.height, viewH = ((RectTransform)_scroll.transform).rect.height;
            float target = 300 + idx * 580 - viewH * 0.4f;
            _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(target / Mathf.Max(1, contentH - viewH));
        }
        public override void Refresh() { foreach (var r in _refreshers) r(); }
        public override bool OnBack() { A.GoToMenu(); return true; }
    }

    public sealed class LevelSelectScreen : UIScreen
    {
        WorldInfo _world;
        RectTransform _content;
        ScrollRect _scroll;
        Text _title, _stars;
        static App A => App.I;

        protected override void Build()
        {
            var view = UIKit.Stretch("Scroll", Root);
            view.offsetMax = new Vector2(0, -250);
            view.gameObject.AddComponent<RectMask2D>();
            var img = view.gameObject.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0.001f);
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.scrollSensitivity = 30;
            _content = UIKit.Node("Content", view, UIKit.Bottom, new Vector2(1080, 3000), Vector2.zero, new Vector2(0.5f, 0));
            _content.anchorMin = new Vector2(0, 0);
            _content.anchorMax = new Vector2(1, 0);
            _scroll.content = _content;
            _scroll.viewport = view;

            UIKit.RoundButton(Root, "cream", "ic_back", UIKit.TopLeft, 130, new Vector2(90, -86), () => A.GoToWorlds(), 0.45f)
                .transform.Find("Icon").GetComponent<Image>().color = Palette.InkSoft;
            var rib = UIKit.Img(Root, Res.UI("9s_96_ribbon"), UIKit.Top, new Vector2(720, 170), new Vector2(0, -90));
            rib.type = Image.Type.Sliced;
            _title = UIKit.Label(rib.transform, "", 56, Color.white, UIKit.Center, new Vector2(520, 110), new Vector2(0, 14), TextAnchor.MiddleCenter, true, font: Res.FontTitle);
            var chip = UIKit.Img(Root, Res.UI("9s_46_chip"), UIKit.TopRight, new Vector2(240, 96), new Vector2(-140, -210));
            chip.type = Image.Type.Sliced;
            UIKit.Img(chip.transform, Res.UI("star"), UIKit.Left, new Vector2(70, 70), new Vector2(42, 2));
            _stars = UIKit.Label(chip.transform, "", 38, Palette.Ink, UIKit.Center, new Vector2(150, 70), new Vector2(30, 2));
        }

        public void SetWorld(WorldInfo w)
        {
            _world = w;
            foreach (Transform c in _content) Object.Destroy(c.gameObject);
            _title.text = w.Name;
            int n = w.Levels.Count;
            float step = 250;
            float height = n * step + 400;
            _content.sizeDelta = new Vector2(0, height);
            var positions = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                float y = 260 + i * step;
                float x = Mathf.Sin(i * 0.9f) * 270;
                positions.Add(new Vector2(x, y));
            }
            // path dots
            for (int i = 0; i < n - 1; i++)
            {
                for (int k = 1; k < 5; k++)
                {
                    var p = Vector2.Lerp(positions[i], positions[i + 1], k / 5f);
                    UIKit.Img(_content, Res.UI("path_dot"), UIKit.Bottom, new Vector2(40, 40), p);
                }
            }
            var current = A.Progress.Current();
            RectTransform currentNode = null;
            for (int i = 0; i < n; i++)
            {
                var e = w.Levels[i];
                bool unlocked = A.Progress.IsUnlocked(e);
                bool done = A.Progress.IsCompleted(e);
                string style = done ? "node_done" : e == current ? "node_current" : unlocked ? "node_open" : "node_locked";
                var node = UIKit.Img(_content, Res.UI(style), UIKit.Bottom, new Vector2(190, 196), positions[i], null, true);
                if (unlocked)
                    UIKit.Label(node.transform, e.Number.ToString(), 72, Palette.Ink, UIKit.Center, new Vector2(160, 120), new Vector2(0, 8), font: Res.FontTitle);
                else
                    UIKit.Img(node.transform, Res.UI("ic_lock"), UIKit.Center, new Vector2(80, 80), new Vector2(0, 6), Palette.InkSoft);
                if (done)
                {
                    int s = A.Progress.Stars(e);
                    for (int k = 0; k < 3; k++)
                        UIKit.Img(node.transform, Res.UI(k < s ? "star" : "star_empty"), UIKit.Bottom, new Vector2(64, 64), new Vector2((k - 1) * 58, k == 1 ? -26 : -16));
                }
                var btn = node.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                node.gameObject.AddComponent<PressFx>();
                var entry = e;
                btn.onClick.AddListener(() =>
                {
                    if (!A.Progress.IsUnlocked(entry)) { A.Audio.Play("sfx_bump"); A.UI.Toast("Finish the previous level first!"); return; }
                    A.Audio.Play("sfx_tap");
                    A.PlayLevel(entry);
                });
                if (e == current)
                {
                    currentNode = node.rectTransform;
                    var face = UIKit.Img(node.transform, Res.Rabbit("bunny_face"), UIKit.Top, new Vector2(120, 148), new Vector2(0, 60));
                    face.preserveAspect = true;
                    var ft = face.rectTransform;
                    Tw.Value(0, 1, 100000f, k => { if (ft) ft.anchoredPosition = new Vector2(0, 60 + 14 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3))); }, Ease.Linear, 0, ft);
                }
            }
            _stars.text = A.Progress.StarsInWorld(w) + "/" + n * 3;
            Canvas.ForceUpdateCanvases();
            float viewH = ((RectTransform)_scroll.transform).rect.height;
            float target = currentNode != null ? currentNode.anchoredPosition.y : 0;
            float norm = Mathf.Clamp01((target - viewH * 0.45f) / Mathf.Max(1, height - viewH));
            _scroll.verticalNormalizedPosition = norm;
        }

        public override void OnShow() { if (_world != null) SetWorld(_world); }
        public override bool OnBack() { A.GoToWorlds(); return true; }
    }
}
