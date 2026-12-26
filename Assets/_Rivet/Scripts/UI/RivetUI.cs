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
        private Text muteLabel;
        private Text missionLabel, missionCallout, controlOverlay, hintStrip, pointerLabel;
        private RectTransform pointerRt;
        private GameObject controlCard;
        private Image[] garagePreviews;
        private AgeTermsGate gate;
        public AdOverlayUI Ads { get; private set; }

        public static readonly Color Obsidian = Hex("EAF6FF");
        public static readonly Color Carbon = Hex("FFFFFF");
        public static readonly Color Slate = Hex("3D7EA6");
        public static readonly Color Hairline = Hex("B7C6D4");
        public static readonly Color Snow = Hex("1B2836");
        public static readonly Color Silver = Hex("3E5163");
        public static readonly Color Crimson = Hex("E31937");
        public static readonly Color Cyan = Hex("0B7EA8");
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
        }

        public void ShowVictory(int stars, int coins, int wallet)
        {
            HidePlayUi();
            victory.SetActive(true);
            victory.transform.Find("Card/Stars").GetComponent<Text>().text =
                new string('★', stars) + new string('☆', 3 - stars);
            victory.transform.Find("Card/Detail").GetComponent<Text>().text =
                "Coins this run: " + coins + "    Wallet: " + wallet;
        }

        public void ShowFail(int attempts)
        {
            HidePlayUi();
            fail.SetActive(true);
            fail.transform.Find("Card/Detail").GetComponent<Text>().text =
                "Attempts: " + attempts + (attempts >= 2 ? "  •  Skip is available" : "");
        }

        public void ShowStuck(bool show) => stuck.SetActive(show);

        public void SetNotice(string text)
        {
            if (hudNotice != null) hudNotice.text = text ?? "";
        }

        public void RefreshHud(string title, string status, int coins, int total, float battery, bool muted)
        {
            if (hudTitle != null) hudTitle.text = title;
            if (hudStatus != null) hudStatus.text = status;
            if (hudCoins != null) hudCoins.text = "COINS  " + coins + "/" + total;
            if (batteryFill != null) batteryFill.fillAmount = Mathf.Clamp01(battery);
            if (batteryLabel != null) batteryLabel.text = "WING  " + Mathf.RoundToInt(battery * 100f) + "%";
            if (muteLabel != null) muteLabel.text = muted ? "UNMUTE" : "MUTE";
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
            scaler.referenceResolution = new Vector2(1920f, 1080f);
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
            if (Time.frameCount % 20 == 0)
            {
                ApplySafeArea();
                ApplyOrientationScale();
            }
        }

        private void ApplyOrientationScale()
        {
            if (scaler == null) return;
            bool portrait = Screen.height >= Screen.width;
            scaler.referenceResolution = portrait ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = portrait ? 0f : 1f;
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
            hudTitle = Label(top, "Title", "FLAP N CHARGE", font, 28, TextAnchor.MiddleLeft,
                new Vector2(-620f, 18f), new Vector2(700f, 36f), Snow);
            hudStatus = Label(top, "Status", "SWITCHES  0/0", font, 20, TextAnchor.MiddleLeft,
                new Vector2(-620f, -18f), new Vector2(700f, 30f), Cyan);
            hudCoins = Label(top, "Coins", "COINS  0/0", font, 20, TextAnchor.MiddleRight,
                new Vector2(520f, 16f), new Vector2(280f, 30f), Snow);
            batteryLabel = Label(top, "Battery Label", "WING  100%", font, 18, TextAnchor.MiddleRight,
                new Vector2(520f, -16f), new Vector2(280f, 26f), Cyan);
            missionLabel = Label(hud.transform, "Mission Dist", "HYPERCHARGER  •  --", font, 20,
                TextAnchor.MiddleCenter, new Vector2(0f, 300f), new Vector2(720f, 32f), Crimson);
            missionCallout = Label(hud.transform, "Mission Callout", "MISSION: REACH THE HYPERCHARGER!", font, 28,
                TextAnchor.MiddleCenter, new Vector2(0f, 240f), new Vector2(900f, 44f), Snow);
            GameObject ptr = new GameObject("Goal Pointer");
            ptr.transform.SetParent(hud.transform, false);
            pointerRt = ptr.AddComponent<RectTransform>();
            pointerRt.sizeDelta = new Vector2(54f, 54f);
            Image ptrImg = ptr.AddComponent<Image>();
            ptrImg.sprite = WhiteSprite();
            ptrImg.color = Crimson;
            pointerLabel = Label(ptr.transform, "Arrow", "➤", font, 28, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(54f, 54f), Snow);
            ptr.SetActive(false);
            GameObject barBg = new GameObject("Battery Bg");
            barBg.transform.SetParent(top, false);
            RectTransform bgRt = barBg.AddComponent<RectTransform>();
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(0f, -42f);
            bgRt.sizeDelta = new Vector2(420f, 12f);
            Image bg = barBg.AddComponent<Image>();
            bg.sprite = WhiteSprite();
            bg.color = Slate;
            GameObject fillGo = new GameObject("Battery Fill");
            fillGo.transform.SetParent(barBg.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            batteryFill = fillGo.AddComponent<Image>();
            batteryFill.sprite = WhiteSprite();
            batteryFill.color = Cyan;
            batteryFill.type = Image.Type.Filled;
            batteryFill.fillMethod = Image.FillMethod.Horizontal;
            batteryFill.fillAmount = 1f;

            hudNotice = Label(hud.transform, "Notice", "", font, 22, TextAnchor.MiddleCenter,
                new Vector2(0f, 360f), new Vector2(900f, 40f), Snow);

            Button mute = CornerButton(hud.transform, font, "MUTE", new Vector2(1f, 1f), new Vector2(-90f, -140f),
                new Vector2(150f, 56f), Slate);
            muteLabel = mute.GetComponentInChildren<Text>();
            mute.onClick.AddListener(() => game.ToggleMute());
            CornerButton(hud.transform, font, "PAUSE", new Vector2(1f, 1f), new Vector2(-250f, -140f),
                new Vector2(150f, 56f), Slate).onClick.AddListener(() => game.TogglePause());
            CornerButton(hud.transform, font, "RETRY", new Vector2(1f, 1f), new Vector2(-410f, -140f),
                new Vector2(150f, 56f), Slate).onClick.AddListener(() => game.RetryLevel());
            CornerButton(hud.transform, font, "?", new Vector2(0f, 1f), new Vector2(70f, -140f),
                new Vector2(64f, 48f), Crimson).onClick.AddListener(() => ShowControlOverlay(true));
            CornerButton(hud.transform, font, "STUCK?", new Vector2(0f, 0f), new Vector2(120f, 70f),
                new Vector2(180f, 52f), Crimson).onClick.AddListener(() => ShowStuck(true));
            hintStrip = Label(hud.transform, "Hint", ControlHint(false),
                font, 18, TextAnchor.MiddleCenter, new Vector2(0f, -430f), new Vector2(1100f, 30f), Snow);
            controlCard = Panel(hud.transform, "Control Overlay", new Color(1f, 1f, 1f, 0.88f));
            controlOverlay = Label(controlCard.transform, "Controls", ControlHint(true),
                font, 26, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(980f, 120f), Snow);
            hud.SetActive(false);
        }

        public void ShowMissionCallout(bool show)
        {
            if (missionCallout != null) missionCallout.gameObject.SetActive(show);
        }

        public void ShowControlOverlay(bool show)
        {
            if (controlCard != null) controlCard.SetActive(show);
            if (hintStrip != null) hintStrip.text = ControlHint(false);
            if (controlOverlay != null) controlOverlay.text = ControlHint(true);
        }

        public static string ControlHint(bool multiline)
        {
            if (Application.isMobilePlatform)
                return multiline
                    ? "Drag anywhere to aim & fling\nTap to flap"
                    : "Drag anywhere to aim & fling  •  Tap to flap";
            return multiline
                ? "Click & drag anywhere to aim, release to fling\nPress SPACE to flap"
                : "Click & drag anywhere to aim, release to fling  •  Press SPACE to flap";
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
            float y = Mathf.Clamp(viewport.y, 0.12f, 0.88f);
            pointerRt.anchorMin = pointerRt.anchorMax = new Vector2(x, y);
            pointerRt.anchoredPosition = Vector2.zero;
            float ang = Mathf.Atan2(viewport.y - 0.5f, viewport.x - 0.5f) * Mathf.Rad2Deg;
            pointerRt.localRotation = Quaternion.Euler(0f, 0f, ang);
        }

        private void BuildMenu()
        {
            menu = Panel(safe, "Level Select", new Color(0.78f, 0.91f, 0.98f, 0.88f));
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
            TextButton(card, font, "PLAY", new Vector2(160f, -420f), new Vector2(240f, 64f),
                Crimson).onClick.AddListener(() => game.StartLevel(SaveData.UnlockedLevel));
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

        private void BuildGarage()
        {
            garage = Panel(safe, "Garage", new Color(0.78f, 0.91f, 0.98f, 0.90f));
            RectTransform card = StretchCard(garage.transform, "Garage Card");
            Label(card, "Title", "EV SHOWROOM", font, 40, TextAnchor.MiddleCenter,
                new Vector2(0f, 400f), new Vector2(800f, 50f), Snow);
            garagePreviews = new Image[CarCatalog.All.Length];
            for (int i = 0; i < CarCatalog.All.Length; i++)
            {
                int id = i;
                CarStats stats = CarCatalog.Get(i);
                float y = 230f - i * 195f;
                RectTransform slot = Card(card, "Car " + i, new Vector2(0.5f, 0.5f), new Vector2(860f, 180f));
                slot.anchoredPosition = new Vector2(0f, y);
                GameObject preview = new GameObject("Preview");
                preview.transform.SetParent(slot, false);
                RectTransform pr = preview.AddComponent<RectTransform>();
                pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
                pr.anchoredPosition = new Vector2(-250f, 8f);
                pr.sizeDelta = new Vector2(280f, 140f);
                Image img = preview.AddComponent<Image>();
                img.preserveAspect = true;
                img.sprite = game.GetArt(stats.BodySprite);
                garagePreviews[i] = img;
                Label(slot, "Name", stats.Name, font, 24, TextAnchor.MiddleLeft,
                    new Vector2(40f, 58f), new Vector2(280f, 32f), Snow);
                Label(slot, "Blurb", stats.Blurb, font, 15, TextAnchor.MiddleLeft,
                    new Vector2(40f, 22f), new Vector2(300f, 40f), Silver);
                Label(slot, "Stats", StatLine(stats), font, 14, TextAnchor.MiddleLeft,
                    new Vector2(40f, -28f), new Vector2(320f, 36f), Cyan);
                TextButton(slot, font, "SELECT", new Vector2(300f, 40f), new Vector2(170f, 40f),
                    Crimson).onClick.AddListener(() => game.SelectCar(id));
                TextButton(slot, font, "UNLOCK COINS", new Vector2(300f, -8f), new Vector2(190f, 36f),
                    Slate).onClick.AddListener(() => game.UnlockCarWithCoins(id));
                TextButton(slot, font, "TEST REWARDED AD", new Vector2(300f, -52f), new Vector2(210f, 36f),
                    Hairline).onClick.AddListener(() => game.UnlockCarWithAd(id));
            }
            TextButton(card, font, "TEST REMOVE ADS", new Vector2(-180f, -420f), new Vector2(280f, 58f),
                Hairline).onClick.AddListener(() => game.ToggleRemoveAds());
            TextButton(card, font, "BACK", new Vector2(180f, -420f), new Vector2(220f, 58f),
                Slate).onClick.AddListener(ShowMenu);
            garage.SetActive(false);
        }

        private static string StatLine(CarStats stats)
        {
            int flap = Mathf.RoundToInt(stats.FlapImpulse / 4.5f * 100f);
            int bat = Mathf.RoundToInt(stats.BatteryMax / 1.9f * 100f);
            int handle = Mathf.RoundToInt(stats.GroundSpeed / 2.7f * 100f);
            return "FLAP " + flap + "   BATTERY " + bat + "   HANDLING " + handle;
        }

        private void RefreshGarage()
        {
            if (garagePreviews == null) return;
            for (int i = 0; i < garagePreviews.Length; i++)
            {
                if (garagePreviews[i] == null) continue;
                garagePreviews[i].sprite = game.GetArt(CarCatalog.Get(i).BodySprite);
                garagePreviews[i].color = SaveData.IsCarUnlocked(i) ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private void BuildPause()
        {
            pause = Panel(safe, "Pause", new Color(0.78f, 0.91f, 0.98f, 0.82f));
            RectTransform card = StretchCard(pause.transform, "Card");
            Label(card, "Title", "PAUSED", font, 40, TextAnchor.MiddleCenter,
                new Vector2(0f, 120f), new Vector2(400f, 50f), Snow);
            TextButton(card, font, "RESUME", new Vector2(0f, 30f), new Vector2(260f, 58f),
                Crimson).onClick.AddListener(() => game.TogglePause());
            TextButton(card, font, "LEVEL SELECT", new Vector2(0f, -50f), new Vector2(260f, 58f),
                Slate).onClick.AddListener(() => game.ReturnToMenu());
            TextButton(card, font, "GARAGE", new Vector2(0f, -130f), new Vector2(260f, 58f),
                Slate).onClick.AddListener(ShowGarage);
            pause.SetActive(false);
        }

        private void BuildVictory()
        {
            victory = Panel(safe, "Victory", new Color(0.78f, 0.91f, 0.98f, 0.90f));
            RectTransform card = StretchCard(victory.transform, "Card");
            Label(card, "Title", "CHARGE COMPLETE!", font, 38, TextAnchor.MiddleCenter,
                new Vector2(0f, 160f), new Vector2(580f, 50f), Snow);
            Label(card, "Stars", "★★★", font, 42, TextAnchor.MiddleCenter,
                new Vector2(0f, 90f), new Vector2(400f, 50f), new Color(1f, 0.86f, 0.3f));
            Label(card, "Detail", "", font, 22, TextAnchor.MiddleCenter,
                new Vector2(0f, 30f), new Vector2(560f, 40f), Silver);
            TextButton(card, font, "NEXT LEVEL", new Vector2(0f, -50f), new Vector2(280f, 58f),
                Crimson).onClick.AddListener(() => game.NextLevel());
            TextButton(card, font, "RETRY", new Vector2(-150f, -140f), new Vector2(200f, 52f),
                Slate).onClick.AddListener(() => game.RetryLevel());
            TextButton(card, font, "GARAGE", new Vector2(150f, -140f), new Vector2(200f, 52f),
                Slate).onClick.AddListener(ShowGarage);
            victory.SetActive(false);
        }

        private void BuildFail()
        {
            fail = Panel(safe, "Fail", new Color(0.98f, 0.90f, 0.88f, 0.90f));
            RectTransform card = StretchCard(fail.transform, "Card");
            Label(card, "Title", "TRY ANOTHER LINE", font, 36, TextAnchor.MiddleCenter,
                new Vector2(0f, 140f), new Vector2(560f, 50f), Snow);
            Label(card, "Detail", "", font, 22, TextAnchor.MiddleCenter,
                new Vector2(0f, 70f), new Vector2(540f, 40f), Silver);
            TextButton(card, font, "RETRY", new Vector2(0f, -10f), new Vector2(260f, 58f),
                Crimson).onClick.AddListener(() => game.RetryLevel());
            TextButton(card, font, "STUCK?", new Vector2(0f, -90f), new Vector2(260f, 52f),
                Crimson).onClick.AddListener(() => { fail.SetActive(false); ShowStuck(true); });
            TextButton(card, font, "LEVEL SELECT", new Vector2(0f, -160f), new Vector2(260f, 52f),
                Slate).onClick.AddListener(() => game.ReturnToMenu());
            fail.SetActive(false);
        }

        private void BuildStuck()
        {
            stuck = Panel(safe, "Stuck", new Color(0.78f, 0.91f, 0.98f, 0.92f));
            RectTransform card = StretchCard(stuck.transform, "Card");
            Label(card, "Title", "NEED A BOOST?", font, 34, TextAnchor.MiddleCenter,
                new Vector2(0f, 160f), new Vector2(560f, 46f), Snow);
            TextButton(card, font, "TEST REWARDED AD  •  SUPER-FLAP", new Vector2(0f, 70f), new Vector2(480f, 56f),
                Crimson).onClick.AddListener(() => game.RequestReward(RewardedPlacement.ExtraWingCharge));
            TextButton(card, font, "TEST REWARDED AD  •  HINT", new Vector2(0f, 0f), new Vector2(480f, 56f),
                Crimson).onClick.AddListener(() => game.RequestReward(RewardedPlacement.TrajectoryHint));
            TextButton(card, font, "TEST REWARDED AD  •  SKIP", new Vector2(0f, -70f), new Vector2(480f, 56f),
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
            img.sprite = WhiteSprite();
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
            img.sprite = WhiteSprite();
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
            bgImg.sprite = WhiteSprite();
            bgImg.color = Hairline;
            GameObject check = new GameObject("Check");
            check.transform.SetParent(bg.transform, false);
            RectTransform ck = check.AddComponent<RectTransform>();
            ck.anchorMin = Vector2.zero;
            ck.anchorMax = Vector2.one;
            ck.offsetMin = new Vector2(6f, 6f);
            ck.offsetMax = new Vector2(-6f, -6f);
            Image ckImg = check.AddComponent<Image>();
            ckImg.sprite = WhiteSprite();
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
            img.color = new Color(1f, 1f, 1f, 0.90f);
            return rt;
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
