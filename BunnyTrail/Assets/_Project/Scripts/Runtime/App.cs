using System;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>Composition root: creates services, camera, UI and drives navigation.</summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public SaveService Save { get; private set; }
        public Economy Economy { get; private set; }
        public Rewards Rewards { get; private set; }
        public Progress Progress { get; private set; }
        public AudioService Audio { get; private set; }
        public AdsManager Ads { get; private set; }
        public IapManager Iap { get; private set; }
        public UIRoot UI { get; private set; }
        public CameraRig Cam { get; private set; }
        public GameController Game { get; private set; }
        public MenuWorld Menu { get; private set; }

        void Awake()
        {
            if (I != null) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            MainThread.Init();

            Save = new SaveService();
            Save.Load();
            Haptics.Enabled = Save.Data.haptics;
            Economy = new Economy(Save);
            Rewards = new Rewards(Save, Economy);
            Progress = new Progress(Save);

            var camGo = new GameObject("Camera");
            Cam = camGo.AddComponent<CameraRig>();
            Cam.Init();

            Audio = new GameObject("Audio").AddComponent<AudioService>();
            Audio.Init(Save);

            UI = new GameObject("UI").AddComponent<UIRoot>();
            UI.Init();

            Ads = new AdsManager(CreateAdService(), Save, Audio);
            Iap = new IapManager(CreateIapService(), Save, Economy);

            Game = new GameObject("Game").AddComponent<GameController>();
            Menu = new GameObject("MenuWorld").AddComponent<MenuWorld>();
            Menu.Build();
        }

        static IAdService CreateAdService()
        {
#if BT_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
            return new AdMobAdService();
#else
            return new FakeAdService();
#endif
        }

        static IIapService CreateIapService()
        {
#if BT_IAP && UNITY_ANDROID && !UNITY_EDITOR
            return new UnityIapService();
#else
            return new FakeIapService();
#endif
        }

        void Start()
        {
            GoToMenu(false);
            Iap.Initialize();
            // Consent must be gathered before any ad request (UMP inside the AdMob service).
            Ads.Initialize(() => Debug.Log("[BT] Ads ready"));
            if (AutoShot.Requested) gameObject.AddComponent<AutoShot>();
        }

        // ------------------------------------------------------------------ navigation

        public void GoToMenu(bool fade = true)
        {
            void Do()
            {
                Game.Hide();
                Menu.Show(true);
                Cam.SetTheme("menu");
                Cam.FitMenu();
                Audio.PlayMusic("music_menu");
                UI.Show<MainMenuScreen>();
            }
            if (fade) UI.Fade(Do); else Do();
        }

        public void GoToWorlds()
        {
            UI.Fade(() =>
            {
                Game.Hide();
                Menu.Show(false);
                Cam.SetTheme("meadow");
                Cam.FitMenu();
                Audio.PlayMusic("music_menu");
                UI.Show<WorldSelectScreen>();
            });
        }

        public void GoToLevelSelect(WorldInfo w)
        {
            if (w == null) { GoToWorlds(); return; }
            UI.Fade(() =>
            {
                Game.Hide();
                Menu.Show(false);
                Cam.SetTheme(w.Theme);
                Cam.FitMenu();
                Audio.PlayMusic(w.Music);
                UI.GetScreen<LevelSelectScreen>().SetWorld(w);
                UI.Show<LevelSelectScreen>();
            });
        }

        public void PlayLevel(LevelEntry e)
        {
            if (e == null) return;
            UI.CloseAllPopups();
            UI.Fade(() =>
            {
                Menu.Show(false);
                Game.StartLevel(e);
                UI.Show<GameScreen>();
            });
        }

        /// <summary>Natural break between levels: the only place interstitials may appear.</summary>
        public void AfterLevelBreak(Action then)
        {
            if (Rewards.ChestReady)
            {
                var chest = UI.Popup<ChestPopup>("Bonus Chest!", new Vector2(880, 1000));
                chest.OnClosed += () => Ads.MaybeShowInterstitial(then);
                return;
            }
            Ads.MaybeShowInterstitial(then);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save?.Save();
        }

        void OnApplicationQuit() => Save?.Save();
    }
}
