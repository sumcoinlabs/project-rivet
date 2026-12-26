// Physics toys: springs, bumpers, conveyors, fans, seesaws, elevators, clutter, charge pads.
using UnityEngine;

namespace ProjectRivet
{
    public sealed class SpringPad : MonoBehaviour
    {
        private float last = -2f;
        private Transform visual;

        public void Setup(Transform art)
        {
            visual = art;
            if (visual != null)
            {
                restScale = visual.localScale;
                restCached = true;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            Rigidbody rb = collision.rigidbody;
            WingoController car = rb != null ? rb.GetComponent<WingoController>() : null;
            if (car == null || Time.time - last < 0.28f) return;
            last = Time.time;
            Vector3 v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(v.x * 0.85f + car.Facing * 1.4f, Mathf.Max(6.4f, v.y + 5.2f), 0f);
            car.NotifyBounce(true);
            if (visual != null) visual.localScale = new Vector3(visual.localScale.x, visual.localScale.y * 0.7f, 1f);
            RivetAudio.Instance?.PlaySpring();
            JuiceFx.Burst(transform.position, new Color(1f, 0.75f, 0.25f), 10);
        }

        private Vector3 restScale = Vector3.one;
        private bool restCached;

        private void Update()
        {
            if (visual == null) return;
            if (!restCached)
            {
                restScale = visual.localScale;
                restCached = true;
            }
            visual.localScale = Vector3.Lerp(visual.localScale, restScale, Time.deltaTime * 8f);
        }
    }

    public sealed class PinballBumper : MonoBehaviour
    {
        private float last = -2f;

        private void OnCollisionEnter(Collision collision)
        {
            Rigidbody rb = collision.rigidbody;
            if (rb == null || rb.GetComponent<WingoController>() == null || Time.time - last < 0.18f) return;
            last = Time.time;
            Vector3 outward = (collision.transform.position - transform.position);
            outward.z = 0f;
            if (outward.sqrMagnitude < 0.001f) outward = Vector3.up;
            outward.Normalize();
            rb.AddForce((outward + Vector3.up * 0.25f) * 3.4f, ForceMode.Impulse);
            rb.GetComponent<WingoController>()?.NotifyBounce(false);
            RivetAudio.Instance?.PlayBumper();
            JuiceFx.Burst(transform.position, new Color(1f, 0.35f, 0.4f), 12);
        }
    }

    public sealed class ConveyorBelt : MonoBehaviour
    {
        public float Speed = 1.6f;
        public int ReverseLink = -1;
        private float baseSpeed;

        public void Setup(float speed, int link)
        {
            Speed = speed;
            baseSpeed = speed;
            ReverseLink = link;
        }

        public void ApplyLink(bool on)
        {
            if (ReverseLink < 0) return;
            Speed = on ? -baseSpeed : baseSpeed;
        }

        private void OnCollisionStay(Collision collision)
        {
            Rigidbody rb = collision.rigidbody;
            if (rb == null || rb.GetComponent<WingoController>() == null) return;
            Vector3 v = rb.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, Speed, 8f * Time.fixedDeltaTime);
            rb.linearVelocity = v;
        }
    }

    public sealed class UpdraftFan : MonoBehaviour
    {
        public float Strength = 7f;
        private Transform blades;

        public void Setup(float strength, Transform visual)
        {
            Strength = strength;
            blades = visual;
        }

