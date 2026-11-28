using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BunnyTrail
{
    public sealed class PausePopup : Popup
    {
        protected override void Build()
        {
            AddClose();
            var A = App.I;
            UIKit.Button(Content, "green", "Resume", UIKit.Top, new Vector2(600, 160), new Vector2(0, -230), Close, "ic_play");
            UIKit.Button(Content, "orange", "Restart", UIKit.Top, new Vector2(600, 160), new Vector2(0, -410), () =>
            {
                Close();
                A.PlayLevel(A.Game.Entry);
            }, "ic_replay");
            UIKit.Button(Content, "blue", "Levels", UIKit.Top, new Vector2(600, 160), new Vector2(0, -590), () =>
            {
                Close();
                A.GoToLevelSelect(A.Game.Entry.World);
            }, "ic_levels");
            UIKit.Button(Content, "purple", "Home", UIKit.Top, new Vector2(600, 160), new Vector2(0, -770), () =>
            {
                Close();
                A.GoToMenu();
            }, "ic_home");
            var entry = A.Game.Entry;
            if (entry != null && !A.Progress.IsCompleted(entry))
            {
                var skip = UIKit.Button(Content, "yellow", "Watch: Skip Level", UIKit.Top, new Vector2(600, 160), new Vector2(0, -950), () =>
                {
                    A.Ads.ShowRewarded(Placements.Skip, () =>
                    {
                        Close();
                        A.Progress.Skip(entry);
                        Analytics.Log("level_skip", entry.Id);
                        var next = A.Progress.Next(entry);
                        if (next != null && A.Progress.IsUnlocked(next)) A.PlayLevel(next);
                        else A.GoToWorlds();
                    });
                }, "ic_video", 54);
                if (!A.Ads.RewardedReady(Placements.Skip)) UIKit.SetInteractable(skip, false);
            }
            SettingsPopup.Toggles(Content, new Vector2(0, 190));
        }
    }

    public sealed class VictoryPopup : Popup
    {
        LevelEntry _entry;
        int _coins;
        Text _coinText;
        Button _bonus;
        readonly Image[] _stars = new Image[3];

        protected override void Build()
        {
            Closable = false;
        }

        public void Setup(LevelEntry entry, int stars, int moves, int coins, bool firstClear, bool worldComplete)
        {
            _entry = entry;
            _coins = coins;
            var A = App.I;
            UIKit.Img(Content, Res.UI("victory_illustration"), UIKit.Top, new Vector2(660, 300), new Vector2(0, -251));
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 180;
                float yy = i == 1 ? -462 : -482;
                var empty = UIKit.Img(Content, Res.UI("star_empty"), UIKit.Top, new Vector2(i == 1 ? 171 : 152, i == 1 ? 171 : 152), new Vector2(x, yy));
                _stars[i] = UIKit.Img(empty.transform, Res.UI("star"), UIKit.Center, empty.rectTransform.sizeDelta, Vector2.zero);
                _stars[i].gameObject.SetActive(false);
            }
            UIKit.Label(Content, "Level " + entry.Id + "  •  " + moves + (moves == 1 ? " move" : " moves"), 44, Palette.InkSoft, UIKit.Top, new Vector2(760, 70), new Vector2(0, -604), TextAnchor.MiddleCenter, false);
            string note = stars == 3 ? "Bunny-perfect! Fewest moves possible." :
                stars == 2 ? "Great! Solve it in " + entry.Def.Optimal + " moves for 3 stars." :
                "Yay! Try fewer moves (" + entry.Def.Par + " or less) for more stars.";
            if (worldComplete) note = "World complete! +" + Economy.WorldCompleteBonus + " bonus coins!";
            UIKit.Label(Content, note, 38, Palette.Ink, UIKit.Top, new Vector2(760, 100), new Vector2(0, -678), TextAnchor.MiddleCenter, false);

            var coinRow = UIKit.Node("Coins", Content, UIKit.Top, new Vector2(600, 110), new Vector2(0, -777));
            UIKit.Img(coinRow, Res.UI("coin"), UIKit.Center, new Vector2(100, 100), new Vector2(-110, 0));
            _coinText = UIKit.Label(coinRow, "+0", 70, Palette.Ink, UIKit.Center, new Vector2(260, 100), new Vector2(60, 0), TextAnchor.MiddleLeft);
            if (coins > 0 && A.Ads.RewardedReady(Placements.VictoryBonus))
            {
                _bonus = UIKit.Button(Content, "purple", "x" + Economy.VictoryVideoMultiplier + " Coins", UIKit.Top, new Vector2(500, 140), new Vector2(0, -927), ClaimBonus, "ic_video", 54);
            }
            var next = A.Progress.Next(entry);
            bool nextAvailable = next != null && A.Progress.IsUnlocked(next);
            UIKit.RoundButton(Content, "orange", "ic_replay", UIKit.Bottom, 150, new Vector2(-300, 120), () => { Close(); A.PlayLevel(entry); });
            UIKit.RoundButton(Content, "blue", "ic_levels", UIKit.Bottom, 150, new Vector2(300, 120), () => { Close(); A.AfterLevelBreak(() => A.GoToLevelSelect(entry.World)); }, 0.46f);
            var nb = UIKit.Button(Content, "green", nextAvailable ? "Next" : "Map", UIKit.Bottom, new Vector2(360, 170), new Vector2(0, 122), () =>
            {
                Close();
                if (nextAvailable) A.AfterLevelBreak(() => A.PlayLevel(next));
                else A.AfterLevelBreak(() => A.GoToWorlds());
            }, "ic_next", 66);
            Tw.Punch(nb.transform, Vector3.one, 0.1f, 0.6f, 1.6f);
            A.StartCoroutine(Reveal(stars));
        }

        IEnumerator Reveal(int stars)
        {
            yield return new WaitForSeconds(0.35f);
            for (int i = 0; i < stars; i++)
            {
                var s = _stars[i];
                if (s == null) yield break;
                s.gameObject.SetActive(true);
                s.transform.localScale = Vector3.one * 1.8f;
                Tw.Scale(s.transform, Vector3.one, 0.35f, Ease.OutBack);
                App.I.Audio.Play("sfx_star" + (i + 1));
                Haptics.Light();
                yield return new WaitForSeconds(0.32f);
            }
            int shown = 0;
            if (_coins > 0)
            {
                App.I.Audio.Play("sfx_coin");
                Tw.Value(0, _coins, 0.6f, v => { if (_coinText) _coinText.text = "+" + Mathf.RoundToInt(v); }, Ease.OutQuad);
            }
            else if (_coinText) _coinText.text = "+" + shown;
        }

        void ClaimBonus()
        {
            var A = App.I;
            A.Ads.ShowRewarded(Placements.VictoryBonus, () =>
            {
                int extra = _coins * (Economy.VictoryVideoMultiplier - 1);
                A.Economy.AddCoins(extra);
                int total = _coins * Economy.VictoryVideoMultiplier;
                if (_coinText) _coinText.text = "+" + total;
                A.Audio.Play("sfx_reward");
                if (_bonus) Object.Destroy(_bonus.gameObject);
                A.UI.Toast("+" + extra + " bonus coins!");
            });
        }
    }

    public sealed class OutOfUndosPopup : Popup
    {
        protected override void Build()
        {
            AddClose();
            var A = App.I;
            UIKit.Img(Content, Res.UI("undo_badge"), UIKit.Top, new Vector2(170, 170), new Vector2(0, -230));
            UIKit.Label(Content, "You've used all your undos for this level.\nReset is always free!", 44, Palette.Ink, UIKit.Top, new Vector2(760, 160), new Vector2(0, -400), TextAnchor.MiddleCenter, false);
            var watch = UIKit.Button(Content, "purple", "Watch: +" + Economy.UndoPack + " Undos", UIKit.Bottom, new Vector2(640, 150), new Vector2(0, 300), () =>
            {
                A.Ads.ShowRewarded(Placements.Undo, () =>
                {
                    A.Game.GrantUndos(Economy.UndoPack);
                    A.Audio.Play("sfx_reward");
                    Close();
                });
            }, "ic_video", 50);
            if (!A.Ads.RewardedReady(Placements.Undo)) UIKit.SetInteractable(watch, false);
            UIKit.Button(Content, "orange", Economy.UndoPackCost + " coins: +" + Economy.UndoPack + " Undos", UIKit.Bottom, new Vector2(640, 150), new Vector2(0, 120), () =>
            {
                if (A.Economy.SpendCoins(Economy.UndoPackCost))
                {
                    A.Game.GrantUndos(Economy.UndoPack);
                    A.Audio.Play("sfx_coin");
                    Close();
                }
                else A.UI.Toast("Not enough coins yet!");
            }, "coin", 50);
        }
    }

    public sealed class HintPopup : Popup
    {
        protected override void Build()
        {
            AddClose();
            var A = App.I;
            UIKit.Img(Content, Res.UI("bulb"), UIKit.Top, new Vector2(170, 170), new Vector2(0, -230));
            UIKit.Label(Content, "You're out of hints.\nGet one to see a helpful next move!", 44, Palette.Ink, UIKit.Top, new Vector2(760, 160), new Vector2(0, -400), TextAnchor.MiddleCenter, false);
            var watch = UIKit.Button(Content, "purple", "Watch: Free Hint", UIKit.Bottom, new Vector2(640, 150), new Vector2(0, 300), () =>
            {
                A.Ads.ShowRewarded(Placements.Hint, () =>
                {
                    Close();
                    A.Game.ComputeHint(null, () => { A.Economy.AddHints(1); A.UI.Toast("Your hint was saved for later."); });
                });
            }, "ic_video", 50);
            if (!A.Ads.RewardedReady(Placements.Hint)) UIKit.SetInteractable(watch, false);
            UIKit.Button(Content, "orange", Economy.HintCost + " coins: 1 Hint", UIKit.Bottom, new Vector2(640, 150), new Vector2(0, 120), () =>
            {
                if (A.Economy.BuyHint())
                {
                    Close();
                    A.Audio.Play("sfx_coin");
                    A.Game.ComputeHint(null, () => { A.Economy.AddHints(1); A.UI.Toast("Your hint was saved for later."); });
                }
                else A.UI.Toast("Not enough coins yet!");
            }, "coin", 50);
        }
    }

    /// <summary>Full-screen stand-in for a video ad in editor/desktop builds.</summary>
    public static class FakeAdOverlay
    {
        public static void Show(string label, bool rewarded, System.Action<bool> done)
        {
            var ui = App.I.UI;
            var root = UIKit.Stretch("FakeAd", ui.TopLayer);
            UIKit.Fill(root, new Color(0.1f, 0.1f, 0.12f, 0.96f), true);
            UIKit.Label(root, label, 56, Color.white, UIKit.Center, new Vector2(900, 300), new Vector2(0, 200), TextAnchor.MiddleCenter, false);
            var count = UIKit.Label(root, "3", 120, Palette.Yellow, UIKit.Center, new Vector2(300, 200), new Vector2(0, -40));
            bool finished = false;
            UIKit.Button(root, "cream", "Close", UIKit.Bottom, new Vector2(360, 140), new Vector2(0, 220), () =>
            {
                if (finished) return;
                finished = true;
                Object.Destroy(root.gameObject);
                done(false);
            });
            int t = 3;
            void Tick()
            {
                if (finished || !root) return;
                t--;
                count.text = t.ToString();
                if (t <= 0)
                {
                    finished = true;
                    Object.Destroy(root.gameObject);
                    done(true);
                    return;
                }
                Tw.Delay(1f, Tick);
            }
            Tw.Delay(1f, Tick);
        }
    }
}
