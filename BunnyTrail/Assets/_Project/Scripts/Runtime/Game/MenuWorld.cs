using UnityEngine;

namespace BunnyTrail
{
    /// <summary>The living garden behind the main menu: the rabbit idles on a little paper meadow.</summary>
    public sealed class MenuWorld : MonoBehaviour
    {
        RabbitView _rabbit;
        Transform _stage;
        bool _closet;
        float _nextHop;

        public void Build()
        {
            _stage = new GameObject("Stage").transform;
            _stage.SetParent(transform, false);
            var mound = Res.NewSprite("Mound", Res.Board("9s_70_board_meadow"), _stage, -300);
            mound.drawMode = SpriteDrawMode.Sliced;
            mound.size = new Vector2(4.1f, 1.3f);
            mound.transform.localPosition = new Vector3(0, -0.45f, 0);
            for (int i = 0; i < 4; i++)
            {
                var t = Res.NewSprite("Tile", Res.Board("tile_meadow_" + i), _stage, -200, new Vector3(-1.5f + i, -0.42f, 0));
                t.transform.localScale = new Vector3(1f, 0.85f, 1);
            }
            Res.NewSprite("Bush", Res.Board("deco_meadow_0"), _stage, 110, new Vector3(-1.55f, 0.08f, 0)).transform.localScale = Vector3.one * 0.75f;
            Res.NewSprite("Carrot", Res.Board("carrot"), _stage, 112, new Vector3(1.45f, -0.25f, 0)).transform.localScale = Vector3.one * 0.8f;

            var rgo = new GameObject("MenuRabbit");
            rgo.transform.SetParent(_stage, false);
            _rabbit = rgo.AddComponent<RabbitView>();
            _rabbit.Scale = 1f;
            _rabbit.Build(App.I.Economy.EquippedSprites());
            _rabbit.SetOrder(120);
            _rabbit.transform.localPosition = new Vector3(0.1f, -0.55f, 0);
            _rabbit.IdleSounds = false;
            _stage.localScale = Vector3.one * 1.7f;
            _nextHop = Time.time + 4f;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) Place();
        }

        void Place()
        {
            _stage.localPosition = _closet ? new Vector3(0, 2.6f, 0) : new Vector3(0, -2.0f, 0);
            _stage.localScale = Vector3.one * (_closet ? 1.75f : 1.7f);
        }

        public void SetCloset(bool on)
        {
            _closet = on;
            gameObject.SetActive(true);
            Place();
            _rabbit.ResetPose();
        }

        public void RefreshCosmetics(bool celebrate)
        {
            _rabbit.SetCosmetics(App.I.Economy.EquippedSprites());
            if (celebrate && isActiveAndEnabled)
            {
                Fx.Sparkles(_rabbit.transform.position + new Vector3(0, 1.4f, 0), 12, 1.2f);
                StartCoroutine(_rabbit.Celebrate(1));
                Tw.Delay(1.2f, () => { if (_rabbit) _rabbit.ResetPose(); }, this);
            }
        }

        void Update()
        {
            if (_rabbit == null || _rabbit.Busy) return;
            if (Time.time > _nextHop)
            {
                _nextHop = Time.time + Random.Range(5f, 9f);
                if (!_closet)
                {
                    StartCoroutine(HopAbout());
                }
            }
        }

        System.Collections.IEnumerator HopAbout()
        {
            var start = _rabbit.transform.localPosition;
            var target = new Vector3(Random.Range(-0.6f, 0.8f), start.y, 0);
            yield return _rabbit.HopPath(new[] { (start + target) / 2f, target }, null);
            if (Random.value < 0.4f) yield return _rabbit.Excited();
        }
    }
}
