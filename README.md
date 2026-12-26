# Flap N Charge (Project Rivet)

Unity **6.3 LTS** (`6000.3.7f1`) URP physics puzzler. Original IP — no Tesla logos, wordmarks, or “Supercharger” branding.

**Status:** Editor-playable overhaul. Open `Assets/_Rivet/Scenes/FirstFlight.unity` and press Play. Do **not** expect store builds from this repo; `.apk` / `.aab` / `.ipa` are intentionally not produced here.

## Play

1. Open this folder in Unity Hub with **6000.3.7f1**.
2. Open `Assets/_Rivet/Scenes/FirstFlight.unity`.
3. Press **Play**. The scene still hosts `ProjectRivet.FirstFlightGame`, which boots the modular game.
4. First launch shows the Terms checkbox and a pre-checked **I am 16 or older** box. Continue needs only the Terms agreement.

### Controls

| Action | Desktop | Mobile |
| --- | --- | --- |
| Drive / steer | Left / Right arrows | On-screen motion after landing |
| Aim hop | Up / Down arrows | Drag |
| Flap | Space or tap, on the pad or in the air | Tap |
| Fling | Drag back and release | Drag back and release |
| Steer | A/D or Left/Right arrows | Drag aim |
| Retry | R | HUD Retry |
| Pause | Esc | HUD Pause |

Wing Battery is generous, recharges passively, and instantly refills on platforms, checkpoints, and charge orbs. Longer courses include Mini-Charger checkpoints that respawn the car.

## Cars (original designs)

1. **Model Gull** — pearl SUV, starter.
2. **Aero GT** — red fastback, faster launch. Unlock with coins or a labeled **TEST REWARDED AD**.
3. **Apex Wedge** — brushed-steel truck, heavier bounce and extra battery. Same unlock paths.

The goal stall is an original red-and-white **HYPERCHARGER / FAST CHARGE** cabinet.

## Ten courses

Parking Deck, Relay Run, Spring Circuit, Conveyor Wash, Switchback Plaza, Fan Tunnel, Seesaw Overpass, Bumper Pinball, Lift Tower, Grand Hypercharger.

Each course mixes switches, plates, conveyors, springs, bumpers, seesaws, fans, elevators, breakables, coins, and a 3-star rating saved in `PlayerPrefs`.

## Architecture

`FirstFlightGame` is a thin bootstrapper so the existing scene GUID stays valid.

- `Scripts/Core/` — `GameManager`, `SaveData`, `LevelDefinition`, `LevelCatalog`
- `Scripts/Gameplay/` — `WingoController`, `LevelBuilder`, `Obstacles`, `SwitchesAndGates`
- `Scripts/Audio/RivetAudio` — procedural SFX, no external clips
- `Scripts/UI/` — uGUI canvas, age/terms gate, TEST ad overlays
- `Scripts/Monetization/` — `IAdService` + `SimulatedAdService`
- `Scripts/Art/CarVisualBuilder` — layered EV sprites, wheels, LED glow, articulated falcon doors
- `Resources/RivetArt/` — original generated PNG sprites

Input uses the **Unity Input System** only (`activeInputHandler = 1`). UI uses `InputSystemUIInputModule`.

## Ads

See [MONETIZATION.md](MONETIZATION.md) for `IAdService` swap points (AdMob / AppLovin MAX). Overlays are labeled **TEST**.

## Mac editor checks

- Confirm Console has no missing-script warnings on `FirstFlight.unity`.
- Menu: **Project Rivet → Reimport Flap N Charge Art**.
- Optional batch: `ProjectRivet.Editor.RivetArtImporter.ReimportAll` then `ProjectRivet.Editor.Sprint2Verifier.Verify`.
- Play through the age gate, Parking Deck, a flap, a switch, and the hypercharger dock.
- Toggle portrait vs landscape Game view and confirm the uGUI scaler.

## Art / audio

All sprites in this overhaul were generated for Project Rivet. Sound effects are synthesized at runtime by `RivetAudio`.
