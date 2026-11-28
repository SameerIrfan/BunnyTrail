using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BunnyTrail
{
    static class RewardUI
    {
        public static App A => App.I;

        public static Image Card(Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, Color? tint = null)
        {
            var bg = UIKit.Img(parent, Res.UI("9s_46_chip"), anchor, size, pos, tint);
            bg.type = Image.Type.Sliced;
            return bg;
        }

        public static Image Icon(Transform parent, Reward r, Vector2 pos, float size)
        {
            var img = UIKit.Img(parent, Res.UI(r.Kind == RewardKind.Cosmetic ? "pass_badge" : r.Icon), UIKit.Center, new Vector2(size, size), pos);
            if (r.Kind == RewardKind.Cosmetic) img.sprite = Res.Rabbit(Economy.FindCosmetic(r.Cosmetic)?.Sprite ?? "cos_gold_crown");
            img.preserveAspect = true;
            return img;
        }

        public static string Describe(IList<Reward> rewards)
        {
            var parts = new List<string>();
            foreach (var r in rewards) parts.Add("+" + r.Label);
            return string.Join("  ", parts);
        }

        public static void Celebrate(string text)
        {
            A.Audio.Play("sfx_reward");
            Haptics.Success();
            A.UI.Toast(text, 2.4f);
        }
    }

    // ====================================================================== daily sign-in calendar

    public sealed class CalendarPopup : Popup
    {
        readonly List<System.Action> _refresh = new List<System.Action>();
        RectTransform _buttons;

        protected override void Build()
        {
            AddClose();
            var A = RewardUI.A;
            UIKit.Label(Content, "Sign in every day for bigger gifts!\nMiss a day and the calendar starts again.", 36, Palette.InkSoft,
                UIKit.Top, new Vector2(820, 110), new Vector2(0, -205), TextAnchor.MiddleCenter, false);
            for (int i = 0; i < 7; i++)
            {
                int day = i;
                bool big = i == 6;
                Vector2 size = big ? new Vector2(820, 250) : new Vector2(250, 290);
                Vector2 pos = big ? new Vector2(0, -1015) : new Vector2((i % 3 - 1) * 280, -425 - (i / 3) * 320);
                var card = RewardUI.Card(Content, UIKit.Top, size, pos);
                var title = UIKit.Label(card.transform, "Day " + (i + 1), 40, Palette.Ink, UIKit.Top, new Vector2(230, 56), new Vector2(big ? -250 : 0, -40), font: Res.FontTitle);
                var r = Rewards.Calendar[i];
                Image icon;
                if (big)
                {
                    icon = UIKit.Img(card.transform, Res.UI("chest_closed"), UIKit.Center, new Vector2(210, 194), new Vector2(-40, -4));
                    UIKit.Label(card.transform, r.Label + "\n+" + Rewards.CalendarDay7Hints + " hints", 36, Palette.Ink, UIKit.Right,
                        new Vector2(300, 120), new Vector2(-170, -6), TextAnchor.MiddleCenter, false);
                }
                else
                {
                    icon = RewardUI.Icon(card.transform, r, new Vector2(0, -6), 120);
                    UIKit.Label(card.transform, r.Label, 32, Palette.Ink, UIKit.Bottom, new Vector2(230, 48), new Vector2(0, 40), TextAnchor.MiddleCenter, false);
                }
                var check = UIKit.Img(card.transform, Res.UI("round_green"), UIKit.TopRight, new Vector2(70, 72), new Vector2(-14, -14));
                var ck = UIKit.Img(check.transform, Res.UI("ic_check"), UIKit.Center, new Vector2(40, 40), Vector2.zero, Palette.Cream);
                _refresh.Add(() =>
                {
                    int today = A.Rewards.CalendarIndex;
                    bool available = A.Rewards.CalendarAvailable;
                    bool claimed = day < today || (!available && day == today);
                    bool isToday = available && day == today;
                    check.gameObject.SetActive(claimed);
                    card.color = isToday ? Palette.C(255, 228, 150) : Color.white;
                    var cg = card.GetComponent<CanvasGroup>() ?? card.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = claimed ? 0.6f : 1f;
                    if (big) icon.sprite = Res.UI(claimed ? "chest_open" : "chest_closed");
                    Tw.Kill(card.transform);
                    card.transform.localScale = Vector3.one;
                    if (isToday)
                    {
                        var t = card.transform;
                        Tw.Value(0, 1, 100000f, k => { if (t) t.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.unscaledTime * 4f)); }, Ease.Linear, 0, t);
                    }
                });
            }
            _buttons = UIKit.Stretch("Buttons", Content);
            Refresh();
            A.Rewards.Changed += Refresh;
            OnClosed += () => A.Rewards.Changed -= Refresh;
        }

        void Refresh()
        {
            var A = RewardUI.A;
            foreach (var r in _refresh) r();
            foreach (Transform c in _buttons) Object.Destroy(c.gameObject);
            if (A.Rewards.CalendarAvailable)
            {
                UIKit.Button(_buttons, "green", "Collect", UIKit.Bottom, new Vector2(390, 150), new Vector2(-205, 105), () => Claim(false), "ic_check", 50);
                var watch = UIKit.Button(_buttons, "purple", "Watch: x2", UIKit.Bottom, new Vector2(390, 150), new Vector2(205, 105), () =>
                    A.Ads.ShowRewarded(Placements.DailyDouble, () => Claim(true)), "ic_video", 50);
                if (!A.Ads.RewardedReady(Placements.DailyDouble)) UIKit.SetInteractable(watch, false);
            }
            else
            {
                int next = (A.Rewards.CalendarIndex + 1) % 7 + 1;
                UIKit.Label(_buttons, "Come back tomorrow for Day " + next + "!", 40, Palette.Ink, UIKit.Bottom, new Vector2(800, 80), new Vector2(0, 110), font: Res.FontTitle);
            }
            if (A.Rewards.GoldenActive)
                UIKit.Label(_buttons, "Golden Pass: every gift is doubled!", 30, Palette.Terracotta, UIKit.Bottom, new Vector2(800, 44), new Vector2(0, 205), TextAnchor.MiddleCenter, false);
        }

        void Claim(bool doubled)
        {
            var got = RewardUI.A.Rewards.ClaimCalendar(doubled);
            if (got.Length == 0) return;
            RewardUI.Celebrate(RewardUI.Describe(got));
            Tw.Delay(0.9f, () => { if (Root) Close(); });
        }
    }

    // ====================================================================== lucky wheel

    public sealed class WheelPopup : Popup
    {
        RectTransform _disc;
        Text _status;
        RectTransform _buttons;
        bool _spinning;
        float _angle;

        protected override void Build()
        {
            AddClose();
            var A = RewardUI.A;
            _disc = UIKit.Img(Content, Res.UI("wheel_disc"), UIKit.Top, new Vector2(760, 760), new Vector2(0, -600)).rectTransform;
            int n = Rewards.Wheel.Length;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                float rad = a * Mathf.Deg2Rad;
                var slot = UIKit.Node("Slot" + i, _disc, UIKit.Center, new Vector2(140, 170), new Vector2(Mathf.Sin(rad) * 245, Mathf.Cos(rad) * 245));
                slot.localRotation = Quaternion.Euler(0, 0, -a);
                var r = Rewards.Wheel[i];
                RewardUI.Icon(slot, r, new Vector2(0, 26), 92);
                UIKit.Label(slot, r.Kind == RewardKind.Coins ? r.Amount.ToString() : "x" + r.Amount, 40, Palette.Ink, UIKit.Center, new Vector2(140, 50), new Vector2(0, -46), font: Res.FontTitle);
            }
            UIKit.Img(Content, Res.UI("wheel_hub"), UIKit.Top, new Vector2(170, 170), new Vector2(0, -600));
            UIKit.Img(Content, Res.UI("wheel_pointer"), UIKit.Top, new Vector2(110, 138), new Vector2(0, -212));
            _status = UIKit.Label(Content, "", 38, Palette.Ink, UIKit.Bottom, new Vector2(820, 90), new Vector2(0, 270), TextAnchor.MiddleCenter, false);
            _buttons = UIKit.Stretch("Buttons", Content);
            Refresh();
        }

        void Refresh()
        {
            var A = RewardUI.A;
            foreach (Transform c in _buttons) Object.Destroy(c.gameObject);
            var rw = A.Rewards;
            if (rw.FreeSpinAvailable)
            {
                _status.text = "Your free spin for today is ready!";
                UIKit.Button(_buttons, "green", "Spin!", UIKit.Bottom, new Vector2(520, 160), new Vector2(0, 115), () => Spin(Rewards.SpinSource.Free), "ic_wheel", 60);
            }
            else if (rw.SpinTokens > 0)
            {
                _status.text = "You have " + rw.SpinTokens + " bonus spin" + (rw.SpinTokens == 1 ? "" : "s") + ".";
                UIKit.Button(_buttons, "green", "Use a spin", UIKit.Bottom, new Vector2(520, 160), new Vector2(0, 115), () => Spin(Rewards.SpinSource.Token), "ic_wheel", 56);
            }
            else if (rw.AdSpinsLeft > 0)
            {
                _status.text = "Watch a video for another spin (" + rw.AdSpinsLeft + " left today).";
                var b = UIKit.Button(_buttons, "purple", "Watch: Spin", UIKit.Bottom, new Vector2(520, 160), new Vector2(0, 115), () =>
                    A.Ads.ShowRewarded(Placements.Spin, () => Spin(Rewards.SpinSource.Ad)), "ic_video", 56);
                if (!A.Ads.RewardedReady(Placements.Spin)) UIKit.SetInteractable(b, false);
            }
            else
            {
                _status.text = "That's all the spins for today.\nCome back tomorrow!";
            }
        }

        void Spin(Rewards.SpinSource source)
        {
            if (_spinning) return;
            var A = RewardUI.A;
            int seg = A.Rewards.Spin(source); // reward is granted & saved before the animation
            if (seg < 0) { Refresh(); return; }
            _spinning = true;
            Closable = false;
            foreach (Transform c in _buttons) Object.Destroy(c.gameObject);
            _status.text = "Round and round...";
            int n = Rewards.Wheel.Length;
            float segAngle = 360f / n;
            float jitter = Random.Range(-segAngle * 0.3f, segAngle * 0.3f);
            float baseAngle = Mathf.Repeat(_angle, 360f);
            float target = seg * segAngle + jitter;
            float delta = Mathf.Repeat(target - baseAngle, 360f) + 360f * 5;
            float from = _angle;
            int lastTick = Mathf.FloorToInt(from / segAngle);
            Tw.Value(from, from + delta, 4.2f, v =>
            {
                _angle = v;
                if (_disc) _disc.localRotation = Quaternion.Euler(0, 0, v);
                int tick = Mathf.FloorToInt(v / segAngle);
                if (tick != lastTick) { lastTick = tick; A.Audio.Play("sfx_tap", 0.45f, 0.05f, 1.25f); }
            }, Ease.OutCubic).Then(() =>
            {
                _spinning = false;
                Closable = true;
                var r = Rewards.Wheel[seg];
                RewardUI.Celebrate("You won " + r.Label + "!");
                if (_disc) Tw.Punch(_disc, Vector3.one, 0.04f, 0.4f);
                Refresh();
            });
        }

        public override void Close()
        {
            if (_spinning) return;
            base.Close();
        }
    }

    // ====================================================================== Garden Pass

    public sealed class PassPopup : Popup
    {
        Text _carrots, _season, _tier;
        Image _bar;
        RectTransform _top, _list;
        readonly List<System.Action> _rows = new List<System.Action>();

        protected override void Build()
        {
            AddClose();
            var A = RewardUI.A;
            UIKit.Img(Content, Res.UI("pass_badge"), UIKit.TopLeft, new Vector2(150, 162), new Vector2(120, -235));
            _season = UIKit.Label(Content, "", 34, Palette.InkSoft, UIKit.Top, new Vector2(600, 50), new Vector2(70, -190), TextAnchor.MiddleLeft, false);
            var tok = UIKit.Img(Content, Res.UI("carrot_token"), UIKit.Top, new Vector2(70, 70), new Vector2(-190, -258));
            _carrots = UIKit.Label(Content, "", 42, Palette.Ink, UIKit.Top, new Vector2(300, 60), new Vector2(0, -258), TextAnchor.MiddleLeft, true, null, 0, Res.FontTitle);
            _tier = UIKit.Label(Content, "", 32, Palette.InkSoft, UIKit.Top, new Vector2(220, 50), new Vector2(290, -258), TextAnchor.MiddleRight, false);
            var barBg = UIKit.Img(Content, null, UIKit.Top, new Vector2(620, 26), new Vector2(70, -310), Palette.C(225, 210, 180));
            _bar = UIKit.Img(barBg.transform, null, UIKit.Left, new Vector2(0, 26), Vector2.zero, Palette.Carrot);
            _bar.rectTransform.pivot = new Vector2(0, 0.5f);
            _top = UIKit.Stretch("Top", Content);

            UIKit.Label(Content, "FREE", 34, Palette.Ink, UIKit.Top, new Vector2(300, 50), new Vector2(-60, -598), font: Res.FontTitle);
            UIKit.Label(Content, "GOLDEN", 34, Palette.Terracotta, UIKit.Top, new Vector2(300, 50), new Vector2(250, -598), font: Res.FontTitle);

            var view = UIKit.Node("Scroll", Content, UIKit.Top, new Vector2(880, 800), new Vector2(0, -1035));
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.001f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            _list = UIKit.Node("Content", view, UIKit.Top, new Vector2(880, Rewards.Tiers.Count * 160 + 20), Vector2.zero, new Vector2(0.5f, 1));
            scroll.content = _list;
            scroll.viewport = view;
            foreach (var tier in Rewards.Tiers) Row(tier);
            UIKit.Label(Content, "Earn carrots: levels, ★★★ wins, videos, daily gifts and spins.", 28, Palette.InkSoft,
                UIKit.Bottom, new Vector2(820, 50), new Vector2(0, 62), TextAnchor.MiddleCenter, false);

            Refresh();
            A.Rewards.Changed += Refresh;
            A.Iap.Changed += Refresh;
            OnClosed += () => { A.Rewards.Changed -= Refresh; A.Iap.Changed -= Refresh; };
            Canvas.ForceUpdateCanvases();
            // scroll so the next unclaimed tier is visible
            int focus = Mathf.Clamp(A.Rewards.TierReached - 1, 0, Rewards.Tiers.Count - 1);
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(focus * 160f / Mathf.Max(1f, _list.rect.height - 800f));
        }

        void Row(PassTier t)
        {
            var A = RewardUI.A;
            float y = -90 - t.Index * 160;
            var num = UIKit.Img(_list, Res.UI("node_open"), UIKit.Top, new Vector2(120, 124), new Vector2(-350, y));
            var numText = UIKit.Label(num.transform, (t.Index + 1).ToString(), 46, Palette.Ink, UIKit.Center, new Vector2(110, 80), new Vector2(0, 6), font: Res.FontTitle);
            var free = Slot(t, false, new Vector2(-60, y));
            var gold = Slot(t, true, new Vector2(250, y));
            _rows.Add(() =>
            {
                bool reached = A.Rewards.Carrots >= t.Needed;
                num.sprite = Res.UI(reached ? "node_done" : "node_open");
                free();
                gold();
            });
        }

        System.Action Slot(PassTier t, bool golden, Vector2 pos)
        {
            var A = RewardUI.A;
            var r = golden ? t.Golden : t.Free;
            var card = RewardUI.Card(_list, UIKit.Top, new Vector2(290, 140), pos, golden ? Palette.C(255, 232, 170) : (Color?)null);
            RewardUI.Icon(card.transform, r, new Vector2(-92, 8), 84);
            UIKit.Label(card.transform, r.Short, 30, Palette.Ink, UIKit.Center, new Vector2(110, 40), new Vector2(-92, -44), font: Res.FontTitle);
            var holder = UIKit.Stretch("State", card.transform);
            return () =>
            {
                foreach (Transform c in holder) Object.Destroy(c.gameObject);
                if (A.Rewards.IsClaimed(t, golden))
                {
                    var ok = UIKit.Img(holder, Res.UI("round_green"), UIKit.Center, new Vector2(80, 82), new Vector2(62, 0));
                    UIKit.Img(ok.transform, Res.UI("ic_check"), UIKit.Center, new Vector2(44, 44), Vector2.zero, Palette.Cream);
                }
                else if (A.Rewards.CanClaim(t, golden))
                {
                    UIKit.Button(holder, "green", "Claim", UIKit.Center, new Vector2(150, 96), new Vector2(60, 0), () =>
                    {
                        if (A.Rewards.Claim(t, golden)) RewardUI.Celebrate("+" + r.Label);
                    }, null, 34);
                }
                else if (golden && !A.Rewards.GoldenActive)
                {
                    UIKit.Img(holder, Res.UI("ic_lock"), UIKit.Center, new Vector2(54, 54), new Vector2(62, 0), Palette.InkSoft);
                }
                else
                {
                    UIKit.Label(holder, t.Needed + "", 30, Palette.InkSoft, UIKit.Center, new Vector2(120, 44), new Vector2(64, 14), TextAnchor.MiddleCenter, false);
                    UIKit.Img(holder, Res.UI("carrot_token"), UIKit.Center, new Vector2(42, 42), new Vector2(64, -26));
                }
            };
        }

        void Refresh()
        {
            var A = RewardUI.A;
            var rw = A.Rewards;
            rw.RefreshSeason();
            _season.text = "Season ends in " + rw.SeasonDaysLeft + (rw.SeasonDaysLeft == 1 ? " day" : " days");
            _carrots.text = rw.Carrots.ToString();
            int reached = rw.TierReached;
            _tier.text = "Tier " + reached + "/" + Rewards.Tiers.Count;
            int prev = reached == 0 ? 0 : Rewards.Tiers[reached - 1].Needed;
            int next = reached >= Rewards.Tiers.Count ? prev : Rewards.Tiers[reached].Needed;
            float k = next == prev ? 1f : (rw.Carrots - prev) / (float)(next - prev);
            _bar.rectTransform.sizeDelta = new Vector2(620 * Mathf.Clamp01(k), 26);

            foreach (Transform c in _top) Object.Destroy(c.gameObject);
            if (rw.GoldenActive)
                UIKit.Label(_top, "Golden Pass active! Double daily gifts and no ads between levels.", 30, Palette.Terracotta, UIKit.Top, new Vector2(820, 70), new Vector2(0, -370), TextAnchor.MiddleCenter, false);
            else
                UIKit.Button(_top, "yellow", "Golden Pass  " + A.Iap.Price(Products.GoldenPass), UIKit.Top, new Vector2(820, 120), new Vector2(0, -385), () =>
                    A.Iap.Buy(Products.GoldenPass, res =>
                    {
                        if (res == PurchaseOutcome.Success) RewardUI.Celebrate("Golden Pass unlocked!");
                    }), "ic_pass", 42);
            var watch = UIKit.Button(_top, "purple", "+" + Rewards.CarrotsVideo + " carrots (" + rw.CarrotVideosLeft + ")", UIKit.Top, new Vector2(400, 120), new Vector2(-210, -505), () =>
                A.Ads.ShowRewarded(Placements.PassCarrots, () => { if (rw.GrantCarrotVideo()) RewardUI.Celebrate("+" + Rewards.CarrotsVideo + " carrots!"); }), "ic_video", 36);
            if (rw.CarrotVideosLeft <= 0 || !A.Ads.RewardedReady(Placements.PassCarrots)) UIKit.SetInteractable(watch, false);
            int claimable = rw.Claimable;
            var all = UIKit.Button(_top, "green", "Claim all (" + claimable + ")", UIKit.Top, new Vector2(400, 120), new Vector2(210, -505), () =>
            {
                int n = rw.ClaimAll();
                if (n > 0) RewardUI.Celebrate(n + " rewards collected!");
            }, null, 36);
            if (claimable == 0) UIKit.SetInteractable(all, false);
            foreach (var r in _rows) r();
        }
    }

    // ====================================================================== bonus chest (every 5 levels)

    public sealed class ChestPopup : Popup
    {
        Image _chest;

        protected override void Build()
        {
            AddClose();
            var A = RewardUI.A;
            _chest = UIKit.Img(Content, Res.UI("chest_closed"), UIKit.Top, new Vector2(320, 296), new Vector2(0, -330));
            var t = _chest.transform;
            Tw.Value(0, 1, 100000f, k => { if (t) t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 7f) * 4f * Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 1.6f))); }, Ease.Linear, 0, t);
            UIKit.Label(Content, "You found a bonus chest for finishing " + Rewards.ChestEvery + " levels!", 40, Palette.Ink, UIKit.Top,
                new Vector2(780, 120), new Vector2(0, -560), TextAnchor.MiddleCenter, false);
            UIKit.Button(Content, "green", "Open: " + Rewards.ChestSmall.Label, UIKit.Bottom, new Vector2(640, 150), new Vector2(0, 120), () => Open(false), "ic_check", 46);
            var big = UIKit.Button(Content, "purple", "Watch: " + Rewards.ChestBigCoins.Amount + " coins + hint", UIKit.Bottom, new Vector2(640, 150), new Vector2(0, 295), () =>
                A.Ads.ShowRewarded(Placements.Chest, () => Open(true)), "ic_video", 42);
            if (!A.Ads.RewardedReady(Placements.Chest)) UIKit.SetInteractable(big, false);
        }

        void Open(bool big)
        {
            var got = RewardUI.A.Rewards.OpenChest(big);
            if (got.Length == 0) { Close(); return; }
            if (_chest) { Tw.Kill(_chest.transform); _chest.transform.localRotation = Quaternion.identity; _chest.sprite = Res.UI("chest_open"); Tw.Punch(_chest.transform, Vector3.one, 0.15f, 0.4f); }
            RewardUI.Celebrate(RewardUI.Describe(got));
            Tw.Delay(1.1f, () => { if (Root) Close(); });
        }
    }
}
