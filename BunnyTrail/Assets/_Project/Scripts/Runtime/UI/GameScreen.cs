using UnityEngine;
using UnityEngine.UI;

namespace BunnyTrail
{
    /// <summary>In-level HUD: top bar (home, level, pause), move counter & star targets, bottom controls.</summary>
    public sealed class GameScreen : UIScreen
    {
        Text _title, _subtitle, _moves, _targets;
        Text _undoBadge, _hintBadge;
        Image _hintVideo;
        Button _undo, _reset, _hint, _go;
        RectTransform _tip;
        Text _tipText;
        RectTransform _goPointer;

        static App A => App.I;

        protected override void Build()
        {
            // Paper labels stay legible against the light and night-time boards.
            UIKit.Img(Root, Res.UI("9s_70_panel"), UIKit.Top, new Vector2(660, 167), new Vector2(0, -88));
            UIKit.RoundButton(Root, "cream", "ic_home", UIKit.TopLeft, 130, new Vector2(90, -86), () => A.GoToLevelSelect(A.Game.Entry?.World), 0.48f)
                .transform.Find("Icon").GetComponent<Image>().color = Palette.InkSoft;
            UIKit.RoundButton(Root, "cream", "ic_pause", UIKit.TopRight, 130, new Vector2(-90, -86), OpenPause, 0.42f)
                .transform.Find("Icon").GetComponent<Image>().color = Palette.InkSoft;
            _title = UIKit.Label(Root, "Level 1-1", 66, Palette.Ink, UIKit.Top, new Vector2(590, 90), new Vector2(0, -65), font: Res.FontTitle);
            _subtitle = UIKit.Label(Root, "", 38, Palette.InkSoft, UIKit.Top, new Vector2(582, 55), new Vector2(0, -121), TextAnchor.MiddleCenter, false);

            var chip = UIKit.Img(Root, Res.UI("9s_46_chip"), UIKit.Top, new Vector2(560, 104), new Vector2(0, -214));
            chip.type = Image.Type.Sliced;
            _moves = UIKit.Label(chip.transform, "Moves 0", 46, Palette.Ink, UIKit.Left, new Vector2(240, 80), new Vector2(150, 2), TextAnchor.MiddleCenter);
            _targets = UIKit.Label(chip.transform, "", 34, Palette.InkSoft, UIKit.Right, new Vector2(280, 80), new Vector2(-160, 2), TextAnchor.MiddleCenter, false);

            // Reset, undo and hint flank the primary action on a paper shelf.
            UIKit.Img(Root, Res.UI("9s_70_panel"), UIKit.Bottom, new Vector2(1038, 276), new Vector2(0, 140));
            float y = 153;
            _reset = UIKit.RoundButton(Root, "orange", "ic_reset", UIKit.Bottom, 170, new Vector2(-405, y), () => A.Game.ResetBoard());
            _undo = UIKit.RoundButton(Root, "blue", "ic_undo", UIKit.Bottom, 170, new Vector2(-215, y), () => A.Game.Undo());
            _undoBadge = UIKit.Badge(_undo.transform, new Vector2(-14, -14), Palette.Pink, 70);
            _go = UIKit.Button(Root, "green", "GO!", UIKit.Bottom, new Vector2(330, 200), new Vector2(60, y), () => A.Game.Go(), null, 84);
            _hint = UIKit.RoundButton(Root, "yellow", "ic_hint", UIKit.Bottom, 170, new Vector2(345, y), () => A.Game.RequestHint());
            _hintBadge = UIKit.Badge(_hint.transform, new Vector2(-14, -14), Palette.Pink, 70);
            _hintVideo = UIKit.Img(_hint.transform, Res.UI("video_badge"), UIKit.TopRight, new Vector2(74, 74), new Vector2(-12, -12));

            UIKit.Label(Root, "Reset", 29, Palette.Ink, UIKit.Bottom, new Vector2(150, 42), new Vector2(-405, 56));
            UIKit.Label(Root, "Undo", 29, Palette.Ink, UIKit.Bottom, new Vector2(150, 42), new Vector2(-215, 56));
            UIKit.Label(Root, "Hint", 29, Palette.Ink, UIKit.Bottom, new Vector2(150, 42), new Vector2(345, 56));

            // tutorial tip bubble
            var tipBg = UIKit.Img(Root, Res.UI("9s_70_panel"), UIKit.Top, new Vector2(940, 190), new Vector2(0, -360));
            tipBg.type = Image.Type.Sliced;
            _tip = tipBg.rectTransform;
            var face = UIKit.Img(_tip, Res.Rabbit("bunny_face"), UIKit.Left, new Vector2(130, 160), new Vector2(84, 4));
            face.preserveAspect = true;
            _tipText = UIKit.Label(_tip, "", 42, Palette.Ink, UIKit.Center, new Vector2(720, 150), new Vector2(66, 2), TextAnchor.MiddleLeft, false);
            _tip.gameObject.SetActive(false);

            var ptr = UIKit.Img(Root, Res.Board("arrow_down"), UIKit.Bottom, new Vector2(130, 130), new Vector2(60, 340));
            _goPointer = ptr.rectTransform;
            _goPointer.gameObject.SetActive(false);
        }

