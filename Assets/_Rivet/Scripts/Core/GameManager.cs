// Session director: menus, levels, scoring, camera, ads, and fail/win flow.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRivet
{
    public sealed class GameManager : MonoBehaviour
    {
        public const int SolidLayer = 8;
        public static GameManager Instance { get; private set; }

        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private readonly HashSet<int> activeSwitches = new HashSet<int>();
        private readonly Dictionary<int, bool> links = new Dictionary<int, bool>();

        private Camera sceneCamera;
        private float cameraShakeTimer;
        private float cameraShakeStrength;

        public void ShakeCamera(float strength)
        {
            cameraShakeStrength = strength;
            cameraShakeTimer = 0.18f;
        }
        private RivetUI ui;
        private RivetAudio audioSys;
        private IAdService ads;
        private LevelBuilder builder;
        private LevelRuntime runtime;
        private LevelDefinition level;
        private int levelIndex;
        private int coins;
        private int sessionClears;
        private float noticeUntil;
        private float runStarted;
        private bool won;
        private bool failed;
        private bool paused;
        private bool playing;
        private bool hintVisible;
        private int lastStars;
        private int lastRunCoins;
        private float missionUntil;

        public bool IsActive => playing && !failed && !won && !paused && (ads == null || !ads.IsShowing);
        public bool IsWon => won;
        public WingoController Car => runtime != null ? runtime.Car : null;
        public int CurrentLevelIndex => levelIndex;
        public bool IsFailed => failed;
        private float failedAt = -10f;

        public static GameManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Flap N Charge Director");
            Instance = go.AddComponent<GameManager>();
            Instance.Boot();
            return Instance;
        }

        private void Boot()
        {
            SaveData.Load();
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60f;
            Time.timeScale = 1f;
            ConfigureCamera();
            audioSys = gameObject.AddComponent<RivetAudio>();
            audioSys.Boot();
            ui = gameObject.AddComponent<RivetUI>();
            ui.Boot(this);
            ads = new SimulatedAdService(ui.Ads);
            ads.ConfigurePrivacy(SaveData.NonPersonalizedAds, SaveData.AdsRemoved);
            builder = new LevelBuilder(this, Artwork, runtimeMaterials);
            SpawnMenuBackdrop();
            if (!SaveData.TermsAccepted) ui.ShowGate(true);
            else ui.ShowMenu();
        }

        public void OnPrivacyReady()
        {
            ads.ConfigurePrivacy(SaveData.NonPersonalizedAds, SaveData.AdsRemoved);
        }

        private void ConfigureCamera()
        {
            sceneCamera = Camera.main;
            if (sceneCamera == null)
            {
                GameObject cam = new GameObject("Main Camera");
                cam.tag = "MainCamera";
                sceneCamera = cam.AddComponent<Camera>();
            }
            if (sceneCamera.GetComponent<AudioListener>() == null)
                sceneCamera.gameObject.AddComponent<AudioListener>();
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = new Color(0.55f, 0.82f, 0.96f);
            sceneCamera.orthographic = true;
            sceneCamera.transform.rotation = Quaternion.identity;
            FitCamera();
        }

        private void FitCamera()
        {
            if (sceneCamera == null) return;
            float aspect = Mathf.Max(0.1f, (float)Screen.width / Mathf.Max(1, Screen.height));
            // Tighter framing across mobile portrait, mobile landscape, and desktop/WebGL (~25% bigger car & road).
            float size;
            if (aspect < 1.0f)
            {
                // Portrait: target ~11.5 visible world units across (width = 2 * size * aspect).
                size = Mathf.Clamp(5.75f / aspect, 6.0f, 10.5f);
            }
            else
            {
                // Landscape: ~25% tighter orthographic size with reduced lower clamps.
                size = aspect >= 1.9f
                    ? Mathf.Clamp(6.8f / aspect * 1.25f * 0.75f, 3.0f, 3.6f)
                    : Mathf.Max(3.2f, 6.8f / aspect * 0.75f);
            }
            sceneCamera.orthographicSize = size;
        }

        public Sprite GetArt(string name) => Artwork(name);

        private Sprite Artwork(string name)
        {
            if (spriteCache.TryGetValue(name, out Sprite existing) && existing != null) return existing;
            Sprite sprite = Resources.Load<Sprite>("RivetArt/" + name);
            if (sprite == null)
                Debug.LogWarning("Project Rivet sprite missing: " + name);
            spriteCache[name] = sprite;
            return sprite;
        }

        private GameObject menuBackdrop;

        private void SpawnMenuBackdrop()
        {
            if (menuBackdrop != null) return;
            menuBackdrop = new GameObject("Menu backdrop");
            menuBackdrop.transform.position = new Vector3(0f, 0.2f, 2.4f);
            SpriteRenderer sr = menuBackdrop.AddComponent<SpriteRenderer>();
            sr.sprite = Artwork("backdrop_day");
            sr.sortingOrder = -100;
            if (sr.sprite != null)
            {
                Vector2 size = sr.sprite.bounds.size;
                menuBackdrop.transform.localScale = new Vector3(18.5f / Mathf.Max(0.001f, size.x),
                    10.4f / Mathf.Max(0.001f, size.y), 1f);
            }
        }

        public void StartLevel(int index)
        {
            if (index > SaveData.UnlockedLevel) return;
            LoadLevel(index);
        }

        public void RetryLevel()
        {
            LoadLevel(levelIndex);
        }

        public void NextLevel()
        {
            int next = Mathf.Min(levelIndex + 1, SaveData.LevelCount - 1);
            LoadLevel(next);
        }

        public void ReturnToMenu()
        {
            playing = false;
            paused = false;
            Time.timeScale = 1f;
            ClearRuntime();
            if (menuBackdrop != null) menuBackdrop.SetActive(true);
            ui.ShowMenu();
        }

        private void LoadLevel(int next)
        {
            ClearRuntime();
            Time.timeScale = 1f;
            paused = false;
            won = false;
            failed = false;
            playing = true;
            hintVisible = false;
            coins = 0;
            activeSwitches.Clear();
            links.Clear();
            levelIndex = Mathf.Clamp(next, 0, SaveData.LevelCount - 1);
            level = LevelCatalog.Get(levelIndex);
            SaveData.AddAttempt(levelIndex);
            if (menuBackdrop != null) menuBackdrop.SetActive(false);
            runtime = builder.Build(level, sceneCamera);
            runStarted = Time.time;
            FitCamera();
            ui.ShowHud();
            if (levelIndex == 0) ui.ShowLevel1Tutorial();
            ui.ShowMissionCallout(true);
            ui.ShowControlOverlay(true);
            missionUntil = Time.unscaledTime + 1.15f;
            RefreshHud();
            SnapCameraToCar();
        }

        // Retry / reload must put the camera straight back on the car (no lerp from the crash site).
        private void SnapCameraToCar()
        {
            if (sceneCamera == null || runtime == null || runtime.Car == null || level == null) return;
            FitCamera();
            Vector3 p = runtime.Car.transform.position;
            float halfH = sceneCamera.orthographicSize;
            float halfW = halfH * sceneCamera.aspect;
            float x = Mathf.Clamp(p.x + 1.2f, level.CamMin.x + halfW * 0.15f, level.CamMax.x - halfW * 0.15f);
            float y = Mathf.Clamp(p.y + 0.4f, level.CamMin.y + halfH * 0.35f, level.CamMax.y - halfH * 0.2f);
            sceneCamera.transform.position = new Vector3(x, y, -20f);
        }

        public void NotifyPlayerMoved()
        {
            ui?.ShowControlOverlay(false);
        }

        public void NotifyPointerUsed()
        {
            ui?.ShowControlOverlay(false);
        }

        public void ActivateCheckpoint(Vector3 at)
        {
            Notice("CHECKPOINT  •  BATTERY 100%", 1.4f);
            JuiceFx.FloatText(at + Vector3.up * 0.8f, "CHECKPOINT", new Color(0.2f, 0.85f, 0.45f));
            JuiceFx.Sparkle(at + Vector3.up * 0.8f);
            JuiceFx.Burst(at + Vector3.up * 0.8f, new Color(0.2f, 0.85f, 0.45f), 15);
            JuiceFx.Burst(at + Vector3.up * 0.8f, Color.white, 10);
            ShakeCamera(0.1f);
        }

        public void CollectOrb(GameObject orb)
        {
            if (orb != null) orb.SetActive(false);
            Notice("CHARGE ORB  •  +25% POWER", 0.7f);
            if (orb != null) JuiceFx.FloatText(orb.transform.position + Vector3.up * 0.5f, "+CHARGE", new Color(1f, 0.78f, 0.15f));
            if (orb != null) JuiceFx.Sparkle(orb.transform.position);
            if (orb != null) JuiceFx.Burst(orb.transform.position, new Color(1f, 0.78f, 0.15f), 12);
        }

        private void ClearRuntime()
        {
            if (runtime == null) return;
            foreach (GameObject go in runtime.Objects)
                if (go != null) Destroy(go);
            runtime = null;
        }

        public float TouchSteer { get; private set; }
        private bool boostRequested;
        private LineRenderer aimGlow;

        public void RegisterAimGlow(LineRenderer glow) => aimGlow = glow;
        public void FlashBatteryEmpty() => ui?.FlashBatteryEmpty();
        public void SetTouchSteer(float dir) => TouchSteer = Mathf.Clamp(dir, -1f, 1f);
        public void RequestBoost() => boostRequested = true;
        private bool flapRequested;
        public void RequestFlap() => flapRequested = true;
        public bool ConsumeFlapRequest()
        {
            bool v = flapRequested;
            flapRequested = false;
            return v;
        }
        public bool ConsumeBoostRequest()
        {
            bool v = boostRequested;
            boostRequested = false;
            return v;
        }

        public void Aim(Vector3 position, Vector2 velocity, bool visible, bool dragging = false)
        {
            if (runtime == null || runtime.Aim == null) return;
            runtime.Aim.enabled = (visible || hintVisible) && IsActive;
            if (aimGlow != null) aimGlow.enabled = runtime.Aim.enabled;
            if (!runtime.Aim.enabled) return;
            runtime.Aim.widthMultiplier = dragging ? 0.14f : 0.09f;
            if (aimGlow != null) aimGlow.widthMultiplier = dragging ? 0.32f : 0.22f;
            for (int i = 0; i < runtime.Aim.positionCount; i++)
            {
                float t = i * 0.052f;
                Vector3 point = position + new Vector3(velocity.x * t, velocity.y * t - 0.5f * 9.81f * t * t, -0.08f);
                runtime.Aim.SetPosition(i, point);
                if (aimGlow != null && i < aimGlow.positionCount) aimGlow.SetPosition(i, point + new Vector3(0f, 0f, 0.01f));
            }
        }

        public void ActivateSwitch(int id)
        {
            if (!IsActive) return;
            if (id >= 10)
            {
                SetLink(id, true);
                return;
            }
            if (!activeSwitches.Add(id)) return;
            Notice("SWITCH " + activeSwitches.Count + "/" + Mathf.Max(1, level.SwitchesRequired), 1.4f);
            RefreshGates();
            RefreshHud();
        }

        public void SetLink(int id, bool on)
        {
            links[id] = on;
            if (runtime == null) return;
            foreach (ConveyorBelt belt in runtime.Conveyors)
                if (belt.ReverseLink == id) belt.ApplyLink(on);
            foreach (ToggleBridge bridge in runtime.Bridges)
                if (bridge.Link == id) bridge.ApplyLink(on);
            foreach (ElevatorPlatform lift in runtime.Elevators)
                if (lift.RequireLink == id) lift.ApplyLink(on);
            RefreshGates();
        }

        private void RefreshGates()
        {
            if (runtime == null || level == null) return;
            bool all = activeSwitches.Count >= level.SwitchesRequired;
            foreach (EnergyGate gate in runtime.Gates)
            {
                if (gate.Link <= -1) gate.SetOpen(all || level.SwitchesRequired == 0);
                else if (gate.Link >= 10) gate.SetOpen(links.TryGetValue(gate.Link, out bool on) && on);
                else gate.SetOpen(activeSwitches.Contains(gate.Link));
            }
            if (all && level.SwitchesRequired > 0) Notice("HYPERCHARGER OPEN — DOCK TO FINISH", 2.4f);
        }

        public void CollectCoin(GameObject pickup)
        {
            if (!IsActive) return;
            coins++;
            pickup.SetActive(false);
            audioSys.PlayCoin();
            JuiceFx.Sparkle(pickup.transform.position);
            Notice("+1 WATT  •  +10% POWER", 0.7f);
            RefreshHud();
        }

        public void AttemptFinish()
        {
            if (!IsActive || runtime == null || runtime.Car == null) return;
            won = true;
            runtime.Car.Freeze();
            runtime.Dock?.PlayChargeFx();
            audioSys.PlayPlug();
            audioSys.PlayVictory();
            int totalCoins = Mathf.Max(1, runtime.CoinCount);
            float elapsed = Time.time - runStarted;
            int stars = 1;
            if (coins >= Mathf.CeilToInt(totalCoins * 0.66f) || SaveData.GetAttempts(levelIndex) <= 2) stars = 2;
            if (coins >= totalCoins && elapsed < 70f) stars = 3;
            if (activeSwitches.Count >= level.SwitchesRequired && stars < 3) stars = Mathf.Max(stars, 2);
            int completionBonus = 6;
            int totalEarned = coins * 3 + stars * 3 + completionBonus;
            lastStars = stars;
            lastRunCoins = totalEarned;
            SaveData.SetStars(levelIndex, stars);
            SaveData.SetBestCoins(levelIndex, coins);
            SaveData.AddCoins(totalEarned);
            SaveData.UnlockLevel(Mathf.Min(levelIndex + 1, SaveData.LevelCount - 1));
            sessionClears++;
            Notice("CHARGE COMPLETE!", 4f);
            ui.ShowVictory(lastStars, lastRunCoins, SaveData.Coins);
        }

        public void Fail()
        {
            FailLevel("OFF THE ROAD");
        }

        // Definitive death: freeze the car where it fell, play the crash sound, and show the FAILED panel.
        public void FailLevel(string reason)
        {
            if (!IsActive) return;
            failed = true;
            failedAt = Time.unscaledTime;
            if (runtime != null && runtime.Car != null) runtime.Car.Freeze();
            audioSys.PlayFail();
            Notice(reason, 1.5f);
            ui.ShowFail(SaveData.GetAttempts(levelIndex), reason);
        }

        public void TogglePause()
        {
            if (!playing || won || failed) return;
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            ui.ShowPause(paused);
            if (!paused) ui.ShowHud();
        }

        public void ToggleMute()
        {
            SaveData.SetMuted(!SaveData.Muted);
            audioSys.SetMuted(SaveData.Muted);
            RefreshHud();
        }

        public void SelectCar(int id)
        {
            if (!SaveData.IsCarUnlocked(id))
            {
                Notice("Unlock this EV first", 1.5f);
                return;
            }
            SaveData.SelectCar(id);
            audioSys.PlayUi();
            ui.ShowGarage();
        }

        public void UnlockCarWithCoins(int id)
        {
            if (id <= 0) { SelectCar(0); return; }
            if (SaveData.IsCarUnlocked(id)) { SelectCar(id); return; }
            int cost = CarCatalog.Get(id).CoinCost;
            if (!SaveData.TrySpend(cost))
            {
                ui.SetNotice("Need " + cost + " Watts");
                return;
            }
            SaveData.UnlockCar(id);
            SaveData.SelectCar(id);
            audioSys.PlayGate();
            ui.ShowGarage();
        }

        public void UnlockCarWithAd(int id)
        {
            if (id <= 0) { SelectCar(0); return; }
            if (SaveData.IsCarUnlocked(id)) { SelectCar(id); return; }
            ads.ShowRewarded(RewardedPlacement.UnlockCar, success =>
            {
                if (!success) return;
                SaveData.UnlockCar(id);
                SaveData.SelectCar(id);
                ui.ShowGarage();
            });
        }

        public void ToggleRemoveAds()
        {
            ads.SetAdsRemoved(!ads.AdsRemoved);
            ui.SetNotice(ads.AdsRemoved ? "TEST Remove Ads ON" : "TEST Remove Ads OFF");
        }

        public void RequestReward(RewardedPlacement placement)
        {
            ui.ShowStuck(false);
            if (placement == RewardedPlacement.SkipLevel && SaveData.GetAttempts(levelIndex) < 2 && !failed)
            {
                Notice("Skip unlocks after 2 attempts", 1.8f);
                ui.ShowHud();
                return;
            }
            ads.ShowRewarded(placement, success =>
            {
                if (!success)
                {
                    if (playing && !won && !failed) ui.ShowHud();
                    return;
                }
                if (placement == RewardedPlacement.ExtraWingCharge)
                {
                    if (failed) LoadLevel(levelIndex);
                    runtime?.Car?.SuperFlap();
                    ui.ShowHud();
                }
                else if (placement == RewardedPlacement.TrajectoryHint)
                {
                    hintVisible = true;
                    if (failed) LoadLevel(levelIndex);
                    Notice("HINT: follow the cyan arc, then flap", 3f);
                    ui.ShowHud();
                }
                else if (placement == RewardedPlacement.SkipLevel)
                {
                    SaveData.UnlockLevel(Mathf.Min(levelIndex + 1, SaveData.LevelCount - 1));
                    NextLevel();
                }
            });
        }

        public void Notice(string text, float duration)
        {
            ui?.SetNotice(text);
            noticeUntil = Time.unscaledTime + duration;
        }

        private void RefreshHud()
        {
            if (ui == null || level == null) return;
            string status = level.SwitchesRequired <= 0
                ? "GATE OPEN"
                : (activeSwitches.Count >= level.SwitchesRequired
                    ? "CHARGER OPEN"
                    : "SWITCHES  " + activeSwitches.Count + " / " + level.SwitchesRequired);
            float battery = runtime != null && runtime.Car != null ? runtime.Car.Energy : 1f;
            ui.RefreshHud("FLAP N CHARGE  /  " + (levelIndex + 1) + "  " + level.Title,
                status, coins, runtime != null ? runtime.CoinCount : 0, battery, SaveData.Muted);
            UpdateMissionHud();
        }

        private void UpdateMissionHud()
        {
            if (ui == null || runtime == null || runtime.Car == null || sceneCamera == null) return;
            Vector3 goal = runtime.GoalPos;
            Vector3 car = runtime.Car.transform.position;
            float dist = Vector3.Distance(car, goal);
            Vector3 view = sceneCamera.WorldToViewportPoint(goal);
            bool offscreen = view.z < 0f || view.x < 0.04f || view.x > 0.96f || view.y < 0.08f || view.y > 0.92f;
            ui.RefreshMission(dist, offscreen, view, Time.unscaledTime < missionUntil);
        }

        private void Update()
        {
            if (Keyboard.current != null && playing && failed)
            {
                Keyboard fk = Keyboard.current;
                if (Time.unscaledTime - failedAt >= 0.35f &&
                    (fk.rKey.wasPressedThisFrame || fk.spaceKey.wasPressedThisFrame || fk.enterKey.wasPressedThisFrame || fk.numpadEnterKey.wasPressedThisFrame))
                    RetryLevel();
            }
            else if (Keyboard.current != null)
            {
                if (playing && Keyboard.current.rKey.wasPressedThisFrame) RetryLevel();
                if (Keyboard.current.escapeKey.wasPressedThisFrame) HandleEscape();
            }
            if (IsActive && runtime != null && runtime.Car != null)
            {
                Vector3 p = runtime.Car.transform.position;
                if (p.y < level.KillY || p.x < level.CamMin.x - 0.8f || p.x > level.CamMax.x + 0.8f)
                    Fail();
            }
            if (sceneCamera != null)
            {
                FitCamera();
                FollowCamera();
            }
            if (Time.unscaledTime > noticeUntil) ui?.SetNotice("");
            if (Time.unscaledTime > missionUntil) ui?.ShowMissionCallout(false);
            if (playing && !won && !failed) RefreshHud();
        }

        private void HandleEscape()
        {
            if (ui == null) return;
            if (ui.GarageVisible)
            {
                ui.CloseGarage();
                ui.ShowMenu();
            }
            else if (ui.AccountVisible)
            {
                ui.CloseAccount();
            }
            else if (ui.StuckVisible)
            {
                ui.CloseStuck();
            }
            else if (playing && !won && !failed)
            {
                TogglePause();
            }
        }

        private void FollowCamera()
        {
            Vector3 shakeOffset = Vector3.zero;
            if (cameraShakeTimer > 0f)
            {
                cameraShakeTimer -= Time.unscaledDeltaTime;
                float shakeFactor = cameraShakeTimer / 0.18f;
                shakeOffset = Random.insideUnitSphere * cameraShakeStrength * shakeFactor * 0.12f;
                shakeOffset.z = 0f;
            }
            Vector3 target = new Vector3(0f, 0.2f, -20f);
            if (playing && runtime != null && runtime.Car != null)
            {
                Vector3 p = runtime.Car.transform.position;
                float halfH = sceneCamera.orthographicSize;
                float halfW = halfH * sceneCamera.aspect;
                float vx = runtime.Car.Body != null ? runtime.Car.Body.linearVelocity.x : 0f;
                float look = Mathf.Clamp(vx * 0.28f, -2.6f, 2.6f);
                if (Mathf.Abs(vx) < 0.4f) look = runtime.Car.Facing * 1.2f;
                float x = Mathf.Clamp(p.x + look, level.CamMin.x + halfW * 0.15f, level.CamMax.x - halfW * 0.15f);
                float y = Mathf.Clamp(p.y + 0.4f, level.KillY + halfH * 0.25f, level.CamMax.y - halfH * 0.2f);
                target = new Vector3(x, y, -20f);
            }
            sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, target, Time.unscaledDeltaTime * 4.5f) + shakeOffset;
        }

        private void OnDestroy()
        {
            foreach (Material mat in runtimeMaterials) if (mat != null) Destroy(mat);
            if (Instance == this) Instance = null;
        }
    }
}
