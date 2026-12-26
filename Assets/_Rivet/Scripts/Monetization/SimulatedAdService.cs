// TEST-only ad service. Replace this class with an AdMob or AppLovin MAX adapter.
using System;
using UnityEngine;

namespace ProjectRivet
{
    public sealed class SimulatedAdService : IAdService
    {
        private readonly AdOverlayUI overlay;
        public bool AdsRemoved { get; private set; }
        public bool ChildDirected { get; private set; }
        public bool NonPersonalized => ChildDirected;
        public bool IsShowing { get; private set; }

        public SimulatedAdService(AdOverlayUI overlayUi)
        {
            overlay = overlayUi;
        }

        public void ConfigurePrivacy(bool childDirected, bool adsRemoved)
        {
            ChildDirected = childDirected;
            AdsRemoved = adsRemoved;
            Debug.Log("Rivet ads privacy: childDirected=" + childDirected + " npa=" + NonPersonalized +
                      " adsRemoved=" + adsRemoved);
        }

        public void SetAdsRemoved(bool removed)
        {
            AdsRemoved = removed;
            SaveData.SetAdsRemoved(removed);
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (AdsRemoved)
            {
                onClosed?.Invoke();
                return;
            }
            IsShowing = true;
            overlay.ShowInterstitial(() =>
            {
                IsShowing = false;
                onClosed?.Invoke();
            });
        }

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onComplete)
        {
            IsShowing = true;
            overlay.ShowRewarded(placement, ChildDirected, success =>
            {
                IsShowing = false;
                onComplete?.Invoke(success);
            });
        }
    }
}
