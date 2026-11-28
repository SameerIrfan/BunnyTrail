using System.Collections.Generic;

namespace BunnyTrail
{
    /// <summary>
    /// AdMob configuration. ⚠ Before publishing, create the app + 2 ad units in AdMob and paste the real IDs
    /// into the PRODUCTION constants below, then set UseProductionIds = true (see docs/RELEASE.md).
    /// The App ID itself is set in ProjectSetup.AdMobAppId (it goes into the Android manifest).
    /// </summary>
    public static class AdConfig
    {
        /// <summary>false = Google's official test ads (safe for development & device testing).</summary>
        public const bool UseProductionIds = false;

        // Google's public test ad units (https://developers.google.com/admob/android/test-ads)
        const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
        const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";

        // TODO(owner): replace with your AdMob ad unit IDs.
        const string ProdRewarded = "ca-app-pub-XXXXXXXXXXXXXXXX/RRRRRRRRRR";
        const string ProdInterstitial = "ca-app-pub-XXXXXXXXXXXXXXXX/IIIIIIIIII";

        public static string RewardedUnit => UseProductionIds ? ProdRewarded : TestRewarded;
        public static string InterstitialUnit => UseProductionIds ? ProdInterstitial : TestInterstitial;

        /// <summary>WORKFLOW D3: general audience (13+), ads limited to G rating, not child-directed.</summary>
        public const bool ChildDirected = false;

        /// <summary>In development builds, pretend the device is in the EEA so the consent form can be tested.</summary>
        public const bool ForceEeaInDevelopmentBuilds = true;

        /// <summary>Hashed device IDs printed in logcat by the SDK (add your phone to always get test ads).</summary>
        public static readonly List<string> TestDeviceIds = new List<string>();
    }
}
