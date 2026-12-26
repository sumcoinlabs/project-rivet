# Flap N Charge — Monetization

This project ships a **TEST** ad stack only. No AdMob, AppLovin, or other network SDK is imported. Overlays are labeled `TEST INTERSTITIAL AD` and `TEST REWARDED AD`.

## Architecture

```
GameManager
  └── IAdService
        └── SimulatedAdService  →  AdOverlayUI
```

- `Assets/_Rivet/Scripts/Monetization/IAdService.cs` — contract
- `Assets/_Rivet/Scripts/Monetization/SimulatedAdService.cs` — countdown TEST overlays
- `Assets/_Rivet/Scripts/UI/AdOverlayUI.cs` — modal UI

`GameManager.Boot()` constructs:

```csharp
ads = new SimulatedAdService(ui.Ads);
ads.ConfigurePrivacy(SaveData.NonPersonalizedAds, SaveData.AdsRemoved);
```

## Placements

| Placement | When | Reward |
| --- | --- | --- |
| Interstitial | Every 2 completed levels, unless Remove Ads | none |
| `ExtraWingCharge` | Stuck? menu | refill battery + Super-Flap |
| `SkipLevel` | After 2+ attempts or fail | unlock next, load next |
| `TrajectoryHint` | Stuck? menu | show launch arc hint |
| `UnlockCar` | Garage | unlock Aero GT or Apex Wedge |

Garage also has a **TEST REMOVE ADS** toggle stored in `PlayerPrefs` (`RivetAdsRemoved`).

## Privacy / age

First launch requires:

1. **I agree to the Terms of Service & Privacy Policy** (required to Continue)
2. **I am 16 or older** (pre-checked; the player may uncheck it)

Stored as `RivetTermsAccepted` and `RivetAge16OrOlder`.

If the age box stays checked, ads run in standard mode. If it is unchecked, the choice is recorded and ads run non-personalized. There is no separate under-13 or parental-consent path.

`IAdService.ConfigurePrivacy(nonPersonalized, adsRemoved)` sets:

- `NonPersonalized` (`true` when **I am 16 or older** is unchecked)

A production adapter must forward that flag to the network:

- AdMob: `npa=1` extras when non-personalized.
- AppLovin MAX: privacy / non-personalized flags as required by current MAX docs.

## How to swap in AdMob

1. Import the official Google Mobile Ads Unity plugin (check license).
2. Add a new class, e.g. `AdMobAdService : IAdService`.
3. In `Initialize`:
   - apply the non-personalized flag from `ConfigurePrivacy`
   - load interstitial + rewarded units (use Google **test** unit IDs until release)
4. `ShowInterstitial` → `InterstitialAd.Show()`, invoke `onClosed` on dismiss/fail.
5. `ShowRewarded` → grant only if the user earned the reward callback; otherwise `onComplete(false)`.
6. Change **one line** in `GameManager.Boot()`:

```csharp
ads = new AdMobAdService(/* ids */);
```

Keep `SimulatedAdService` for Editor play mode if the native SDK is unavailable.

## How to swap in AppLovin MAX

1. Import the MAX Unity plugin and mediate networks you actually use.
2. Implement `MaxAdService : IAdService`.
3. `MaxSdk.InitializeSdk()` after privacy flags.
4. Map interstitial / rewarded callbacks to `onClosed` / `onComplete`.
5. Point `GameManager.Boot()` at `MaxAdService`.

## What this repo will not do

- No live ad unit IDs
- No store builds (`.apk`, `.aab`, `.ipa`)
- No hidden ads; every simulated unit is labeled TEST
