// Programmatic uGUI for desktop landscape and mobile portrait. No OnGUI.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ProjectRivet
{
    public sealed class RivetUI : MonoBehaviour
    {
        private GameManager game;
        private Font font;
        private Canvas canvas;
        private CanvasScaler scaler;
        private RectTransform safe;
        private GameObject hud;
        private GameObject menu;
        private GameObject garage;
        private GameObject pause;
        private GameObject victory;
        private GameObject fail;
        private GameObject stuck;
        private Text hudTitle, hudStatus, hudCoins, hudNotice, batteryLabel;
        private Image batteryFill;
        private Image boltIcon;
        private Text regenBadge;
        private Text muteLabel;
        private Text missionLabel, missionCallout, controlOverlay, hintStrip;
        private RectTransform pointerRt;
        private GameObject controlCard;
        private CanvasGroup hintGroup;
        private float hintShownAt;
        private bool hintDismissed;
        private Image[] garagePreviews;
        private AgeTermsGate gate;
        public AdOverlayUI Ads { get; private set; }

        public static readonly Color Obsidian = Hex("EAF6FF");
        public static readonly Color Carbon = Hex("171D28");
        public static readonly Color Slate = Hex("1E2636");
        public static readonly Color HudPill = new Color(0x11 / 255f, 0x18 / 255f, 0x27 / 255f, 0.82f);
        public static readonly Color Hairline = Hex("2B3548");
        public static readonly Color Snow = Hex("FFFFFF");
        public static readonly Color Silver = Hex("CBD5E1");
        public static readonly Color Crimson = Hex("E31937");
        public static readonly Color Cyan = Hex("38BDF8");
        public static readonly Color ElectricBlue = Hex("3E6AE1");
        public static readonly Color Emerald = Hex("10B981");
        public static readonly Color ObsidianDeep = new Color(0x0A / 255f, 0x0D / 255f, 0x12 / 255f, 0.94f);
        public static readonly Color Frost = new Color(1f, 1f, 1f, 0.92f);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }

        public void Boot(GameManager owner)
        {
            game = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            EnsureEventSystem();
            BuildCanvas();
            Ads = gameObject.AddComponent<AdOverlayUI>();
            Ads.Build(safe, font);
            gate = gameObject.AddComponent<AgeTermsGate>();
            gate.Build(safe, font, OnGateDone);
            BuildHud();
            BuildMenu();
            BuildGarage();
            BuildAccount();
            BuildPause();
            BuildVictory();
            BuildFail();
            BuildStuck();
            ShowGate(!SaveData.TermsAccepted);
            if (SaveData.TermsAccepted) ShowMenu();
        }

        public void ShowGate(bool show)
        {
            gate.Show(show);
            if (show) HidePlayUi();
        }

        public void ShowMenu()
        {
            HidePlayUi();
            menu.SetActive(true);
            RefreshMenu();
        }

        public bool GarageVisible => garage != null && garage.activeSelf;
        public bool StuckVisible => stuck != null && stuck.activeSelf;
        public bool AccountVisible => accountPanel != null && accountPanel.activeSelf;
        public void CloseGarage() { if (garage != null) garage.SetActive(false); }
        public void CloseStuck() { ShowStuck(false); }
        public void CloseAccount() { if (accountPanel != null) accountPanel.SetActive(false); }

        public void ShowGarage()
        {
            HidePlayUi();
            garage.SetActive(true);
            RefreshGarage();
        }

        public void ShowHud()
        {
            HidePlayUi();
            hud.SetActive(true);
        }

        public void ShowPause(bool show)
        {
            pause.SetActive(show);
            if (hud != null) hud.SetActive(!show);
        }

        public void ShowVictory(int stars, int coins, int wallet)
        {
            HidePlayUi();
            victory.SetActive(true);
            victory.transform.Find("Card/Stars").GetComponent<Text>().text =
                new string('★', stars) + new string('☆', 3 - stars);
            victory.transform.Find("Card/Detail").GetComponent<Text>().text =
                "WATTS EARNED  " + coins + "      BALANCE  " + wallet;
        }

        public void ShowFail(int attempts, string reason = "OFF THE ROAD")
        {
            Transform titleT = fail != null ? fail.transform.Find("Card/Title") : null;
            if (titleT != null) titleT.GetComponent<Text>().text = "FAILED  /  CRASHED";
            Transform reasonT = fail != null ? fail.transform.Find("Card/Reason") : null;
            if (reasonT != null) reasonT.GetComponent<Text>().text = reason + "   •   "
                + (Application.isMobilePlatform ? "Tap RETRY to try again" : "Press R, Space or Enter to retry");
            HidePlayUi();
            fail.SetActive(true);
            fail.transform.Find("Card/Detail").GetComponent<Text>().text =
                "Attempts: " + attempts + (attempts >= 2 ? "  •  Skip is available" : "");
        }

        public void ShowStuck(bool show)
        {
            stuck.SetActive(show);
            if (hud != null && show) hud.SetActive(false);
            else if (hud != null && !show && pause != null && !pause.activeSelf) hud.SetActive(true);
        }

        private float batteryFlashUntil;
        public void FlashBatteryEmpty()
        {
            batteryFlashUntil = Time.unscaledTime + 0.45f;
        }

        public void SetNotice(string text)
        {
            if (hudNotice != null) hudNotice.text = text ?? "";
        }

        public void RefreshHud(string title, string status, int coins, int total, float battery, bool muted)
        {
            if (hudTitle != null) hudTitle.text = title;
            if (hudStatus != null) hudStatus.text = status;
            if (hudCoins != null) hudCoins.text = "WATTS  " + coins + "/" + total;
            if (batteryFill != null)
            {
                batteryFill.fillAmount = Mathf.Clamp01(battery);
                bool flash = Time.unscaledTime < batteryFlashUntil;
                float p = Mathf.Clamp01(battery);
                Color red = Hex("EF4444"), yellow = Hex("EAB308"), green = Hex("22C55E");
                Color c;
                if (p >= 0.5f) c = Color.Lerp(yellow, green, (p - 0.5f) / 0.5f);
                else if (p >= 0.25f) c = Color.Lerp(red, yellow, (p - 0.25f) / 0.25f);
                else
                {
                    c = red;
                    if (p < 0.2f) c = Color.Lerp(red, Color.white, 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f)));
                }
                batteryFill.color = flash ? Color.white : c;
            }
            if (batteryLabel != null) batteryLabel.text = Mathf.RoundToInt(battery * 100f) + "%";
            if (muteLabel != null) muteLabel.text = muted ? "UNMUTE" : "MUTE";
            if (regenBadge != null)
            {
                bool regen = game != null && game.Car != null && game.Car.RegenActive;
                bool uphill = !regen && game != null && game.Car != null && game.Car.UphillDrainActive;
                bool showBadge = regen || uphill;
                if (regenBadge.gameObject.activeSelf != showBadge) regenBadge.gameObject.SetActive(showBadge);
                if (regen)
                {
                    regenBadge.text = "+REGEN";
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f);
                    regenBadge.color = new Color(0.13f, 0.77f, 0.37f, pulse);
                }
                else if (uphill)
                {
                    regenBadge.text = "UPHILL DRAIN";
                    regenBadge.color = Hex("F59E0B");
                }
            }
        }

        private void OnGateDone()
        {
            game.OnPrivacyReady();
            ShowMenu();
        }

        private void HidePlayUi()
        {
            if (hud != null) hud.SetActive(false);
            if (menu != null) menu.SetActive(false);
            if (garage != null) garage.SetActive(false);
            if (pause != null) pause.SetActive(false);
            if (victory != null) victory.SetActive(false);
            if (fail != null) fail.SetActive(false);
            if (stuck != null) stuck.SetActive(false);
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private void BuildCanvas()
        {
            GameObject root = new GameObject("Rivet Canvas");
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            canvas.pixelPerfect = false;
            scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            ApplyOrientationScale();
            root.AddComponent<GraphicRaycaster>();
            GameObject safeGo = new GameObject("Safe Area");
            safeGo.transform.SetParent(root.transform, false);
            safe = safeGo.AddComponent<RectTransform>();
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;
            ApplySafeArea();
        }

        private void Update()
        {
            TickHintPill();
            TickTutorial();
            EnforceHudVisibility();
            if (Time.frameCount % 20 == 0)
            {
                ApplySafeArea();
                ApplyOrientationScale();
            }
        }

        private static bool On(GameObject go) => go != null && go.activeSelf;

        // Gameplay HUD (BOOST, steer arrows, PAUSE, MUTE, RETRY, STUCK?, hint pill) is only
        // visible while no modal is open.
        private void EnforceHudVisibility()
        {
            if (hud == null || !hud.activeSelf) return;
            bool modal = On(menu) || On(garage) || On(pause) || On(victory) || On(fail) || On(stuck)
                || (gate != null && gate.Visible) || (Ads != null && Ads.Visible);
            if (modal) hud.SetActive(false);
        }



        private void TickHintPill()
        {
            if (controlCard == null || hintGroup == null || !controlCard.activeSelf) return;
            float age = Time.unscaledTime - hintShownAt;
            if (!hintDismissed && age > 3.5f) hintDismissed = true;
            if (hintDismissed)
            {
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, 0f, Time.unscaledDeltaTime * 3f);
                if (hintGroup.alpha <= 0.001f) controlCard.SetActive(false);
            }
        }

        private void ApplyOrientationScale()
        {
            if (scaler == null) return;
            bool portrait = Screen.height >= Screen.width;
            // v0.2.1: smaller landscape reference = bigger, thumb-friendly UI on high-DPI phones.
            scaler.referenceResolution = portrait ? new Vector2(720f, 1280f) : new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = portrait ? 0.5f : 0.65f;
            FitModalCards();
        }

        // Modal cards were laid out for a 1080-tall canvas; shrink them just enough to fit the
        // shorter logical canvas created by the larger mobile UI scale.
        private void FitModalCards()
        {
            if (scaler == null) return;
            Canvas.ForceUpdateCanvases();
            RectTransform canvasRt = canvas != null ? canvas.transform as RectTransform : null;
            if (canvasRt == null || canvasRt.rect.height < 1f) return;
            float fitH = canvasRt.rect.height / 1040f;
            float fitW = canvasRt.rect.width / 1240f;
            float fit = Mathf.Clamp(Mathf.Min(fitH, fitW), 0.45f, 1f);
            foreach (GameObject panel in new[] { menu, garage, pause, victory, fail, stuck, accountPanel })
            {
                if (panel == null) continue;
                foreach (Transform child in panel.transform)
                    child.localScale = new Vector3(fit, fit, 1f);
            }
            if (gate != null) gate.FitToCanvas(fit);
        }

        private void ApplySafeArea()
        {
            if (safe == null) return;
            Rect a = Screen.safeArea;
            Vector2 min = a.position;
            Vector2 max = a.position + a.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            safe.anchorMin = min;
            safe.anchorMax = max;
        }

        private void BuildHud()
        {
            hud = Panel(safe, "HUD", new Color(0f, 0f, 0f, 0f));
            RectTransform top = Bar(hud.transform, "Top Bar", true);
            hudTitle = Label(top, "Title", "FLAP N CHARGE", font, 26, TextAnchor.MiddleLeft,
                new Vector2(24f, 18f), new Vector2(460f, 34f), Color.white);
            {
                RectTransform rt = hudTitle.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(24f, 18f);
            }
            hudStatus = Label(top, "Status", "SWITCHES  0/0", font, 19, TextAnchor.MiddleLeft,
                new Vector2(24f, -18f), new Vector2(460f, 28f), Hex("7DD3FC"));
            {
                RectTransform rt = hudStatus.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(24f, -18f);
            }
            hudCoins = Label(top, "Coins", "WATTS  0/0", font, 20, TextAnchor.MiddleRight,
                new Vector2(-24f, 16f), new Vector2(240f, 30f), Color.white);
            {
                RectTransform rt = hudCoins.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-24f, 16f);
            }
            // Crisp white battery percentage right beside the lightning-bolt power bar.
            batteryLabel = Label(top, "Battery Label", "100%", font, 26, TextAnchor.MiddleLeft,
                new Vector2(262f, -42f), new Vector2(100f, 34f), Color.white);
            batteryLabel.fontStyle = FontStyle.Bold;
            // Left of center, clear of the top-right RETRY / PAUSE / MUTE buttons.
            missionLabel = Label(hud.transform, "Mission Dist", "HYPERCHARGER  •  --", font, 18,
                TextAnchor.MiddleLeft, new Vector2(264f, -132f), new Vector2(256f, 28f), Crimson);
            missionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            {
                RectTransform rt = missionLabel.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(264f, -132f);
            }
            missionCallout = Label(hud.transform, "Mission Callout", "MISSION: REACH THE HYPERCHARGER!", font, 20,
                TextAnchor.MiddleLeft, new Vector2(264f, -204f), new Vector2(420f, 28f), Snow);
            {
                RectTransform rt = missionCallout.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(264f, -204f);
            }
            GameObject ptr = new GameObject("Goal Pointer");
            ptr.transform.SetParent(hud.transform, false);
            pointerRt = ptr.AddComponent<RectTransform>();
            pointerRt.sizeDelta = new Vector2(54f, 54f);
            Image ptrImg = ptr.AddComponent<Image>();
            ptrImg.sprite = GoalArrowSprite();
            ptrImg.color = Color.white;
            ptr.SetActive(false);
            GameObject barBg = new GameObject("Battery Bg");
            barBg.transform.SetParent(top, false);
            RectTransform bgRt = barBg.AddComponent<RectTransform>();
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(0f, -42f);
            bgRt.sizeDelta = new Vector2(420f, 12f);
            Image bg = barBg.AddComponent<Image>();
            bg.sprite = WhiteSprite();
            bg.color = new Color(1f, 1f, 1f, 0.22f);
            GameObject fillGo = new GameObject("Battery Fill");
            fillGo.transform.SetParent(barBg.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            batteryFill = fillGo.AddComponent<Image>();
            batteryFill.sprite = WhiteSprite();
            batteryFill.color = Hex("22C55E");
            // Lightning-bolt power icon beside the top power bar (sprite, not a font glyph).
            GameObject boltGo = new GameObject("Power Bolt");
            boltGo.transform.SetParent(top, false);
            RectTransform boltRt = boltGo.AddComponent<RectTransform>();
            boltRt.anchorMin = boltRt.anchorMax = new Vector2(0.5f, 0.5f);
            boltRt.anchoredPosition = new Vector2(-232f, -42f);
            boltRt.sizeDelta = new Vector2(30f, 30f);
            boltIcon = boltGo.AddComponent<Image>();
            boltIcon.sprite = Resources.Load<Sprite>("RivetArt/ui_bolt") ?? WhiteSprite();
            boltIcon.preserveAspect = true;
            boltIcon.raycastTarget = false;
            boltIcon.color = Color.white;
            // Under the left half of the battery bar, far from RETRY / PAUSE. Parent is the HUD
            // so the badge can sit just below the top bar without being clipped by it.
            regenBadge = Label(hud.transform, "Regen Badge", "+REGEN", font, 18, TextAnchor.MiddleLeft,
                new Vector2(430f, -132f), new Vector2(170f, 26f), Hex("22C55E"));
            regenBadge.fontStyle = FontStyle.Bold;
            regenBadge.horizontalOverflow = HorizontalWrapMode.Overflow;
            regenBadge.verticalOverflow = VerticalWrapMode.Truncate;
            {
                RectTransform rt = regenBadge.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(512f, -132f);
            }
            regenBadge.gameObject.SetActive(false);
            batteryFill.type = Image.Type.Filled;
            batteryFill.fillMethod = Image.FillMethod.Horizontal;
            batteryFill.fillAmount = 1f;

            hudNotice = Label(hud.transform, "Notice", "", font, 22, TextAnchor.MiddleCenter,
                new Vector2(0f, -240f), new Vector2(860f, 36f), Snow);
            {
                RectTransform rt = hudNotice.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -240f);
            }

            // Corner buttons are 72 canvas units tall (>= 44 pt on iPhone 12 Pro Max, where 54 units
            // was only ~34 pt). They sit just below the 110-unit top bar, ending at -186.
            Button mute = CornerButton(hud.transform, font, "MUTE", new Vector2(1f, 1f), new Vector2(-90f, -150f),
                new Vector2(140f, 72f), Slate);
            muteLabel = mute.GetComponentInChildren<Text>();
            mute.onClick.AddListener(() => game.ToggleMute());
            CornerButton(hud.transform, font, "PAUSE", new Vector2(1f, 1f), new Vector2(-240f, -150f),
                new Vector2(140f, 72f), Slate).onClick.AddListener(() => game.TogglePause());
            CornerButton(hud.transform, font, "RETRY", new Vector2(1f, 1f), new Vector2(-390f, -150f),
                new Vector2(140f, 72f), Slate).onClick.AddListener(() => game.RetryLevel());
            CornerButton(hud.transform, font, "?", new Vector2(0f, 1f), new Vector2(52f, -150f),
                new Vector2(72f, 72f), Crimson).onClick.AddListener(() => ShowControlOverlay(true));
            CornerButton(hud.transform, font, "STUCK?", new Vector2(0f, 1f), new Vector2(176f, -150f),
                new Vector2(150f, 72f), Crimson).onClick.AddListener(() => ShowStuck(true));
            controlCard = new GameObject("Control Hint Pill");
            controlCard.transform.SetParent(hud.transform, false);
            RectTransform pill = controlCard.AddComponent<RectTransform>();
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0f);
            pill.anchoredPosition = new Vector2(0f, 28f);
            pill.sizeDelta = new Vector2(920f, 52f);
            Image pillImg = controlCard.AddComponent<Image>();
            Round(pillImg, PillSprite);
            pillImg.color = new Color(0x11 / 255f, 0x18 / 255f, 0x27 / 255f, 0.78f);
            pillImg.raycastTarget = false;
            hintGroup = controlCard.AddComponent<CanvasGroup>();
            hintGroup.blocksRaycasts = false;
            hintGroup.interactable = false;
            controlOverlay = Label(controlCard.transform, "Controls", ControlHint(false),
                font, 21, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(880f, 44f), Color.white);
            controlOverlay.raycastTarget = false;
            controlOverlay.fontStyle = FontStyle.Bold;
            // Touch controls: fluid virtual thumbstick to steer, BOOST for a turbo dash.
            if (Application.isMobilePlatform)
            {
                BuildThumbstick(hud.transform);
                HoldButton(hud.transform, "BOOST", new Vector2(1f, 0f), new Vector2(-130f, 170f), new Vector2(190f, 100f),
                    () => game.RequestBoost(), null);
            }

            hud.SetActive(false);
        }


        // ---- Level 1 one-time tutorial overlay (non-blocking) ----
        private GameObject tutorial;
        private CanvasGroup tutorialGroup;
        private RectTransform tutFinger, tutRipple;
        private Image tutRippleImg;
        private float tutorialShownAt;
        private bool tutorialActive;

        public void ShowLevel1Tutorial()
        {
            if (PlayerPrefs.GetInt("rivet_tut_l1_seen", 0) == 1) return;
            if (tutorial == null) BuildTutorial();
            tutorial.SetActive(true);
            tutorialGroup.alpha = 1f;
            tutorialShownAt = Time.unscaledTime;
            tutorialActive = true;
        }

        private RectTransform TutRect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private void BuildTutorial()
        {
            tutorial = new GameObject("Level 1 Tutorial");
            tutorial.transform.SetParent(hud.transform, false);
            RectTransform root = tutorial.AddComponent<RectTransform>();
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero; root.offsetMax = Vector2.zero;
            tutorialGroup = tutorial.AddComponent<CanvasGroup>();
            tutorialGroup.blocksRaycasts = false;
            tutorialGroup.interactable = false;

            // Compact bottom strip. Finger/ripple stay hidden so they never cover the car.
            tutRipple = TutRect(tutorial.transform, "Ripple", new Vector2(0f, 40f), new Vector2(120f, 120f));
            tutRippleImg = tutRipple.gameObject.AddComponent<Image>();
            Round(tutRippleImg, PillSprite);
            tutRippleImg.color = new Color(0.2f, 0.9f, 1f, 0.6f);
            tutRippleImg.raycastTarget = false;
            tutFinger = TutRect(tutorial.transform, "Finger", new Vector2(0f, 40f), new Vector2(84f, 84f));
            Image fingerImg = tutFinger.gameObject.AddComponent<Image>();
            Round(fingerImg, PillSprite);
            fingerImg.color = new Color(1f, 1f, 1f, 0.92f);
            fingerImg.raycastTarget = false;
            Label(tutFinger, "Tap Glyph", "TAP", font, 22, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(84f, 84f), Hex("0B1220")).fontStyle = FontStyle.Bold;
            tutRipple.gameObject.SetActive(false);
            tutFinger.gameObject.SetActive(false);

            GameObject strip = new GameObject("Tutorial Strip");
            strip.transform.SetParent(tutorial.transform, false);
            RectTransform stripRt = strip.AddComponent<RectTransform>();
            stripRt.anchorMin = stripRt.anchorMax = new Vector2(0.5f, 0f);
            stripRt.pivot = new Vector2(0.5f, 0f);
            stripRt.anchoredPosition = new Vector2(0f, 148f);
            stripRt.sizeDelta = new Vector2(760f, 36f);
            Image stripImg = strip.AddComponent<Image>();
            Round(stripImg, PillSprite);
            stripImg.color = new Color(0x11 / 255f, 0x18 / 255f, 0x27 / 255f, 0.72f);
            stripImg.raycastTarget = false;
            Text tapHint = Label(strip.transform, "Tap Hint", "Tap to flap   •   Drag the stick to steer", font, 18,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(740f, 32f), Color.white);
            tapHint.fontStyle = FontStyle.Bold;
            tapHint.horizontalOverflow = HorizontalWrapMode.Overflow;

            tutorial.SetActive(false);
        }

        private void TickTutorial()
        {
            if (!tutorialActive || tutorial == null) return;
            float age = Time.unscaledTime - tutorialShownAt;
            bool interacted = age > 0.45f && UnityEngine.InputSystem.Pointer.current != null
                && UnityEngine.InputSystem.Pointer.current.press.wasPressedThisFrame;
            bool moving = game != null && game.Car != null && game.Car.HasMoved;
            UnityEngine.InputSystem.Keyboard tutKb = UnityEngine.InputSystem.Keyboard.current;
            bool keyed = tutKb != null && (tutKb.rightArrowKey.isPressed || tutKb.leftArrowKey.isPressed
                || tutKb.spaceKey.isPressed || tutKb.dKey.isPressed || tutKb.aKey.isPressed);
            if (age > 3.2f || interacted || (moving && age > 0.7f) || (keyed && age > 0.45f))
            {
                tutorialGroup.alpha = Mathf.MoveTowards(tutorialGroup.alpha, 0f, Time.unscaledDeltaTime * 4.5f);
                if (tutorialGroup.alpha <= 0.01f)
                {
                    tutorialActive = false;
                    tutorial.SetActive(false);
                    PlayerPrefs.SetInt("rivet_tut_l1_seen", 1);
                    PlayerPrefs.Save();
                }
                return;
            }
            float pulse = 0.5f + 0.5f * Mathf.Sin(age * 5f);
            if (tutFinger != null)
            {
                float sc = 0.9f + 0.12f * pulse;
                tutFinger.localScale = new Vector3(sc, sc, 1f);
            }
            if (tutRipple != null)
            {
                float r = 1f + Mathf.Repeat(age * 0.9f, 1f) * 0.9f;
                tutRipple.localScale = new Vector3(r, r, 1f);
                Color c = tutRippleImg.color;
                c.a = 0.6f * (1f - Mathf.Repeat(age * 0.9f, 1f));
                tutRippleImg.color = c;
            }
        }

        private void BuildThumbstick(Transform parent)
        {
            GameObject go = new GameObject("Thumbstick");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(150f, 160f);
            rt.sizeDelta = new Vector2(190f, 190f);
            Image track = go.AddComponent<Image>();
            track.sprite = CircleSprite();
            track.color = new Color(0.06f, 0.10f, 0.18f, 0.45f);
            track.raycastTarget = true;

            GameObject knobGo = new GameObject("Knob");
            knobGo.transform.SetParent(go.transform, false);
            RectTransform knob = knobGo.AddComponent<RectTransform>();
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(84f, 84f);
            Image knobImg = knobGo.AddComponent<Image>();
            knobImg.sprite = CircleSprite();
            knobImg.color = new Color(0f, 0.9f, 1f, 0.85f);
            knobImg.raycastTarget = false;

            RivetThumbstick stick = go.AddComponent<RivetThumbstick>();
            stick.Knob = knob;
            stick.Radius = 70f;
            stick.Changed = v => game.SetTouchSteer(v);
        }

    private static Sprite goalArrowSprite;
    private static Sprite GoalArrowSprite()
    {
        if (goalArrowSprite != null) return goalArrowSprite;
        
        int size = 96;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        
        Color crimson = new Color(227f/255f, 25f/255f, 55f/255f);
        
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;
        
        // Draw circle
        Vector2 center = new Vector2(size/2f, size/2f);
        float radius = size/2f - 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 pos = new Vector2(x, y);
                if (Vector2.Distance(pos, center) <= radius)
                    pixels[y * size + x] = crimson;
            }
        }
        
        // Draw arrow shaft
        for (int y = 32; y < 64; y++)
        {
            for (int x = 16; x < 56; x++)
            {
                if (pixels[y * size + x] == crimson)
                    pixels[y * size + x] = Color.white;
            }
        }
        
        // Draw arrow head: wide at the base (x = 56) and narrowing to a tip at x = 80,
        // so the arrow points outward (+x) toward the goal instead of back into the shaft.
        for (int y = 24; y < 72; y++)
        {
            for (int x = 56; x <= 80; x++)
            {
                if (pixels[y * size + x] == crimson)
                {
                    float toTip = 80 - x;
                    float dy = Mathf.Abs(y - 48);
                    if (dy <= toTip)
                        pixels[y * size + x] = Color.white;
                }
            }
        }
        
        tex.SetPixels(pixels);
        tex.Apply();
        goalArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f);
        return goalArrowSprite;
    }

        private static Sprite circleSprite;
        private static Sprite CircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(c - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return circleSprite;
        }

        private void HoldButton(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 dim,
            System.Action onDown, System.Action onUp)
        {
            GameObject go = new GameObject("Hold " + text);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dim;
            Image img = go.AddComponent<Image>();
            Round(img, PillSprite);
            img.color = text == "BOOST" ? ElectricBlue : (text == "FLAP" ? Hex("0EA5A4") : HudPill);
            Label(go.transform, "Label", text, font, 30, TextAnchor.MiddleCenter, Vector2.zero, dim, Color.white).fontStyle = FontStyle.Bold;
            HoldRelay relay = go.AddComponent<HoldRelay>();
            relay.Down = onDown;
            relay.Up = onUp;
        }

        public void ShowMissionCallout(bool show)
        {
            if (missionCallout != null) missionCallout.gameObject.SetActive(show);
        }

        public void ShowControlOverlay(bool show)
        {
            if (controlCard != null)
            {
                if (show && tutorialActive) show = false;
                controlCard.SetActive(show);
                if (show)
                {
                    hintShownAt = Time.unscaledTime;
                    hintDismissed = false;
                    if (hintGroup != null) hintGroup.alpha = 1f;
                }
                else hintDismissed = true;
            }
            if (controlOverlay != null) controlOverlay.text = ControlHint(true);
        }

        public static string ControlHint(bool multiline)
        {
            if (Application.isMobilePlatform)
                return "Drag to Fling  •  Drag the Stick to Steer  •  Tap to Flap  •  BOOST";
            return "Drag to Fling  •  Arrow Keys to Steer  •  SPACE to Flap  •  SHIFT to Boost";
        }

        public void RefreshMission(float distance, bool offscreen, Vector3 viewport, bool callout)
        {
            int meters = Mathf.Max(0, Mathf.RoundToInt(distance * 12f));
            string arrow = viewport.x >= 0.5f ? "→" : "←";
            if (missionLabel != null) missionLabel.text = "HYPERCHARGER  •  " + meters + "m  " + arrow;
            ShowMissionCallout(callout);
            if (pointerRt == null) return;
            pointerRt.gameObject.SetActive(offscreen);
            if (!offscreen) return;
            float x = Mathf.Clamp(viewport.x, 0.06f, 0.94f);
            // Keep the offscreen arrow clear of the top-right RETRY / PAUSE / MUTE buttons.
            float y = Mathf.Clamp(viewport.y, 0.12f, 0.70f);
            if (viewport.x > 0.55f) y = Mathf.Min(y, 0.66f);
            pointerRt.anchorMin = pointerRt.anchorMax = new Vector2(x, y);
            pointerRt.anchoredPosition = Vector2.zero;
            float ang = Mathf.Atan2(viewport.y - 0.5f, viewport.x - 0.5f) * Mathf.Rad2Deg;
            pointerRt.localRotation = Quaternion.Euler(0f, 0f, ang);
        }

        private void BuildMenu()
        {
            menu = Panel(safe, "Level Select", ObsidianDeep);
            RectTransform card = StretchCard(menu.transform, "Menu Card");
            Label(card, "Title", "FLAP N CHARGE", font, 42, TextAnchor.MiddleCenter,
                new Vector2(0f, 420f), new Vector2(900f, 56f), Snow);
            Label(card, "Sub", "Pick a stall. Stars save automatically.", font, 20, TextAnchor.MiddleCenter,
                new Vector2(0f, 370f), new Vector2(900f, 32f), Silver);
            for (int i = 0; i < SaveData.LevelCount; i++)
            {
                int level = i;
                float x = (i % 2 == 0) ? -200f : 200f;
                float y = 280f - (i / 2) * 100f;
                Button b = TextButton(card, font, (i + 1) + "\n" + LevelCatalog.Titles[i],
                    new Vector2(x, y), new Vector2(360f, 88f), Slate);
                b.onClick.AddListener(() => game.StartLevel(level));
            }
            TextButton(card, font, "GARAGE", new Vector2(-160f, -420f), new Vector2(240f, 64f),
                Slate).onClick.AddListener(ShowGarage);
            TextButton(card, font, "ACCOUNT", new Vector2(0f, -490f), new Vector2(220f, 48f), Slate)
                .onClick.AddListener(() => { if (accountPanel != null) { accountPanel.SetActive(true); accountStatus.text = RivetAccountManager.Status; } });
            TextButton(card, font, "PLAY", new Vector2(160f, -420f), new Vector2(240f, 64f),
                ElectricBlue).onClick.AddListener(() => game.StartLevel(SaveData.UnlockedLevel));
            menu.SetActive(false);
        }

        private void RefreshMenu()
        {
            if (menu == null) return;
            Transform card = menu.transform.Find("Menu Card");
            if (card == null) return;
            for (int i = 0; i < SaveData.LevelCount; i++)
            {
                Transform btn = card.Find((i + 1) + "\n" + LevelCatalog.Titles[i]);
                if (btn == null) continue;
                Button b = btn.GetComponent<Button>();
                bool unlocked = i <= SaveData.UnlockedLevel;
                b.interactable = unlocked;
                Text t = btn.GetComponentInChildren<Text>();
                int stars = SaveData.GetStars(i);
                t.text = (i + 1) + "  " + LevelCatalog.Titles[i] + "\n" +
                         (unlocked ? new string('★', stars) + new string('☆', 3 - stars) : "LOCKED");
            }
        }

        private Text[] garageActions;
        private Text garageWallet, garageBadge, storeStatus, accountStatus;
        private GameObject accountPanel;
        private Text[] upgradeLabels;

        private void BuildAccount()
        {
            accountPanel = Panel(safe, "Account", new Color(0f, 0f, 0f, 0.82f));
            RectTransform card = StretchCard(accountPanel.transform, "Card");
            Label(card, "Title", "ACCOUNT & SAVE", font, 36, TextAnchor.MiddleCenter, new Vector2(0f, 170f), new Vector2(600f, 50f), Snow).fontStyle = FontStyle.Bold;
            accountStatus = Label(card, "Status", "Playing as Guest", font, 22, TextAnchor.MiddleCenter, new Vector2(0f, 115f), new Vector2(700f, 34f), Hex("7DF4FF"));
            Label(card, "Note", "Optional. You can play right away as Guest.", font, 18, TextAnchor.MiddleCenter, new Vector2(0f, 78f), new Vector2(700f, 30f), Silver);
            string[] providers = { "Apple", "Google", "Email" };
            for (int i = 0; i < 3; i++)
            {
                string pv = providers[i];
                TextButton(card, font, "SIGN IN WITH " + pv.ToUpperInvariant(), new Vector2(0f, 20f - i * 62f), new Vector2(420f, 54f), Slate)
                    .onClick.AddListener(() => { accountStatus.text = RivetAccountManager.SignIn(pv); });
            }
            TextButton(card, font, "CLOSE", new Vector2(0f, -180f), new Vector2(220f, 54f), ElectricBlue)
                .onClick.AddListener(() => accountPanel.SetActive(false));
            accountPanel.SetActive(false);
        }

        private void BuildGarage()
        {
            garage = Panel(safe, "Garage", ObsidianDeep);
            GameObject garageCard = new GameObject("Garage Card");
            garageCard.transform.SetParent(garage.transform, false);
            RectTransform garageCardRt = garageCard.AddComponent<RectTransform>();
            garageCardRt.anchorMin = garageCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            garageCardRt.sizeDelta = new Vector2(1220f, 1020f);
            garageCardRt.anchoredPosition = Vector2.zero;

            Label(garageCard.transform, "Title", "EV SHOWROOM", font, 40, TextAnchor.MiddleCenter,
                new Vector2(0f, 440f), new Vector2(800f, 50f), Snow);
            garageWallet = Label(garageCard.transform, "Wallet", "WATTS  0", font, 24, TextAnchor.MiddleCenter,
                new Vector2(0f, 392f), new Vector2(600f, 34f), Cyan);

            GameObject scrollGo = new GameObject("Garage Scroll");
            scrollGo.transform.SetParent(garageCard.transform, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(1180f, 640f);
            scrollRt.anchoredPosition = new Vector2(0f, 10f);
            Image scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.sprite = WhiteSprite();
            scrollBg.color = new Color(1f, 1f, 1f, 0.01f);
            ScrollRect scroll = scrollGo.AddComponent<ScrollRect>();
            scrollGo.AddComponent<RectMask2D>();

            int count = CarCatalog.All.Length;
            float slotH = 176f;
            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform content = contentGo.AddComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, count * slotH + 12f);
            content.anchoredPosition = Vector2.zero;
            scroll.content = content;
            scroll.viewport = scrollRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            garagePreviews = new Image[count];
            garageActions = new Text[count];
            for (int i = 0; i < count; i++)
            {
                int id = i;
                CarStats stats = CarCatalog.Get(i);
                RectTransform slot = Card(content, "Car " + i, new Vector2(0.5f, 1f), new Vector2(1120f, 162f));
                slot.anchoredPosition = new Vector2(0f, -12f - slotH * i - 81f);
                Image slotImg = slot.GetComponent<Image>();
                slotImg.color = Carbon;
                GameObject preview = new GameObject("Preview");
                preview.transform.SetParent(slot, false);
                RectTransform pr = preview.AddComponent<RectTransform>();
                pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
                pr.anchoredPosition = new Vector2(-360f, 0f);
                pr.sizeDelta = new Vector2(330f, 150f);
                Image img = preview.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.sprite = game.GetArt(stats.BodySprite);
                garagePreviews[i] = img;
                Label(slot, "Name", stats.Name, font, 28, TextAnchor.MiddleLeft,
                    new Vector2(-40f, 50f), new Vector2(300f, 36f), Snow).fontStyle = FontStyle.Bold;
                Label(slot, "Blurb", stats.Blurb, font, 17, TextAnchor.MiddleLeft,
                    new Vector2(-40f, 12f), new Vector2(330f, 44f), Silver);
                Label(slot, "Stats", StatLine(stats), font, 16, TextAnchor.MiddleLeft,
                    new Vector2(-40f, -40f), new Vector2(340f, 30f), Cyan);
                Button action = TextButton(slot, font, "BUY", new Vector2(400f, 0f), new Vector2(230f, 70f), Crimson);
                action.onClick.AddListener(() =>
                {
                    if (SaveData.IsCarUnlocked(id)) game.SelectCar(id);
                    else game.UnlockCarWithCoins(id);
                });
                garageActions[i] = action.GetComponentInChildren<Text>();
            }
            // Friends & Family preview badge, upgrade tiers, and store scaffolding.
            garageBadge = Label(garageCard.transform, "Preview Badge", "", font, 18, TextAnchor.MiddleCenter,
                new Vector2(0f, 362f), new Vector2(800f, 28f), Hex("7DF4FF"));
            string[] tracks = { RivetUpgrades.Battery, RivetUpgrades.Flap, RivetUpgrades.Boost };
            upgradeLabels = new Text[3];
            for (int u = 0; u < 3; u++)
            {
                string track = tracks[u];
                Button ub = TextButton(garageCard.transform, font, track, new Vector2(-380f + u * 380f, -372f), new Vector2(350f, 54f), ElectricBlue);
                upgradeLabels[u] = ub.GetComponentInChildren<Text>();
                ub.onClick.AddListener(() => { RivetUpgrades.Buy(track); RefreshGarage(); });
            }
            string[] storeIds = { "com.sigmasystems.flapncharge.remove_ads", "com.sigmasystems.flapncharge.starter_pack", "com.sigmasystems.flapncharge.unlock_all_fleet" };
            for (int k = 0; k < storeIds.Length; k++)
            {
                string pid = storeIds[k];
                StoreProduct sp = RivetStoreManager.Find(pid);
                TextButton(garageCard.transform, font, sp.title.ToUpperInvariant() + "  " + sp.displayPrice, new Vector2(-450f + k * 300f, -436f), new Vector2(285f, 50f), Slate)
                    .onClick.AddListener(() => { storeStatus.text = RivetStoreManager.PurchaseProduct(pid); });
            }
            TextButton(garageCard.transform, font, "RESTORE", new Vector2(450f, -436f), new Vector2(180f, 50f), Slate)
                .onClick.AddListener(() => { storeStatus.text = RivetStoreManager.RestorePurchases(); });
            storeStatus = Label(garageCard.transform, "Store Status", "", font, 18, TextAnchor.MiddleCenter,
                new Vector2(0f, -490f), new Vector2(900f, 28f), Silver);
            TextButton(garageCard.transform, font, "BACK", new Vector2(-500f, 440f), new Vector2(160f, 52f), Slate)
                .onClick.AddListener(ShowMenu);
            garage.SetActive(false);
        }

        private static string StatLine(CarStats stats)
        {
            int flap = Mathf.RoundToInt(stats.FlapImpulse / 4.5f * 100f);
            int bat = Mathf.RoundToInt(stats.BatteryMax / 1.9f * 100f);
            int handle = Mathf.RoundToInt(stats.GroundSpeed / 2.7f * 100f);
            int fling = Mathf.RoundToInt(stats.LaunchSpeed / 7.25f * 100f);
            return "FLING " + fling + "   FLAP " + flap + "   BATTERY " + bat + (stats.Thruster ? "   THRUSTERS" : "");
        }

        private void RefreshGarage()
        {
            if (garagePreviews == null) return;
            if (garageWallet != null) garageWallet.text = "WATTS  " + SaveData.Coins;
            if (garageBadge != null)
                garageBadge.text = RivetStoreManager.InitialReleaseUnlockAllVehicles ? "FREE PREVIEW - ALL VEHICLES UNLOCKED" : "";
            if (upgradeLabels != null)
            {
                string[] tracks = { RivetUpgrades.Battery, RivetUpgrades.Flap, RivetUpgrades.Boost };
                string[] names = { "BATTERY", "FLAP POWER", "BOOST" };
                for (int u = 0; u < 3; u++)
                {
                    if (upgradeLabels[u] == null) continue;
                    int tier = RivetUpgrades.Tier(tracks[u]);
                    upgradeLabels[u].text = names[u] + "  TIER " + tier + "/3" + (tier >= RivetUpgrades.MaxTier ? "  MAX" : "  -  " + RivetUpgrades.Cost(tracks[u]) + " WATTS");
                    upgradeLabels[u].fontSize = 20;
                }
            }
            for (int i = 0; i < garagePreviews.Length; i++)
            {
                if (garagePreviews[i] == null) continue;
                bool unlocked = SaveData.IsCarUnlocked(i);
                garagePreviews[i].sprite = game.GetArt(CarCatalog.Get(i).BodySprite);
                garagePreviews[i].color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                Image slotImage = garagePreviews[i].transform.parent.GetComponent<Image>();
                if (slotImage != null) slotImage.color = (SaveData.SelectedCar == i && unlocked) ? Hex("1B2A4A") : Carbon;
                if (garageActions != null && garageActions[i] != null)
                {
                    Transform btn = garageActions[i].transform.parent;
                    Image bi = btn.GetComponent<Image>();
                    if (SaveData.SelectedCar == i && unlocked)
                    {
                        garageActions[i].text = "EQUIPPED";
                        if (bi != null) bi.color = Emerald;
                    }
                    else if (unlocked)
                    {
                        garageActions[i].text = "EQUIP";
                        if (bi != null) bi.color = ElectricBlue;
                    }
                    else
                    {
                        bool afford = SaveData.Coins >= CarCatalog.Get(i).CoinCost;
                        garageActions[i].text = afford ? "BUY  " + CarCatalog.Get(i).CoinCost : "NEED  " + CarCatalog.Get(i).CoinCost;
                        if (bi != null) bi.color = afford ? ElectricBlue : Slate;
                    }
                }
            }
        }

        private void BuildPause()
        {
            pause = Panel(safe, "Pause", ObsidianDeep);
            RectTransform card = StretchCard(pause.transform, "Card");
            Label(card, "Title", "PAUSED", font, 40, TextAnchor.MiddleCenter,
                new Vector2(0f, 120f), new Vector2(400f, 50f), Snow);
            TextButton(card, font, "RESUME", new Vector2(0f, 30f), new Vector2(260f, 58f),
                Crimson).onClick.AddListener(() => game.TogglePause());
            TextButton(card, font, "LEVEL SELECT", new Vector2(0f, -50f), new Vector2(260f, 58f),
                Slate).onClick.AddListener(() => game.ReturnToMenu());
            TextButton(card, font, "GARAGE", new Vector2(0f, -130f), new Vector2(260f, 58f),
                Slate).onClick.AddListener(ShowGarage);
#if UNITY_STANDALONE
            TextButton(card, font, "QUIT", new Vector2(0f, -210f), new Vector2(260f, 58f),
                Slate).onClick.AddListener(() => Application.Quit());
#endif
            pause.SetActive(false);
        }

        private void BuildVictory()
        {
            victory = Panel(safe, "Victory", ObsidianDeep);
            // Crisp hairline border: slightly larger rounded panel behind the obsidian card.
            RectTransform border = Card(victory.transform, "Victory Border", new Vector2(0.5f, 0.5f), new Vector2(908f, 588f));
            border.GetComponent<Image>().color = Hairline;
            border.GetComponent<Image>().raycastTarget = false;
            RectTransform card = Card(victory.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(900f, 580f));
            card.GetComponent<Image>().color = Carbon;
            Text title = Label(card, "Title", "CHARGED! — LEVEL COMPLETE", font, 46, TextAnchor.MiddleCenter,
                new Vector2(0f, 190f), new Vector2(860f, 64f), Snow);
            title.fontStyle = FontStyle.Bold;
            Label(card, "Stars", "★★★", font, 46, TextAnchor.MiddleCenter,
                new Vector2(0f, 110f), new Vector2(400f, 56f), new Color(1f, 0.86f, 0.3f));
            Text detail = Label(card, "Detail", "", font, 28, TextAnchor.MiddleCenter,
                new Vector2(0f, 40f), new Vector2(820f, 44f), Snow);
            detail.fontStyle = FontStyle.Bold;
            TextButton(card, font, "NEXT LEVEL", new Vector2(0f, -60f), new Vector2(360f, 72f),
                ElectricBlue).onClick.AddListener(() => game.NextLevel());
            TextButton(card, font, "REPLAY", new Vector2(-190f, -170f), new Vector2(340f, 66f),
                Slate).onClick.AddListener(() => game.RetryLevel());
            TextButton(card, font, "GARAGE", new Vector2(190f, -170f), new Vector2(340f, 66f),
                Slate).onClick.AddListener(ShowGarage);
            foreach (string n in new[] { "NEXT LEVEL", "REPLAY", "GARAGE" })
            {
                Text t = card.Find(n + "/Label").GetComponent<Text>();
                t.fontStyle = FontStyle.Bold;
                t.fontSize = 24;
                t.color = Snow;
            }
            foreach (string n in new[] { "REPLAY", "GARAGE" })
            {
                Outline outline = card.Find(n).gameObject.AddComponent<Outline>();
                outline.effectColor = Hex("3B4861");
                outline.effectDistance = new Vector2(2f, -2f);
            }
            victory.SetActive(false);
        }

        private void BuildFail()
        {
            fail = Panel(safe, "Fail", ObsidianDeep);
            RectTransform card = StretchCard(fail.transform, "Card");
            Label(card, "Title", "FAILED  /  CRASHED", font, 44, TextAnchor.MiddleCenter,
                new Vector2(0f, 150f), new Vector2(700f, 60f), Snow).fontStyle = FontStyle.Bold;
            Label(card, "Reason", "OFF THE ROAD", font, 22, TextAnchor.MiddleCenter,
                new Vector2(0f, 92f), new Vector2(700f, 36f), Hex("F87171"));
            Label(card, "Detail", "", font, 20, TextAnchor.MiddleCenter,
                new Vector2(0f, 52f), new Vector2(540f, 34f), Silver);
            TextButton(card, font, "RETRY", new Vector2(0f, -30f), new Vector2(340f, 76f),
                ElectricBlue).onClick.AddListener(() => game.RetryLevel());
            TextButton(card, font, "LEVELS", new Vector2(0f, -130f), new Vector2(340f, 64f),
                Slate).onClick.AddListener(() => game.ReturnToMenu());
            card.Find("RETRY/Label").GetComponent<Text>().fontStyle = FontStyle.Bold;
            fail.SetActive(false);
        }

        private void BuildStuck()
        {
            stuck = Panel(safe, "Stuck", ObsidianDeep);
            RectTransform card = StretchCard(stuck.transform, "Card");
            Label(card, "Title", "NEED A BOOST?", font, 34, TextAnchor.MiddleCenter,
                new Vector2(0f, 160f), new Vector2(560f, 46f), Snow);
            TextButton(card, font, "WATCH AD  •  SUPER-FLAP", new Vector2(0f, 70f), new Vector2(480f, 56f),
                Crimson).onClick.AddListener(() => game.RequestReward(RewardedPlacement.ExtraWingCharge));
            TextButton(card, font, "WATCH AD  •  HINT", new Vector2(0f, 0f), new Vector2(480f, 56f),
                Crimson).onClick.AddListener(() => game.RequestReward(RewardedPlacement.TrajectoryHint));
            TextButton(card, font, "WATCH AD  •  SKIP LEVEL", new Vector2(0f, -70f), new Vector2(480f, 56f),
                Crimson).onClick.AddListener(() => game.RequestReward(RewardedPlacement.SkipLevel));
            TextButton(card, font, "CLOSE", new Vector2(0f, -150f), new Vector2(220f, 52f),
                new Color(0.2f, 0.3f, 0.45f)).onClick.AddListener(() => ShowStuck(false));
            stuck.SetActive(false);
        }

        public static GameObject Panel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = WhiteSprite();
            img.color = color;
            img.raycastTarget = color.a > 0.05f;
            return go;
        }

        public static RectTransform StretchCard(Transform parent, string name)
        {
            RectTransform rt = Card(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero);
            rt.anchorMin = new Vector2(0.04f, 0.05f);
            rt.anchorMax = new Vector2(0.96f, 0.95f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            Image img = go.AddComponent<Image>();
            Round(img, name.Contains("Card") ? PanelSprite : CardSprite);
            img.color = Carbon;
            return rt;
        }

        public static Text Label(Transform parent, string name, string text, Font font, int size,
            TextAnchor align, Vector2 pos, Vector2 dim, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dim;
            Text label = go.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        public static Button CornerButton(Transform parent, Font font, string text, Vector2 anchor, Vector2 pos,
            Vector2 dim, Color color)
        {
            Button btn = TextButton(parent, font, text, pos, dim, color);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            return btn;
        }

        public static Button TextButton(Transform parent, Font font, string text, Vector2 pos, Vector2 dim, Color color)
        {
            GameObject go = new GameObject(text);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dim;
            Image img = go.AddComponent<Image>();
            Round(img, ButtonSprite);
            img.color = color;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            Label(go.transform, "Label", text, font, 20, TextAnchor.MiddleCenter, Vector2.zero, dim, Color.white);
            return btn;
        }

        public static Toggle ToggleRow(Transform parent, Font font, string text, Vector2 pos)
        {
            GameObject go = new GameObject(text);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(720f, 48f);
            Toggle toggle = go.AddComponent<Toggle>();
            GameObject bg = new GameObject("Box");
            bg.transform.SetParent(go.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(0f, 0.5f);
            bgRt.anchoredPosition = new Vector2(24f, 0f);
            bgRt.sizeDelta = new Vector2(48f, 48f);
            Image bgImg = bg.AddComponent<Image>();
            Round(bgImg, CardSprite);
            bgImg.color = Hairline;
            GameObject check = new GameObject("Check");
            check.transform.SetParent(bg.transform, false);
            RectTransform ck = check.AddComponent<RectTransform>();
            ck.anchorMin = Vector2.zero;
            ck.anchorMax = Vector2.one;
            ck.offsetMin = new Vector2(6f, 6f);
            ck.offsetMax = new Vector2(-6f, -6f);
            Image ckImg = check.AddComponent<Image>();
            Round(ckImg, CardSprite);
            ckImg.color = Cyan;
            toggle.targetGraphic = bgImg;
            toggle.graphic = ckImg;
            toggle.isOn = false;
            Label(go.transform, "Caption", text, font, 22, TextAnchor.MiddleLeft,
                new Vector2(40f, 0f), new Vector2(640f, 44f), Snow);
            return toggle;
        }

        private static RectTransform Bar(Transform parent, string name, bool top)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.sizeDelta = new Vector2(0f, 110f);
            rt.anchoredPosition = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = WhiteSprite();
            img.color = new Color(0x0A / 255f, 0x0D / 255f, 0x12 / 255f, 0.86f);
            img.raycastTarget = false;
            return rt;
        }

        private static Sprite panelSprite, cardSprite, buttonSprite, pillSprite;
        private static Sprite LoadUi(string name)
        {
            Sprite sp = Resources.Load<Sprite>("RivetArt/" + name);
            return sp != null ? sp : WhiteSprite();
        }
        public static Sprite PanelSprite => panelSprite != null ? panelSprite : (panelSprite = LoadUi("ui_panel_rounded"));
        public static Sprite CardSprite => cardSprite != null ? cardSprite : (cardSprite = LoadUi("ui_card_rounded"));
        public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite : (buttonSprite = LoadUi("ui_button_rounded"));
        public static Sprite PillSprite => pillSprite != null ? pillSprite : (pillSprite = LoadUi("ui_pill_rounded"));
        public static void Round(Image img, Sprite sprite)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        private static Sprite uiWhite;
        public static Sprite WhiteSprite()
        {
            if (uiWhite != null) return uiWhite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            uiWhite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            return uiWhite;
        }
    }
}

