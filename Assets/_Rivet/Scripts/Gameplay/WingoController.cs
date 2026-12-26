// Snappy flap / slingshot controls. Space or tap always flaps, even from a standstill.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ProjectRivet
{
    public sealed class WingoController : MonoBehaviour
    {
        private GameManager director;
        public Rigidbody Body { get; private set; }
        private CarRig rig;
        private Camera view;
        private CarStats stats;
        private bool pointerAiming;
        private Vector2 pointerStart;
        private float aimDegrees = 52f;
        public int Facing { get; private set; } = 1;
        private float lastLaunch = -2f;
        private float lastFlap = -2f;
        private bool frozen;
        private float energy = 1f;
        private float squash = 1f;
        private bool moved;
        private const float LaunchDelay = 0.18f;
        private const float FlapCooldown = 0.11f;

        public float Energy => stats == null ? energy : energy / Mathf.Max(0.01f, stats.BatteryMax);
        public float RawEnergy => energy;
        public bool Frozen => frozen;
        public bool HasMoved => moved;

        public void Setup(GameManager game, Rigidbody rigid, CarRig carRig, Camera camera, CarStats carStats)
        {
            director = game;
            Body = rigid;
            rig = carRig;
            view = camera;
            stats = carStats;
            energy = stats.BatteryMax;
        }

        public void Setup(FirstFlightGame game, Rigidbody rigid, Transform left, Transform right, Camera camera)
        {
            Body = rigid;
            view = camera;
        }

        public bool IsGrounded()
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.38f;
                Vector3 origin = transform.position + new Vector3(x, -0.18f, 0f);
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.36f, 1 << GameManager.SolidLayer)
                    && hit.normal.y > 0.40f)
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (frozen || director == null || !director.IsActive) return;
            Keyboard kb = Keyboard.current;
            bool grounded = IsGrounded();
            bool canLaunch = grounded && Time.time - lastLaunch > LaunchDelay;
            ReadPointer(out bool down, out bool up, out bool held, out Vector2 pointer, out int pointerId);

            if (down && canLaunch && !PointerOverUi(pointerId))
            {
                pointerStart = pointer;
                pointerAiming = true;
            }
            if (pointerAiming && held)
            {
                Vector2 drag = pointer - pointerStart;
                if (drag.sqrMagnitude > 120f)
                {
                    Vector2 fling = -drag;
                    aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Abs(fling.y), Mathf.Max(1f, Mathf.Abs(fling.x)))
                        * Mathf.Rad2Deg, 18f, 78f);
                    if (Mathf.Abs(fling.x) > 12f) Face(fling.x > 0f ? 1 : -1);
                }
            }
            if (up && pointerAiming)
            {
                Vector2 delta = pointer - pointerStart;
                pointerAiming = false;
                if (canLaunch && delta.magnitude > 24f)
                {
                    Vector2 fling = -delta;
                    aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Max(8f, Mathf.Abs(fling.y)), Mathf.Max(1f, Mathf.Abs(fling.x)))
                        * Mathf.Rad2Deg, 18f, 78f);
                    if (Mathf.Abs(fling.x) > 10f) Face(fling.x > 0f ? 1 : -1);
                    float power = Mathf.Clamp(delta.magnitude / 160f, 0.55f, 1.35f);
                    Launch(power);
                }
                else if (!grounded) TryFlap();
            }

            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                if (grounded && canLaunch)
                {
                    Face(1);
                    aimDegrees = 50f;
                    Launch(1f);
                }
                else TryFlap();
            }
            else if (!grounded && !pointerAiming &&
                     ((up && !PointerOverUi(pointerId)) ||
                      (down && !PointerOverUi(pointerId) && Application.isMobilePlatform)))
            {
                TryFlap();
            }

            bool flapping = Time.time - lastFlap < 0.2f;
            CarVisualBuilder.AnimateDoors(rig, flapping, Time.time);
            CarVisualBuilder.SpinWheels(rig, Body != null ? Body.linearVelocity.x : 0f);
            CarVisualBuilder.PulseLights(rig, director.IsWon);

            squash = Mathf.Lerp(squash, 1f, Time.deltaTime * 9f);
            if (rig != null && rig.BodyVisual != null)
                rig.BodyVisual.localScale = new Vector3(GetBaseScaleX() * Facing, GetBaseScaleY() * squash, 1f);

            float previewPower = 1f;
            if (pointerAiming)
            {
                ReadPointer(out _, out _, out _, out Vector2 live, out _);
                previewPower = Mathf.Clamp((live - pointerStart).magnitude / 160f, 0.55f, 1.35f);
            }
            Vector2 preview = LaunchVector(previewPower);
            director.Aim(transform.position + new Vector3(0f, 0.2f, 0f), preview, grounded && canLaunch);

            if (!moved && Body != null && Body.linearVelocity.sqrMagnitude > 0.35f)
            {
                moved = true;
                director.NotifyPlayerMoved();
            }
        }

        private float baseScaleX = -1f, baseScaleY = -1f;
        private float GetBaseScaleX()
        {
            if (baseScaleX < 0f && rig != null && rig.BodyVisual != null)
                baseScaleX = Mathf.Abs(rig.BodyVisual.localScale.x);
            return baseScaleX < 0f ? 1f : baseScaleX;
        }
        private float GetBaseScaleY()
        {
            if (baseScaleY < 0f && rig != null && rig.BodyVisual != null)
                baseScaleY = Mathf.Abs(rig.BodyVisual.localScale.y);
            return baseScaleY < 0f ? 1f : baseScaleY;
        }

        private void FixedUpdate()
        {
            if (frozen || director == null || !director.IsActive || Body == null) return;
            bool grounded = IsGrounded();
            Vector3 velocity = Body.linearVelocity;
            if (grounded) RefillFull();
            else energy = Mathf.Min(stats.BatteryMax, energy + Time.fixedDeltaTime * 0.08f * stats.BatteryMax);

            // Keep the EV upright and controllable.
            float tilt = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
            Body.angularVelocity = new Vector3(0f, 0f, -tilt * 0.18f);
            Body.linearVelocity = velocity;
        }

        private Vector2 LaunchVector(float power)
        {
            float radians = aimDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians) * Facing, Mathf.Sin(radians)) * stats.LaunchSpeed * power;
        }

        private void Launch(float power)
        {
            if (!IsGrounded() || Time.time - lastLaunch < LaunchDelay) return;
            lastLaunch = Time.time;
            Vector2 shot = LaunchVector(power);
            Body.linearVelocity = new Vector3(shot.x, shot.y, 0f);
            squash = 0.74f;
            RivetAudio.Instance?.PlayLaunch();
            JuiceFx.Dust(transform.position);
            MarkMoved();
        }

        public void TryFlap()
        {
            if (frozen || Time.time - lastFlap < FlapCooldown) return;
            if (energy < 0.02f) energy = stats.BatteryMax * 0.18f;
            lastFlap = Time.time;
            Vector3 v = Body.linearVelocity;
            v.y = Mathf.Max(v.y, 0.15f) + stats.FlapImpulse;
            v.x += Facing * 1.55f;
            Body.linearVelocity = v;
            energy = Mathf.Max(0.08f, energy - 0.045f * stats.BatteryMax);
            squash = 1.16f;
            RivetAudio.Instance?.PlayFlap();
            JuiceFx.Puff(transform.position + Vector3.up * 0.2f);
            MarkMoved();
        }

        public void SuperFlap()
        {
            RefillFull();
            TryFlap();
            Vector3 v = Body.linearVelocity;
            v.y += stats.FlapImpulse * 0.45f;
            Body.linearVelocity = v;
        }

        public void RefillFull()
        {
            if (stats != null) energy = stats.BatteryMax;
        }

        public void RefillBattery(float amount, bool fromPad)
        {
            if (fromPad) RefillFull();
            else if (stats != null) energy = Mathf.Min(stats.BatteryMax, energy + amount * stats.BatteryMax);
        }

        public void ApplyOrbBoost()
        {
            RefillFull();
            Vector3 v = Body.linearVelocity;
            v.y = Mathf.Max(v.y, 0f) + 2.4f;
            v.x += Facing * 1.2f;
            Body.linearVelocity = v;
            JuiceFx.Arc(transform.position);
        }

        public void NotifyBounce(bool spring)
        {
            squash = spring ? 0.68f : 0.82f;
            if (!spring) RivetAudio.Instance?.PlayBounce();
        }

        public void Face(int dir) => Facing = dir >= 0 ? 1 : -1;

        public void Respawn(Vector3 at)
        {
            frozen = false;
            if (Body == null) return;
            Body.isKinematic = false;
            transform.position = at;
            transform.rotation = Quaternion.identity;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            RefillFull();
        }

        public void Freeze()
        {
            frozen = true;
            if (Body == null) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
        }

        private void MarkMoved()
        {
            if (moved) return;
            moved = true;
            director?.NotifyPlayerMoved();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (frozen) return;
            if (collision.relativeVelocity.magnitude > 2.2f)
            {
                squash = 0.78f;
                JuiceFx.Dust(transform.position);
                if (collision.collider.GetComponent<PinballBumper>() == null &&
                    collision.collider.GetComponent<SpringPad>() == null)
                    RivetAudio.Instance?.PlayBounce();
            }
            if (collision.collider.gameObject.layer == GameManager.SolidLayer) RefillFull();
        }

        private static void ReadPointer(out bool down, out bool up, out bool held, out Vector2 pointer, out int id)
        {
            down = up = held = false;
            pointer = Vector2.zero;
            id = -1;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                var touch = Touchscreen.current.primaryTouch;
                pointer = touch.position.ReadValue();
                down = touch.press.wasPressedThisFrame;
                held = true;
                id = touch.touchId.ReadValue();
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                up = true;
                pointer = Touchscreen.current.primaryTouch.position.ReadValue();
                id = Touchscreen.current.primaryTouch.touchId.ReadValue();
            }
            else if (Mouse.current != null)
            {
                down = Mouse.current.leftButton.wasPressedThisFrame;
                up = Mouse.current.leftButton.wasReleasedThisFrame;
                held = Mouse.current.leftButton.isPressed;
                pointer = Mouse.current.position.ReadValue();
            }
        }

        private static bool PointerOverUi(int pointerId)
        {
            if (EventSystem.current == null) return false;
            if (pointerId >= 0) return EventSystem.current.IsPointerOverGameObject(pointerId);
            return EventSystem.current.IsPointerOverGameObject();
        }
    }
}
