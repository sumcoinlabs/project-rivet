// Switches, pressure plates, energy gates, coins, and the hypercharger dock.
using UnityEngine;

namespace ProjectRivet
{
    public sealed class SwitchPad : MonoBehaviour
    {
        private GameManager game;
        private SpriteRenderer art;
        private int id;
        private bool latched;

        public int Id => id;
        public bool Latched => latched;

        public void Setup(GameManager owner, int switchId, SpriteRenderer visual)
        {
            game = owner;
            id = switchId;
            art = visual;
        }

        private void OnTriggerEnter(Collider other) => Try(other);
        private void OnTriggerStay(Collider other) => Try(other);
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.collider != null) Try(collision.collider);
        }

        private void Try(Collider other)
        {
            if (latched || other.GetComponentInParent<WingoController>() == null) return;
            latched = true;
            if (art != null) art.color = new Color(0.45f, 1f, 0.72f);
            RivetAudio.Instance?.PlayClick();
            JuiceFx.Sparkle(transform.position);
            game?.ActivateSwitch(id);
            GetComponent<SwitchBeacon>()?.SetActivated(true);
        }
    }

    public sealed class PressurePlate : MonoBehaviour
    {
        private GameManager game;
        private SpriteRenderer art;
        private int id;
        private int occupants;

        public void Setup(GameManager owner, int plateId, SpriteRenderer visual)
        {
            game = owner;
            id = plateId;
            art = visual;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<WingoController>() == null) return;
            occupants++;
            if (occupants == 1)
            {
                if (art != null) art.color = new Color(0.5f, 1f, 0.85f);
                RivetAudio.Instance?.PlayClick();
                game?.SetLink(id, true);
                GetComponent<SwitchBeacon>()?.SetActivated(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<WingoController>() == null) return;
            occupants = Mathf.Max(0, occupants - 1);
            if (occupants == 0)
            {
                if (art != null) art.color = Color.white;
                game?.SetLink(id, false);
                GetComponent<SwitchBeacon>()?.SetActivated(false);
            }
        }
    }

    public sealed class EnergyGate : MonoBehaviour
    {
        public int Link;
        private Collider col;
        private Renderer[] rends;
        private bool open;

        public void Setup(int link)
        {
            Link = link;
            col = GetComponent<Collider>();
            rends = GetComponentsInChildren<Renderer>();
            SetOpen(false);
        }

        public void SetOpen(bool value)
        {
            if (open == value) return;
            open = value;
            if (col != null) col.enabled = !value;
            if (rends != null)
            {
                foreach (Renderer r in rends)
                    if (r != null) r.enabled = !value;
            }
            if (value) RivetAudio.Instance?.PlayGate();
        }
    }

    public sealed class MiniCheckpoint : MonoBehaviour
    {
        private GameManager game;
        private SpriteRenderer art;
        private bool lit;

        public void Setup(GameManager owner, SpriteRenderer visual)
        {
            game = owner;
            art = visual;
        }

        private void OnTriggerEnter(Collider other) => Try(other);
        private void OnTriggerStay(Collider other) => Try(other);

        private void Try(Collider other)
        {
            WingoController car = other.GetComponentInParent<WingoController>();
            if (car == null) return;
            car.RefillFull();
            if (lit) return;
            lit = true;
            if (art != null) art.color = new Color(0.35f, 1f, 0.55f);
            RivetAudio.Instance?.PlayCheckpoint();
            JuiceFx.Arc(transform.position);
            game?.ActivateCheckpoint(transform.position + Vector3.up * 0.55f);
        }
    }

    public sealed class ChargeOrb : MonoBehaviour
    {
        private GameManager game;
        private float startY;
        private bool taken;

        public void Setup(GameManager owner)
        {
            game = owner;
            startY = transform.position.y;
        }

        private void Update()
        {
            transform.position = new Vector3(transform.position.x,
                startY + Mathf.Sin(Time.time * 3.4f) * 0.12f, transform.position.z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (taken) return;
            WingoController car = other.GetComponentInParent<WingoController>();
            if (car == null) return;
            taken = true;
            car.ApplyOrbBoost();
            RivetAudio.Instance?.PlayCoin();
            game?.CollectOrb(gameObject);
        }
    }

    public sealed class CoinPickup : MonoBehaviour
    {
        private GameManager game;
        private float startY;
        private bool taken;

        public void Setup(GameManager owner)
        {
            game = owner;
            startY = transform.position.y;
        }

        private void Update()
        {
            transform.position = new Vector3(transform.position.x,
                startY + Mathf.Sin(Time.time * 4f) * 0.09f, transform.position.z);
            transform.Rotate(0f, 90f * Time.deltaTime, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (taken || other.GetComponentInParent<WingoController>() == null) return;
            taken = true;
            other.GetComponentInParent<WingoController>()?.AddPickupPower();
            game?.CollectCoin(gameObject);
        }
    }

    public sealed class ChargerDock : MonoBehaviour
    {
        private GameManager game;
        private Transform cable;
        private SpriteRenderer leds;
        private bool charging;

        public void Setup(GameManager owner, Transform cableDock, SpriteRenderer ledStrip)
        {
            game = owner;
            cable = cableDock;
            leds = ledStrip;
        }

        private void Update()
        {
            if (cable != null)
            {
                float sway = charging ? 8f : 3f;
                cable.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.2f) * sway);
            }
            if (leds != null)
            {
                float pulse = 0.55f + Mathf.Sin(Time.time * (charging ? 12f : 3f)) * 0.45f;
                leds.color = charging
                    ? new Color(0.3f, 1f, 0.7f, pulse)
                    : new Color(1f, 0.85f, 0.2f, pulse);
            }
        }

        private void OnTriggerEnter(Collider other) => TryDock(other);
        private void OnTriggerStay(Collider other) => TryDock(other);

        private void TryDock(Collider other)
        {
            if (other.GetComponentInParent<WingoController>() == null) return;
            charging = true;
            game?.AttemptFinish();
        }

        public void PlayChargeFx()
        {
            charging = true;
            JuiceFx.Arc(transform.position + Vector3.up * 0.4f);
        }
    }
}