        private void Update()
        {
            // Wind stream stays upright; gently pulse its glow so the updraft reads as flowing air.
            if (blades != null)
            {
                SpriteRenderer sr = blades.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * 5f);
                    sr.color = new Color(1f, 1f, 1f, pulse);
                }
            }
        }

        private void OnTriggerStay(Collider other)
        {
            WingoController car = other.GetComponentInParent<WingoController>();
            if (car == null || car.Body == null) return;
            Vector3 v = car.Body.linearVelocity;
            v.y = Mathf.Min(v.y + Strength * Time.fixedDeltaTime, 6.4f);
            car.Body.linearVelocity = v;
        }
    }

    public sealed class SeesawRamp : MonoBehaviour
    {
        private float angle;
        private float angVel;
        private BoxCollider box;

        public void Setup()
        {
            box = GetComponent<BoxCollider>();
        }

        private void FixedUpdate()
        {
            angVel += -angle * 18f * Time.fixedDeltaTime;
            angVel *= 0.92f;
            angle = Mathf.Clamp(angle + angVel * Time.fixedDeltaTime, -22f, 22f);
            Rigidbody body = GetComponent<Rigidbody>();
            Quaternion rot = Quaternion.Euler(0f, 0f, angle);
            if (body != null) body.MoveRotation(rot);
            else transform.rotation = rot;
        }

        private void OnCollisionStay(Collision collision)
        {
            Rigidbody rb = collision.rigidbody;
            if (rb == null || rb.GetComponent<WingoController>() == null) return;
            float localX = transform.InverseTransformPoint(collision.transform.position).x;
            angVel += Mathf.Clamp(localX, -1.2f, 1.2f) * 28f * Time.fixedDeltaTime;
            if (Mathf.Abs(angle) > 16f && rb.linearVelocity.y < 1f)
            {
                Vector3 v = rb.linearVelocity;
                v.y = Mathf.Max(v.y, 3.4f + Mathf.Abs(angle) * 0.08f);
                v.x += Mathf.Sign(angle) * 1.1f;
                rb.linearVelocity = v;
            }
        }
    }

    public sealed class ElevatorPlatform : MonoBehaviour
    {
        public float Travel = 1.6f;
        public int RequireLink = -1;
        private Vector3 origin;
        private bool unlocked = true;
        private float t;

        public void Setup(float travel, int link)
        {
            Travel = travel;
            RequireLink = link;
            origin = transform.position;
            unlocked = link < 0;
        }

        public void ApplyLink(bool on)
        {
            if (RequireLink >= 0) unlocked = on;
        }

        private void FixedUpdate()
        {
            if (!unlocked) return;
            t += Time.fixedDeltaTime * 0.55f;
            float y = origin.y + (Mathf.Sin(t) * 0.5f + 0.5f) * Travel;
            Vector3 next = new Vector3(origin.x, y, origin.z);
            Vector3 delta = next - transform.position;
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null) body.MovePosition(next);
            else transform.position = next;
            Collider[] hits = Physics.OverlapBox(transform.position + Vector3.up * 0.28f,
                new Vector3(transform.localScale.x * 0.5f, 0.18f, 0.5f));
            // Carry riders via velocity matching in OnCollisionStay.
            _ = delta;
        }

        private void OnCollisionStay(Collision collision)
        {
            Rigidbody rb = collision.rigidbody;
            if (rb == null) return;
            // Approximate platform lift by matching vertical motion.
            float lift = Mathf.Cos(t) * 0.5f * Travel * 0.55f;
            Vector3 v = rb.linearVelocity;
            if (collision.contactCount > 0 && collision.GetContact(0).normal.y < -0.4f)
                v.y = Mathf.Max(v.y, lift);
            rb.linearVelocity = v;
        }
    }

    public sealed class BreakableProp : MonoBehaviour
    {
        private bool broken;

        private void OnCollisionEnter(Collision collision)
        {
            if (broken) return;
            Rigidbody rb = collision.rigidbody;
            if (rb == null || rb.GetComponent<WingoController>() == null) return;
            if (collision.relativeVelocity.magnitude < 1.6f) return;
            broken = true;
            RivetAudio.Instance?.PlayBounce();
            JuiceFx.Burst(transform.position, new Color(1f, 0.55f, 0.2f), 14);
            gameObject.SetActive(false);
        }
    }

    public sealed class ChargePad : MonoBehaviour
    {
        private void OnTriggerStay(Collider other)
        {
            WingoController car = other.GetComponentInParent<WingoController>();
            if (car != null) car.RefillFull();
        }

        private void OnCollisionStay(Collision collision)
        {
            WingoController car = collision.rigidbody != null
                ? collision.rigidbody.GetComponent<WingoController>() : null;
            if (car != null) car.RefillFull();
        }
    }

    public sealed class ToggleBridge : MonoBehaviour
    {
        public int Link;
        private Collider col;
        private Renderer[] rends;

        public void Setup(int link)
        {
            Link = link;
            col = GetComponent<Collider>();
            rends = GetComponentsInChildren<Renderer>();
            SetOpen(false);
        }

        public void ApplyLink(bool on) => SetOpen(on);

        private void SetOpen(bool on)
        {
            if (col != null) col.enabled = on;
            if (rends == null) return;
            foreach (Renderer r in rends) if (r != null) r.enabled = on;
        }
    }

    public static class JuiceFx
    {
        public static void Burst(Vector3 position, Color color, int count)
        {
            GameObject go = new GameObject("Juice burst");
            go.transform.position = position;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 1.8f;
            main.startSize = 0.10f;
            main.startColor = color;
            main.gravityModifier = 0.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) renderer.material = new Material(shader);
            ps.Emit(count);
            Object.Destroy(go, 0.8f);
        }

        // Blue-orange Raptor-style retro-thruster burst fired behind the Starship.
        public static void Thruster(Vector3 position, int facing)
        {
            Burst(position, new Color(1f, 0.55f, 0.15f, 0.95f), 12);
            GameObject go = new GameObject("Raptor thruster burst");
            go.transform.position = position;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = 0.28f;
            main.startSpeed = 3.2f;
            main.startSize = 0.16f;
            main.startColor = new Color(0.35f, 0.7f, 1f, 0.95f);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.rotation = new Vector3(0f, facing >= 0 ? -90f : 90f, 0f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) renderer.material = new Material(shader);
            ps.Emit(14);
            Object.Destroy(go, 0.7f);
        }

        public static void Dust(Vector3 position)
        {
            Burst(position + Vector3.down * 0.2f, new Color(0.75f, 0.72f, 0.65f, 0.8f), 8);
        }

        public static void Sparkle(Vector3 position)
        {
            Burst(position, new Color(1f, 0.9f, 0.35f), 10);
        }

        public static void Arc(Vector3 position)
        {
            Burst(position, new Color(0.4f, 1f, 0.85f), 16);
        }

        public static void BoostTrail(Vector3 position, int facing)
        {
            Burst(position, new Color(0.25f, 0.75f, 1f, 0.95f), 14);
            Burst(position + Vector3.up * 0.12f, new Color(0.85f, 0.97f, 1f, 0.9f), 8);
        }

        public static void FloatText(Vector3 position, string text, Color color)
        {
            GameObject go = new GameObject("Float text");
            go.transform.position = position;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null) { mr.material = font.material; mr.sortingOrder = 70; }
            }
            go.AddComponent<FloatRise>();
            Object.Destroy(go, 1.1f);
        }

        public static void Puff(Vector3 position)
        {
            Burst(position, new Color(0.8f, 0.95f, 1f, 0.7f), 6);
        }
    }
}

namespace ProjectRivet
{
    public sealed class FloatRise : MonoBehaviour
    {
        private float age;
        private TextMesh tm;
        private void Awake() { tm = GetComponent<TextMesh>(); }
        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 0.9f;
            if (tm != null && age > 0.5f)
            {
                Color c = tm.color;
                c.a = Mathf.Clamp01(1f - (age - 0.5f) / 0.6f);
                tm.color = c;
            }
        }
    }
}