namespace ProjectRivet
{
    public sealed class HoldRelay : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action Down;
        public System.Action Up;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { Down?.Invoke(); }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { Up?.Invoke(); }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { Up?.Invoke(); }
    }

    // Fluid virtual thumbstick. Tracks its own pointerId so a second finger tapping to jump never steals it.
    public sealed class RivetThumbstick : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        public RectTransform Knob;
        public float Radius = 70f;
        public System.Action<float> Changed;
        private int activePointer = int.MinValue;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
        {
            if (activePointer != int.MinValue) return;
            activePointer = e.pointerId;
            Move(e);
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e.pointerId != activePointer) return;
            Move(e);
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e.pointerId != activePointer) return;
            activePointer = int.MinValue;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
            Changed?.Invoke(0f);
        }

        private void OnDisable()
        {
            activePointer = int.MinValue;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
            Changed?.Invoke(0f);
        }

        private void Move(UnityEngine.EventSystems.PointerEventData e)
        {
            RectTransform rt = (RectTransform)transform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out local)) return;
            float x = Mathf.Clamp(local.x / Mathf.Max(1f, Radius), -1f, 1f);
            if (Knob != null) Knob.anchoredPosition = new Vector2(x * Radius, 0f);
            float mag = Mathf.Abs(x);
            float steer = mag < 0.10f ? 0f : Mathf.Sign(x) * (mag - 0.10f) / 0.90f;
            Changed?.Invoke(steer);
        }
    }
}