namespace ProjectRivet
{
    // Makes unactivated switches obvious: pulsing amber glow ring + bobbing chevron beacon,
    // plus a dashed link line to the gate/bridge it controls. Turns emerald when activated.
    public sealed class SwitchBeacon : MonoBehaviour
    {
        private int id;
        private bool plate;
        private bool activated;
        private SpriteRenderer ring;
        private TextMesh chevron;
        private LineRenderer link;
        private Transform target;
        private float baseChevronY = 0.95f;
        private static Sprite ringSprite;

        public void Setup(int switchId, bool isPlate)
        {
            id = switchId;
            plate = isPlate;
            baseChevronY = plate ? 0.8f : 0.95f;

            GameObject r = new GameObject("Switch glow ring");
            r.transform.SetParent(transform, false);
            r.transform.localPosition = new Vector3(0f, plate ? 0.05f : 0.1f, 0.05f);
            ring = r.AddComponent<SpriteRenderer>();
            ring.sprite = RingSprite();
            ring.sortingOrder = 11;
            float size = plate ? 1.5f : 1.25f;
            r.transform.localScale = new Vector3(size, size * (plate ? 0.55f : 1f), 1f);

            GameObject c = new GameObject("Switch beacon");
            c.transform.SetParent(transform, false);
            c.transform.localPosition = new Vector3(0f, baseChevronY, -0.05f);
            chevron = c.AddComponent<TextMesh>();
            chevron.text = "\u25BC";
            chevron.fontSize = 72;
            chevron.characterSize = 0.07f;
            chevron.anchor = TextAnchor.MiddleCenter;
            chevron.alignment = TextAlignment.Center;
            chevron.fontStyle = FontStyle.Bold;
            chevron.color = new Color(1f, 0.76f, 0.2f, 1f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                chevron.font = font;
                MeshRenderer mr = c.GetComponent<MeshRenderer>();
                if (mr != null) { mr.material = font.material; mr.sortingOrder = 40; }
            }

            GameObject l = new GameObject("Switch link line");
            l.transform.SetParent(transform, false);
            link = l.AddComponent<LineRenderer>();
            link.useWorldSpace = true;
            link.positionCount = 2;
            link.widthMultiplier = 0.06f;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) link.material = new Material(shader);
            Texture2D dash = new Texture2D(8, 1, TextureFormat.RGBA32, false);
            for (int i = 0; i < 8; i++) dash.SetPixel(i, 0, i < 5 ? Color.white : new Color(1f, 1f, 1f, 0.1f));
            dash.Apply();
            dash.wrapMode = TextureWrapMode.Repeat;
            if (link.material != null) link.material.mainTexture = dash;
            link.textureMode = LineTextureMode.Tile;
            link.sortingOrder = 10;
            link.enabled = false;
            Invoke(nameof(FindTarget), 0.05f);
        }

