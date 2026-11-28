#if BT_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace BunnyTrail
{
    /// <summary>
    /// Google AdMob backend: UMP consent first, then SDK init, then one preloaded rewarded and one interstitial
    /// ad that are reloaded after each show (with back-off on failures). All callbacks are marshalled to the main thread.
    /// </summary>
    public sealed class AdMobAdService : IAdService
    {
        RewardedAd _rewarded;
        InterstitialAd _interstitial;
        bool _rewardedLoading, _interstitialLoading;
        bool _initStarted, _initialized;
        float _rewardedBackoff = 4f, _interstitialBackoff = 8f;
        Action _onReady;

        public bool CanRequestAds => ConsentInformation.CanRequestAds();

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void Initialize(Action onReady)
        {
            _onReady = onReady;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = AdConfig.ChildDirected };
            if (Debug.isDebugBuild && AdConfig.ForceEeaInDevelopmentBuilds)
            {
                request.ConsentDebugSettings = new ConsentDebugSettings
                {
                    DebugGeography = DebugGeography.EEA,
                    TestDeviceHashedIds = AdConfig.TestDeviceIds,
                };
            }

            // Consent obtained in a previous session: ads can start right away.
            if (ConsentInformation.CanRequestAds()) StartSdk();

            ConsentInformation.Update(request, updateError =>
            {
                MainThread.Post(() =>
                {
                    if (updateError != null) Debug.LogWarning("[BT] Consent update failed: " + updateError.Message);
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        MainThread.Post(() =>
                        {
                            if (formError != null) Debug.LogWarning("[BT] Consent form: " + formError.Message);
                            if (ConsentInformation.CanRequestAds()) StartSdk();
                        });
                    });
                });
            });
        }

        void StartSdk()
        {
            if (_initStarted) return;
            _initStarted = true;
            var config = new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.G,
                TagForChildDirectedTreatment = AdConfig.ChildDirected ? TagForChildDirectedTreatment.True : TagForChildDirectedTreatment.Unspecified,
                TestDeviceIds = AdConfig.TestDeviceIds,
            };
            MobileAds.SetRequestConfiguration(config);
            MobileAds.Initialize(status =>
            {
                MainThread.Post(() =>
                {
                    _initialized = true;
                    LoadRewarded();
                    LoadInterstitial();
                    _onReady?.Invoke();
                });
            });
        }

        // ------------------------------------------------------------------ rewarded

        void LoadRewarded()
        {
            if (!_initialized || _rewardedLoading || _rewarded != null) return;
            _rewardedLoading = true;
            RewardedAd.Load(AdConfig.RewardedUnit, new AdRequest(), (ad, error) =>
            {
                MainThread.Post(() =>
                {
                    _rewardedLoading = false;
                    if (error != null || ad == null)
                    {
                        Debug.Log("[BT] Rewarded load failed: " + error?.GetMessage());
                        float wait = _rewardedBackoff;
                        _rewardedBackoff = Mathf.Min(_rewardedBackoff * 2f, 120f);
                        Tw.Delay(wait, LoadRewarded);
                        return;
                    }
                    _rewardedBackoff = 4f;
                    _rewarded = ad;
                });
            });
        }

        public bool IsRewardedReady(string placement) => _rewarded != null && _rewarded.CanShowAd();

        public void ShowRewarded(string placement, Action<bool> onDone)
        {
            var ad = _rewarded;
            if (ad == null || !ad.CanShowAd()) { onDone?.Invoke(false); LoadRewarded(); return; }
            _rewarded = null;
            bool earned = false, finished = false;
            void Finish(bool ok)
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onDone?.Invoke(ok);
                LoadRewarded();
            }
            ad.OnAdFullScreenContentClosed += () => MainThread.Post(() => Finish(earned));
            ad.OnAdFullScreenContentFailed += e => MainThread.Post(() =>
            {
                Debug.LogWarning("[BT] Rewarded show failed: " + e?.GetMessage());
                Finish(false);
            });
            ad.Show(reward => { earned = true; });
        }

        // ------------------------------------------------------------------ interstitial

        void LoadInterstitial()
        {
            if (!_initialized || _interstitialLoading || _interstitial != null) return;
            _interstitialLoading = true;
            InterstitialAd.Load(AdConfig.InterstitialUnit, new AdRequest(), (ad, error) =>
            {
                MainThread.Post(() =>
                {
                    _interstitialLoading = false;
                    if (error != null || ad == null)
                    {
                        float wait = _interstitialBackoff;
                        _interstitialBackoff = Mathf.Min(_interstitialBackoff * 2f, 240f);
                        Tw.Delay(wait, LoadInterstitial);
                        return;
                    }
                    _interstitialBackoff = 8f;
                    _interstitial = ad;
                });
            });
        }

        public bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        public void ShowInterstitial(Action onClosed)
        {
            var ad = _interstitial;
            if (ad == null || !ad.CanShowAd()) { onClosed?.Invoke(); LoadInterstitial(); return; }
            _interstitial = null;
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onClosed?.Invoke();
                LoadInterstitial();
            }
            ad.OnAdFullScreenContentClosed += () => MainThread.Post(Finish);
            ad.OnAdFullScreenContentFailed += e => MainThread.Post(Finish);
            ad.Show();
        }

        // ------------------------------------------------------------------ privacy

        public void ShowPrivacyOptions(Action onDone)
        {
            ConsentForm.ShowPrivacyOptionsForm(err =>
            {
                MainThread.Post(() =>
                {
                    if (err != null) Debug.LogWarning("[BT] Privacy options: " + err.Message);
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    onDone?.Invoke();
                });
            });
        }
    }
}
#endif
