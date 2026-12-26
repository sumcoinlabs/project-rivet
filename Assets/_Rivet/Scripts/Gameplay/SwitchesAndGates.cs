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