        private void FindTarget()
        {
            float best = float.MaxValue;
            foreach (EnergyGate gate in FindObjectsByType<EnergyGate>(FindObjectsSortMode.None))
            {
                bool match = gate.Link == id || (gate.Link <= -1 && !plate);
                if (!match) continue;
                float d = Vector3.Distance(transform.position, gate.transform.position);
                if (d < best) { best = d; target = gate.transform; }
            }
            foreach (ToggleBridge bridge in FindObjectsByType<ToggleBridge>(FindObjectsSortMode.None))
            {
                if (bridge.Link != id) continue;
                float d = Vector3.Distance(transform.position, bridge.transform.position);
                if (d < best) { best = d; target = bridge.transform; }
            }
            if (target != null && link != null) link.enabled = true;
        }

        public void SetActivated(bool on)
        {
            if (on && !activated)
                JuiceFx.FloatText(transform.position + Vector3.up * 1.2f, target != null ? "UNLOCKED!" : "SWITCH ON!",
                    new Color(0.13f, 0.77f, 0.37f));
            activated = on;
            if (chevron != null) chevron.gameObject.SetActive(!on);
        }

        private void Update()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
            Color amber = new Color(1f, 0.72f, 0.16f);
            Color green = new Color(0.13f, 0.77f, 0.37f);
            if (ring != null)
            {
                Color c = activated ? green : amber;
                c.a = activated ? 0.55f : 0.45f + 0.5f * pulse;
                ring.color = c;
                float grow = activated ? 1f : 1f + 0.08f * pulse;
                float size = (plate ? 1.5f : 1.25f) * grow;
                ring.transform.localScale = new Vector3(size, size * (plate ? 0.55f : 1f), 1f);
            }
            if (chevron != null && !activated)
            {
                Vector3 p = chevron.transform.localPosition;
                p.y = baseChevronY + Mathf.Sin(Time.time * 3.2f) * 0.12f;
                chevron.transform.localPosition = p;
            }
            if (link != null && target != null && link.enabled)
            {
                Vector3 a = transform.position + new Vector3(0f, 0.1f, 0.1f);
                Vector3 b = target.position + new Vector3(0f, 0f, 0.1f);
                link.SetPosition(0, a);
                link.SetPosition(1, b);
                Color lc = activated ? new Color(green.r, green.g, green.b, 0.9f) : new Color(amber.r, amber.g, amber.b, 0.55f + 0.3f * pulse);
                link.startColor = lc;
                link.endColor = lc;
                float len = Vector3.Distance(a, b);
                link.textureScale = new Vector2(Mathf.Max(1f, len * 1.5f), 1f);
            }
        }

        private static Sprite RingSprite()
        {
            if (ringSprite != null) return ringSprite;
            const int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.40f) / 0.07f);
                a = Mathf.Max(a, Mathf.Clamp01((0.40f - d) / 0.40f) * 0.18f);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(px);
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return ringSprite;
        }
    }
}
