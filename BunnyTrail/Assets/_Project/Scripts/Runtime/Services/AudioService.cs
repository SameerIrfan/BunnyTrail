using UnityEngine;

namespace BunnyTrail
{
    public sealed class AudioService : MonoBehaviour
    {
        AudioSource _musicA, _musicB;
        AudioSource[] _sfx;
        int _next;
        string _currentMusic;
        SaveService _save;
        bool _ducked;
        float _musicVolume = 0.55f;

        public void Init(SaveService save)
        {
            _save = save;
            _musicA = gameObject.AddComponent<AudioSource>();
            _musicB = gameObject.AddComponent<AudioSource>();
            foreach (var m in new[] { _musicA, _musicB }) { m.loop = true; m.playOnAwake = false; m.volume = 0; }
            _sfx = new AudioSource[10];
            for (int i = 0; i < _sfx.Length; i++)
            {
                _sfx[i] = gameObject.AddComponent<AudioSource>();
                _sfx[i].playOnAwake = false;
            }
        }

        bool MusicOn => _save == null || _save.Data.music;
        bool SfxOn => _save == null || _save.Data.sfx;

        public void PlayMusic(string name)
        {
            if (_currentMusic == name && (_musicA.isPlaying || _musicB.isPlaying)) return;
            _currentMusic = name;
            var clip = Res.Clip(name);
            if (clip == null) return;
            var from = _musicA.isPlaying ? _musicA : _musicB;
            var to = from == _musicA ? _musicB : _musicA;
            to.clip = clip;
            to.volume = 0;
            to.Play();
            float target = MusicOn && !_ducked ? _musicVolume : 0;
            Tw.Value(0, 1, 1.2f, k =>
            {
                to.volume = target * k;
                if (from.isPlaying) from.volume = Mathf.Min(from.volume, target * (1 - k));
            }, Ease.Linear, 0, this).Then(() => { if (from != to) from.Stop(); });
        }

        public void RefreshMusicVolume()
        {
            float target = MusicOn && !_ducked ? _musicVolume : 0;
            foreach (var m in new[] { _musicA, _musicB })
                if (m.isPlaying && m.clip != null && m.clip.name == _currentMusic) m.volume = target;
        }

        /// <summary>Silence everything while a fullscreen ad shows.</summary>
        public void Duck(bool on)
        {
            _ducked = on;
            AudioListener.pause = on;
            RefreshMusicVolume();
        }

        public void Play(string name, float volume = 1f, float pitchJitter = 0.05f, float pitch = 1f)
        {
            if (!SfxOn) return;
            var clip = Res.Clip(name);
            if (clip == null) return;
            var src = _sfx[_next];
            _next = (_next + 1) % _sfx.Length;
            src.pitch = pitch * (1 + Random.Range(-pitchJitter, pitchJitter));
            src.volume = volume;
            src.clip = clip;
            src.Play();
        }
    }

    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static bool _init;
        static int _sdk;

        static void Init()
        {
            if (_init) return;
            _init = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch { _vibrator = null; }
        }

        static void Vibrate(long ms, int amplitude)
        {
            if (!Enabled) return;
            Init();
            if (_vibrator == null) return;
            try
            {
                if (_sdk >= 26)
                {
                    using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                        _vibrator.Call("vibrate", e);
                }
                else _vibrator.Call("vibrate", ms);
            }
            catch { }
        }
#else
        static void Vibrate(long ms, int amplitude) { }
#endif

        public static void Light() => Vibrate(12, 60);
        public static void Medium() => Vibrate(22, 120);
        public static void Success() => Vibrate(40, 160);
    }
}
