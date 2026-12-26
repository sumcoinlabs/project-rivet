// Drop-in AdMob sequencing config. Real Google Mobile Ads SDK calls replace the simulated hooks later.
using System;
using UnityEngine;

namespace ProjectRivet
{
    public static class AdMobSequencingConfig
    {
        public const string PublisherId = "pub-9986489117511055";

        // Fill these from the AdMob console when the SDK is added.
        public const string AndroidAppId = "";
        public const string IosAppId = "";
        public const string AndroidInterstitialUnitId = "";
        public const string IosInterstitialUnitId = "";
        public const string AndroidRewardedUnitId = "";
        public const string IosRewardedUnitId = "";

        public static int levelsBetweenInterstitials = 2;
        public static bool rewardedReviveEnabled = true;
        public static bool NoAdsPurchased => SaveData.AdsRemoved;
    }

    public static class AdSequencer
    {
        private static int clearsSinceInterstitial;

        // Call when a level is completed. Returns true if an interstitial was shown.
        public static bool ShowInterstitialIfDue()
        {
            clearsSinceInterstitial++;
            if (AdMobSequencingConfig.NoAdsPurchased) return false;
            if (clearsSinceInterstitial < Mathf.Max(1, AdMobSequencingConfig.levelsBetweenInterstitials)) return false;
            clearsSinceInterstitial = 0;
            Debug.Log("AdSequencer: interstitial due (simulated until AdMob SDK is linked)");
            return true;
        }

        public static void ShowRewarded(Action onReward)
        {
            Debug.Log("AdSequencer: rewarded requested (simulated grant until AdMob SDK is linked)");
            onReward?.Invoke();
        }
    }
}
