// Ad abstraction so SimulatedAdService can later be swapped for AdMob / AppLovin MAX.
using System;

namespace ProjectRivet
{
    public enum RewardedPlacement
    {
        ExtraWingCharge,
        SkipLevel,
        TrajectoryHint,
        UnlockCar
    }

    public interface IAdService
    {
        bool AdsRemoved { get; }
        bool ChildDirected { get; }
        bool NonPersonalized { get; }
        void ConfigurePrivacy(bool childDirected, bool adsRemoved);
        void SetAdsRemoved(bool removed);
        void ShowInterstitial(Action onClosed);
        void ShowRewarded(RewardedPlacement placement, Action<bool> onComplete);
        bool IsShowing { get; }
    }
}
