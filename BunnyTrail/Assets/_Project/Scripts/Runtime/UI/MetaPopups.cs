using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BunnyTrail
{
    public sealed class SettingsPopup : Popup
    {
        public const string PrivacyPolicyUrl = "https://example.com/bunnytrail/privacy";

        protected override void Build()
        {
            AddClose();
            var A = App.I;
            Toggles(Content, new Vector2(0, -260), true);
            float y = -560;
            if (A.Ads.PrivacyOptionsRequired)
            {
                UIKit.Button(Content, "blue", "Privacy Options", UIKit.Top, new Vector2(620, 140), new Vector2(0, y), () => A.Ads.ShowPrivacyOptions(null), "ic_shield", 46);
                y -= 165;
            }
            UIKit.Button(Content, "cream", "Restore Purchases", UIKit.Top, new Vector2(620, 140), new Vector2(0, y), () =>
            {
                A.Iap.Restore(ok => A.UI.Toast(ok ? "Purchases restored." : "Couldn't reach the store. Try again later."));
            }, null, 46);
            y -= 165;
            UIKit.Button(Content, "cream", "Privacy Policy", UIKit.Top, new Vector2(620, 140), new Vector2(0, y), () => Application.OpenURL(PrivacyPolicyUrl), null, 46);
            y -= 165;
            UIKit.Label(Content, GameInfo.Title + " v" + Application.version + "\nArt, music & code made with love.\nFont: Roboto (Apache 2.0)", 32, Palette.InkSoft, UIKit.Bottom, new Vector2(760, 150), new Vector2(0, 110), TextAnchor.MiddleCenter, false);
        }

        /// <summary>Music / sound / vibration toggles (also used by the pause menu).</summary>
        public static void Toggles(RectTransform parent, Vector2 pos, bool top = false)
        {
            var A = App.I;
            var anchor = top ? UIKit.Top : UIKit.Bottom;
            var items = new (string icon, string label, System.Func<bool> get, System.Action<bool> set)[]
            {
                ("ic_music", "Music", () => A.Save.Data.music, v => { A.Save.Data.music = v; A.Audio.RefreshMusicVolume(); }),
                ("ic_sound", "Sound", () => A.Save.Data.sfx, v => A.Save.Data.sfx = v),
                ("ic_vibrate", "Vibrate", () => A.Save.Data.haptics, v => { A.Save.Data.haptics = v; Haptics.Enabled = v; }),
            };
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                float x = (i - 1) * 230;
                Button b = null;
                b = UIKit.RoundButton(parent, it.get() ? "green" : "gray", it.icon, anchor, 160, pos + new Vector2(x, 0), () =>
                {
                    bool v = !it.get();
                    it.set(v);
                    A.Save.Save();
                    b.GetComponent<Image>().sprite = Res.UI("round_" + (v ? "green" : "gray"));
                });
                UIKit.Label(parent, it.label, 34, Palette.InkSoft, anchor, new Vector2(220, 50), pos + new Vector2(x, -110), TextAnchor.MiddleCenter, true);
            }
        }
    }

    public sealed class StorePopup : Popup
    {
        readonly List<System.Action> _refresh = new List<System.Action>();

        protected override void Build()
        {
            AddClose();
            var A = App.I;
            float y = -210;
            Item(ref y, "lock", "Remove Ads", "No more ads between levels\n+" + Economy.RemoveAdsBonus + " bonus coins", () => A.Iap.Price(Products.RemoveAds), () => Buy(Products.RemoveAds), () => A.Save.Data.removeAds);
            Item(ref y, "coin", "Handful of Coins", Products.Coins[Products.CoinsSmall] + " coins", () => A.Iap.Price(Products.CoinsSmall), () => Buy(Products.CoinsSmall), null);
            Item(ref y, "coin", "Basket of Coins", Products.Coins[Products.CoinsMedium] + " coins", () => A.Iap.Price(Products.CoinsMedium), () => Buy(Products.CoinsMedium), null);
            Item(ref y, "coin", "Cart of Coins", Products.Coins[Products.CoinsLarge] + " coins", () => A.Iap.Price(Products.CoinsLarge), () => Buy(Products.CoinsLarge), null);
            Item(ref y, "bulb", "3 Hints", "Spend 100 coins", () => "100", () =>
            {
                if (A.Economy.SpendCoins(100)) { A.Economy.AddHints(3); A.Audio.Play("sfx_coin"); A.UI.Toast("+3 hints!"); }
                else A.UI.Toast("Not enough coins yet!");
            }, null, "coin");
            Item(ref y, "video_badge", "Free Coins", "Watch a video: +" + Economy.FreeCoinsReward + " coins", () => "Watch", () =>
            {
                if (A.Economy.FreeCoinsLeft <= 0) { A.UI.Toast("No more free coins today."); return; }
                A.Ads.ShowRewarded(Placements.FreeCoins, () => { A.Economy.GrantFreeCoins(); A.Audio.Play("sfx_reward"); A.UI.Toast("+" + Economy.FreeCoinsReward + " coins!"); });
            }, null);
            var coins = new CoinChip(Content, UIKit.Bottom, new Vector2(0, 90));
            _refresh.Add(coins.Refresh);
            A.Economy.Changed += Refresh;
            A.Iap.Changed += Refresh;
            OnClosed += () => { A.Economy.Changed -= Refresh; A.Iap.Changed -= Refresh; };
            Refresh();
        }

        void Refresh() { foreach (var r in _refresh) r(); }

        void Buy(string id)
        {
            var A = App.I;
            A.Iap.Buy(id, r =>
            {
                if (r == PurchaseOutcome.Success) { A.Audio.Play("sfx_reward"); A.UI.Toast("Thank you!"); }
                else if (r == PurchaseOutcome.Pending) A.UI.Toast("Purchase pending...");
                else if (r == PurchaseOutcome.Failed) A.UI.Toast("Purchase failed. Please try again.");
            });
        }

        void Item(ref float y, string icon, string title, string desc, System.Func<string> price, System.Action buy, System.Func<bool> owned, string priceIcon = null)
        {
            var row = UIKit.Img(Content, Res.UI("9s_46_chip"), UIKit.Top, new Vector2(800, 170), new Vector2(0, y));
            row.type = Image.Type.Sliced;
            UIKit.Img(row.transform, Res.UI(icon), UIKit.Left, new Vector2(120, 120), new Vector2(84, 2));
            UIKit.Label(row.transform, title, 44, Palette.Ink, UIKit.Left, new Vector2(380, 60), new Vector2(350, 28), TextAnchor.MiddleLeft);
            UIKit.Label(row.transform, desc, 30, Palette.InkSoft, UIKit.Left, new Vector2(380, 70), new Vector2(350, -30), TextAnchor.MiddleLeft, false);
            var b = UIKit.Button(row.transform, "green", price(), UIKit.Right, new Vector2(230, 120), new Vector2(-130, 2), buy, priceIcon, 40);
            _refresh.Add(() =>
            {
                if (owned != null && owned()) { UIKit.SetText(b, "Owned"); UIKit.SetInteractable(b, false); }
                else UIKit.SetText(b, price());
            });
            y -= 190;
        }
    }

    public sealed class DailyPopup : Popup
    {
        protected override void Build()
        {
            AddClose();
            var A = App.I;
            var gift = UIKit.Img(Content, Res.UI("gift"), UIKit.Top, new Vector2(240, 240), new Vector2(0, -280));
            Tw.Value(0, 1, 100000f, k => { if (gift) gift.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 3) * 6); }, Ease.Linear, 0, gift.rectTransform);
            if (!A.Economy.DailyAvailable)
            {
                UIKit.Label(Content, "You've opened today's gift!\nCome back tomorrow for another.", 44, Palette.Ink, UIKit.Center, new Vector2(740, 200), new Vector2(0, -120), TextAnchor.MiddleCenter, false);
                return;
            }
            UIKit.Label(Content, "A gift for you: " + Economy.DailyGift + " coins!", 46, Palette.Ink, UIKit.Center, new Vector2(740, 120), new Vector2(0, -80), TextAnchor.MiddleCenter, false);
            var dbl = UIKit.Button(Content, "purple", "Watch: Double it!", UIKit.Bottom, new Vector2(620, 150), new Vector2(0, 280), () =>
            {
                A.Ads.ShowRewarded(Placements.DailyDouble, () => Claim(true));
            }, "ic_video", 48);
            if (!A.Ads.RewardedReady(Placements.DailyDouble)) UIKit.SetInteractable(dbl, false);
            UIKit.Button(Content, "green", "Collect " + Economy.DailyGift, UIKit.Bottom, new Vector2(620, 150), new Vector2(0, 110), () => Claim(false), "coin", 48);
        }

        void Claim(bool doubled)
        {
            var A = App.I;
            int n = A.Economy.ClaimDaily(doubled);
            if (n > 0) { A.Audio.Play("sfx_reward"); A.UI.Toast("+" + n + " coins!"); Fx.Sparkles(Vector3.zero, 1); }
            Close();
            A.UI.Current?.Refresh();
        }
    }

    /// <summary>Rabbit wardrobe: buy & equip cosmetics, previewed live on the menu rabbit.</summary>
    public sealed class CollectionScreen : UIScreen
    {
        CoinChip _coins;
        readonly List<System.Action> _cards = new List<System.Action>();
        static App A => App.I;

        protected override void Build()
        {
            UIKit.RoundButton(Root, "cream", "ic_back", UIKit.TopLeft, 130, new Vector2(90, -86), () => A.GoToMenu(), 0.45f)
                .transform.Find("Icon").GetComponent<Image>().color = Palette.InkSoft;
            _coins = new CoinChip(Root, UIKit.TopRight, new Vector2(-180, -84));
            var rib = UIKit.Img(Root, Res.UI("9s_96_ribbon"), UIKit.Top, new Vector2(700, 170), new Vector2(0, -230));
            rib.type = Image.Type.Sliced;
            UIKit.Label(rib.transform, "Bunny's Closet", 56, Color.white, UIKit.Center, new Vector2(520, 110), new Vector2(0, 14), TextAnchor.MiddleCenter, true, new Color(0.55f, 0.2f, 0.3f, 0.8f), 3f);

            var panel = UIKit.Img(Root, Res.UI("9s_70_panel"), UIKit.Bottom, new Vector2(1000, 860), new Vector2(0, 470));
            panel.type = Image.Type.Sliced;
            for (int i = 0; i < Economy.Cosmetics.Count; i++)
            {
                var c = Economy.Cosmetics[i];
                int col = i % 3, row = i / 3;
                var pos = new Vector2((col - 1) * 310, 180 - row * 380);
                var card = UIKit.Img(panel.transform, Res.UI("9s_46_chip"), UIKit.Center, new Vector2(290, 350), pos, null, true);
                card.type = Image.Type.Sliced;
                UIKit.Img(card.transform, Res.Rabbit(c.Sprite), UIKit.Top, new Vector2(200, 150), new Vector2(0, -95));
                UIKit.Label(card.transform, c.Name, 34, Palette.Ink, UIKit.Center, new Vector2(270, 60), new Vector2(0, -10));
                var b = UIKit.Button(card.transform, "green", " ", UIKit.Bottom, new Vector2(240, 110), new Vector2(0, 70), () => Tap(c), null, 38);
                _cards.Add(() =>
                {
                    bool owned = A.Economy.Owns(c.Id);
                    bool eq = A.Economy.IsEquipped(c.Id);
                    var img = b.GetComponent<Image>();
                    img.sprite = Res.UI("9s_64_btn_" + (eq ? "pink" : owned ? "blue" : "green"));
                    UIKit.SetText(b, eq ? "Wearing" : owned ? "Wear" : c.Price + "");
                });
            }
        }

        void Tap(Cosmetic c)
        {
            if (!A.Economy.Owns(c.Id))
            {
                if (A.Economy.Coins < c.Price) { A.UI.Toast("You need " + (c.Price - A.Economy.Coins) + " more coins."); return; }
                A.UI.Confirm("Buy " + c.Name + "?", "This costs " + c.Price + " coins.", "Buy", "Cancel", () =>
                {
                    if (A.Economy.Buy(c)) { A.Audio.Play("sfx_unlock"); A.Menu.RefreshCosmetics(true); Refresh(); }
                });
                return;
            }
            A.Economy.Equip(c, !A.Economy.IsEquipped(c.Id));
            A.Audio.Play("sfx_pop");
            A.Menu.RefreshCosmetics(true);
            Refresh();
        }

        public override void OnShow()
        {
            A.Menu.SetCloset(true);
            Refresh();
        }

        public override void OnHide() => A.Menu.SetCloset(false);

        public override void Refresh()
        {
            _coins.Refresh();
            foreach (var c in _cards) c();
        }

        public override bool OnBack() { A.GoToMenu(); return true; }
    }
}
