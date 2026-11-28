using System.Collections.Generic;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>Cached access to generated art, audio and fonts in Resources.</summary>
    public static class Res
    {
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        static Font _black, _bold, _title;
        static Material _spriteMat;

        public static Sprite Board(string name) => Sprite("Art/Board/" + name);
        public static Sprite UI(string name) => Sprite("Art/UI/" + name);
        public static Sprite Rabbit(string name) => Sprite("Art/Rabbit/" + name);
        public static Sprite Bg(string name) => Sprite("Art/Bg/" + name);

        public static Sprite Sprite(string path)
        {
            if (_sprites.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>(path);
            if (s == null) Debug.LogWarning("[BT] Missing sprite " + path);
            _sprites[path] = s;
            return s;
        }

        public static AudioClip Clip(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning("[BT] Missing audio " + name);
            _clips[name] = c;
            return c;
        }

        public static Font FontBlack => _black ? _black : (_black = Resources.Load<Font>("Fonts/Roboto-Black"));
        public static Font FontBold => _bold ? _bold : (_bold = Resources.Load<Font>("Fonts/Roboto-Bold"));

        public static Font FontTitle
        {
            get
            {
                if (!_title) _title = Resources.Load<Font>("Fonts/BreeSerif-Regular");
                return _title ? _title : FontBlack;
            }
        }

        public static Material SpriteMaterial => _spriteMat ? _spriteMat : (_spriteMat = Resources.Load<Material>("Materials/SpriteUnlit"));

        /// <summary>Create a sprite GameObject with the shared unlit material.</summary>
        public static SpriteRenderer NewSprite(string name, Sprite sprite, Transform parent, int order, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (SpriteMaterial) sr.sharedMaterial = SpriteMaterial;
            return sr;
        }
    }

    public static class Palette
    {
        public static readonly Color Ink = C(43, 59, 45);
        public static readonly Color InkSoft = C(83, 88, 65);
        public static readonly Color Cream = C(255, 247, 228);
        public static readonly Color White = Color.white;
        public static readonly Color Pine = C(31, 64, 48);
        public static readonly Color Terracotta = C(153, 69, 44);
        public static readonly Color Green = C(124, 192, 92);
        public static readonly Color Orange = C(247, 162, 70);
        public static readonly Color Blue = C(104, 172, 226);
        public static readonly Color Pink = C(240, 136, 168);
        public static readonly Color Purple = C(164, 136, 222);
        public static readonly Color Yellow = C(255, 204, 78);
        public static readonly Color Gold = C(255, 206, 64);
        public static readonly Color Leaf = C(106, 174, 82);
        public static readonly Color Carrot = C(246, 138, 52);
        public static readonly Color Wood = C(204, 142, 90);
        public static readonly Color Rock = C(168, 164, 160);
        public static readonly Color Water = C(122, 192, 224);
        public static readonly Color Thorn = C(92, 146, 90);
        public static readonly Color Berry = C(214, 70, 86);

        public static readonly Color[] Channels = { C(255, 196, 64), C(240, 120, 160), C(150, 120, 230) };

        public static Color C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    }
}
