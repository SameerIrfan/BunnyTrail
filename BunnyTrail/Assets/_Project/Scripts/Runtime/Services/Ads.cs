using System;
using UnityEngine;

namespace BunnyTrail
{
    public static class Placements
    {
        public const string Hint = "rv_hint";
        public const string VictoryBonus = "rv_victory_bonus";
        public const string Undo = "rv_undo";
        public const string FreeCoins = "rv_free_coins";
        public const string DailyDouble = "rv_daily_double";
        public const string Spin = "rv_spin";
        public const string PassCarrots = "rv_pass_carrots";
        public const string Chest = "rv_chest";
        public const string Skip = "rv_skip";
        public const string Interstitial = "int_level_break";
        public static readonly string[] Rewarded = { Hint, VictoryBonus, Undo, FreeCoins, DailyDouble };
    }

    /// <summary>Platform ad backend (AdMob on device, a fake in the editor / desktop builds).</summary>
    public interface IAdService
    {
        void Initialize(Action onReady);
        bool CanRequestAds { get; }
        bool IsRewardedReady(string placement);
        void ShowRewarded(string placement, Action<bool> onDone);
        bool IsInterstitialReady { get; }
        void ShowInterstitial(Action onClosed);
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions(Action onDone);
    }

    /// <summary>Interstitial frequency rules (WORKFLOW D9). Pure logic for testing.</summary>
    public static class InterstitialPolicy
    {
        public const int EveryNLevels = 4;
        public const int MinTotalCompleted = 8;
        public const long MinSecondsBetween = 120;
        public const long MinSecondsAfterRewarded = 90;
        public const float FirstSessionGraceSeconds = 180;

        public static bool ShouldShow(SaveData d, long nowUtc, float sessionSeconds)
        {
            if (d.removeAds) return false;
            if (d.passGoldenSeason >= 0 && d.passGoldenSeason == d.passSeason) return false; // Golden Pass: no interstitials
            if (d.totalCompleted < MinTotalCompleted) return false;
            if (d.completedSinceInterstitial < EveryNLevels) return false;
            if (nowUtc - d.lastInterstitialUtc < MinSecondsBetween) return false;
            if (nowUtc - d.lastRewardedUtc < MinSecondsAfterRewarded) return false;
            if (d.sessions <= 1 && sessionSeconds < FirstSessionGraceSeconds) return false;
            return true;
        }
    }

    /// <summary>Game-facing ads API: rewards, policy, audio ducking. Keeps ad logic out of puzzle code.</summary>
    public sealed class AdsManager
    {
        readonly IAdService _svc;
        readonly SaveService _save;
        readonly AudioService _audio;
        bool _showing;

        public AdsManager(IAdService svc, SaveService save, AudioService audio)
        {
            _svc = svc;
            _save = save;
            _audio = audio;
        }

        public IAdService Service => _svc;
        public bool PrivacyOptionsRequired => _svc.PrivacyOptionsRequired;
        public void ShowPrivacyOptions(Action done) => _svc.ShowPrivacyOptions(done);

        public void Initialize(Action onReady) => _svc.Initialize(onReady);

        public bool RewardedReady(string placement) => !_showing && _svc.IsRewardedReady(placement);

        /// <summary>Show a rewarded video. <paramref name="onReward"/> runs only if the user earned the reward.</summary>
        public void ShowRewarded(string placement, Action onReward, Action onNoReward = null)
        {
            if (!RewardedReady(placement))
            {
                App.I?.UI.Toast("No video available right now. Please try again soon!");
                onNoReward?.Invoke();
                return;
            }
            _showing = true;
            _audio?.Duck(true);
            Analytics.Log("ad_rewarded_show", placement);
            _svc.ShowRewarded(placement, earned =>
            {
                _showing = false;
                _audio?.Duck(false);
                _save.Data.lastRewardedUtc = Clock.UtcSeconds;
                _save.Save();
                if (earned)
                {
                    Analytics.Log("ad_rewarded_complete", placement);
                    App.I?.Rewards?.OnRewardedVideo();
                    onReward?.Invoke();
                }
                else
                {
                    App.I?.UI.Toast("Watch the whole video to get the reward.");
                    onNoReward?.Invoke();
                }
            });
        }

        public void OnLevelCompleted()
        {
            _save.Data.completedSinceInterstitial++;
            _save.Save();
        }

        /// <summary>At a natural break (after the victory screen). Always calls <paramref name="then"/>.</summary>
        public void MaybeShowInterstitial(Action then)
        {
            var d = _save.Data;
            if (_showing || !InterstitialPolicy.ShouldShow(d, Clock.UtcSeconds, Time.realtimeSinceStartup) || !_svc.IsInterstitialReady)
            {
                then?.Invoke();
                return;
            }
            _showing = true;
            _audio?.Duck(true);
            Analytics.Log("ad_interstitial_show", "");
            _svc.ShowInterstitial(() =>
            {
                _showing = false;
                _audio?.Duck(false);
                d.completedSinceInterstitial = 0;
                d.lastInterstitialUtc = Clock.UtcSeconds;
                _save.Save();
                then?.Invoke();
            });
        }
    }

    /// <summary>Editor / desktop stand-in that shows a fake "video" overlay. Lets us test reward logic anywhere.</summary>
    public sealed class FakeAdService : IAdService
    {
        public bool CanRequestAds => true;
        public bool PrivacyOptionsRequired => false;
        public bool IsInterstitialReady => true;

        public void Initialize(Action onReady) => onReady?.Invoke();
        public bool IsRewardedReady(string placement) => true;

        public void ShowRewarded(string placement, Action<bool> onDone)
        {
            if (AutoComplete) { onDone(true); return; }
            FakeAdOverlay.Show("Rewarded video (test)\n" + placement, true, onDone);
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (AutoComplete) { onClosed(); return; }
            FakeAdOverlay.Show("Interstitial ad (test)", false, _ => onClosed());
        }

        public void ShowPrivacyOptions(Action onDone) => onDone?.Invoke();

        public static bool AutoComplete;
    }

    public static class Analytics
    {
        public static void Log(string evt, string param)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[BT][analytics] " + evt + " " + param);
#endif
        }
    }
}