        void OpenPause()
        {
            if (A.Game.Finished) return;
            A.UI.Popup<PausePopup>("Paused", new Vector2(860, 1360));
        }

        public override void OnShow()
        {
            A.Game.Changed -= Refresh;
            A.Game.Changed += Refresh;
            A.Economy.Changed -= Refresh;
            A.Economy.Changed += Refresh;
            HideTip();
            Refresh();
        }

        public override void OnHide()
        {
            A.Game.Changed -= Refresh;
            A.Economy.Changed -= Refresh;
        }

        public override bool OnBack()
        {
            OpenPause();
            return true;
        }

        public override void Refresh()
        {
            var g = A.Game;
            if (g == null || g.Session == null || g.Entry == null) return;
            _title.text = "Level " + g.Entry.Id;
            _subtitle.text = g.Session.Level.Name;
            _moves.text = "Moves " + g.Session.Moves;
            var l = g.Session.Level;
            _targets.text = "★★★ " + l.Optimal + "   ★★ " + l.Par;
            _undoBadge.text = g.Session.UndosLeft > 0 ? g.Session.UndosLeft.ToString() : "+";
            int hints = A.Economy.Hints;
            _hintBadge.transform.parent.gameObject.SetActive(true);
            _hintBadge.transform.parent.gameObject.SetActive(hints > 0);
            _hintBadge.text = hints.ToString();
            _hintVideo.gameObject.SetActive(hints <= 0);
            bool idle = !g.Busy && !g.Finished;
            UIKit.SetInteractable(_undo, idle && g.Session.HasHistory);
            UIKit.SetInteractable(_reset, idle && g.Session.HasHistory);
            UIKit.SetInteractable(_hint, idle);
            UIKit.SetInteractable(_go, idle);
        }

        public void ShowTip(string text, bool pointAtGo)
        {
            _tipText.text = text;
            if (!_tip.gameObject.activeSelf)
            {
                _tip.gameObject.SetActive(true);
                UIKit.PopIn(_tip, 0, 0.7f);
            }
            else Tw.Punch(_tip, Vector3.one, 0.05f, 0.25f);
            _goPointer.gameObject.SetActive(pointAtGo);
            if (pointAtGo)
            {
                var pt = _goPointer;
                Tw.Kill(pt);
                Tw.Value(0, 1, 100f, k => { if (pt) pt.anchoredPosition = new Vector2(60, 330 + 22 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4))); }, Ease.Linear, 0, pt);
                Tw.Punch(_go.transform, Vector3.one, 0.12f, 0.5f);
            }
        }

        public void HideTip()
        {
            if (_tip) _tip.gameObject.SetActive(false);
            if (_goPointer) { Tw.Kill(_goPointer); _goPointer.gameObject.SetActive(false); }
        }
    }
}
