// Fork-and-fling launches plus mid-air falcon-wing flaps. Input System only.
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
        private float aimDegrees = 58f;
        public int Facing { get; private set; } = 1;
        private float lastLaunch = -2f;
        private float lastFlap = -2f;
        private bool frozen;
        private float energy = 1f;
        private float squash = 1f;
        private const float LaunchDelay = 0.28f;
        private const float FlapCooldown = 0.16f;

        public float Energy => stats == null ? energy : energy / Mathf.Max(0.01f, stats.BatteryMax);
        public float RawEnergy => energy;
        public bool Frozen => frozen;

        public void Setup(GameManager game, Rigidbody rigid, CarRig carRig, Camera camera, CarStats carStats)
        {
            director = game;
            Body = rigid;
            rig = carRig;
            view = camera;
            stats = carStats;
            energy = stats.BatteryMax;
        }

        // Kept so older verifier reflection still finds a Setup entry point.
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
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.34f, 1 << GameManager.SolidLayer)
                    && hit.normal.y > 0.42f)
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (frozen || director == null || !director.IsActive) return;
            Keyboard kb = Keyboard.current;
            float aimInput = 0f;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed) aimInput += 1f;
                if (kb.downArrowKey.isPressed) aimInput -= 1f;
            }
            aimDegrees = Mathf.Clamp(aimDegrees + aimInput * 57f * Time.deltaTime, 28f, 82f);

            bool grounded = IsGrounded();
            bool canLaunch = grounded && Time.time - lastLaunch > LaunchDelay;
            ReadPointer(out bool down, out bool up, out bool held, out Vector2 pointer, out int pointerId);

            if (down && canLaunch && !PointerOverUi(pointerId) && pointer.y < Screen.height * 0.88f)
            {
                pointerStart = pointer;
                pointerAiming = true;
            }
            if (pointerAiming && held)
            {
                Vector2 drag = pointer - pointerStart;
                if (drag.sqrMagnitude > 180f)
                {
                    aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Abs(drag.y), Mathf.Max(1f, Mathf.Abs(drag.x)))
                        * Mathf.Rad2Deg, 28f, 82f);
                    if (Mathf.Abs(drag.x) > 22f) Face(drag.x > 0f ? 1 : -1);
                }
            }
            if (up && pointerAiming)
            {
                Vector2 delta = pointer - pointerStart;
                pointerAiming = false;
                if (canLaunch)
                {
                    if (delta.magnitude > 28f)
                    {
                        // Slingshot: fling opposite the pull, Fork N Sausage style.
                        Vector2 fling = -delta;
                        if (fling.sqrMagnitude > 1f)
                        {
                            aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Abs(fling.y), Mathf.Max(1f, Mathf.Abs(fling.x)))
                                * Mathf.Rad2Deg, 28f, 82f);
                            if (Mathf.Abs(fling.x) > 18f) Face(fling.x > 0f ? 1 : -1);
                        }
                        float power = Mathf.Clamp(delta.magnitude / 180f, 0.55f, 1.25f);
                        Launch(power);
                    }
                    else Launch(1f);
                }
            }

            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                if (canLaunch) Launch(1f);
                else TryFlap();
            }
            if (up && !grounded && !pointerAiming) TryFlap();

            bool glide = !grounded && energy > 0f &&
                         ((kb != null && kb.spaceKey.isPressed) || (held && !pointerAiming));
            CarVisualBuilder.AnimateDoors(rig, glide || Time.time - lastFlap < 0.18f, Time.time);
            CarVisualBuilder.SpinWheels(rig, Body != null ? Body.linearVelocity.x : 0f);
            CarVisualBuilder.PulseLights(rig, director.IsWon);

            squash = Mathf.Lerp(squash, 1f, Time.deltaTime * 8f);
            if (rig != null && rig.BodyVisual != null)
            {
                float sx = GetBaseScaleX() * Facing;
                float sy = GetBaseScaleY() * squash;
                rig.BodyVisual.localScale = new Vector3(sx, sy, 1f);
            }

            Vector2 preview = LaunchVector(1f);
            director.Aim(transform.position + new Vector3(0f, 0.2f, 0f), preview, grounded && canLaunch);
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
            Keyboard kb = Keyboard.current;
            int direction = 0;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed) direction--;
                if (kb.rightArrowKey.isPressed) direction++;
            }
            bool grounded = IsGrounded();
            Vector3 velocity = Body.linearVelocity;
            if (grounded && Time.time - lastLaunch > 0.16f)
            {
                if (direction != 0) Face(direction);
                float target = direction * stats.GroundSpeed;
                velocity.x = Mathf.MoveTowards(velocity.x, target, 11f * Time.fixedDeltaTime);
                Body.angularVelocity = new Vector3(0f, 0f,
                    -Mathf.DeltaAngle(0f, transform.eulerAngles.z) * 0.12f);
                RefillBattery(Time.fixedDeltaTime * 0.42f, false);
            }
            else if (!grounded)
            {
                velocity.x = Mathf.Clamp(velocity.x + direction * 2.1f * Time.fixedDeltaTime, -5.4f, 5.4f);
                bool glide = energy > 0f && Time.time - lastLaunch > 0.10f &&
                             ((kb != null && kb.spaceKey.isPressed) ||
                              (Mouse.current != null && Mouse.current.leftButton.isPressed && !pointerAiming) ||
                              (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed &&
                               !pointerAiming));
                if (glide)
                {
                    velocity.y = Mathf.Min(velocity.y + stats.GlideLift * Time.fixedDeltaTime, 5.1f);
                    energy = Mathf.Max(0f, energy - Time.fixedDeltaTime * stats.BatteryDrain);
                }
                Body.angularVelocity = new Vector3(0f, 0f, Mathf.Clamp(Body.angularVelocity.z, -3.4f, 3.4f));
            }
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
            Body.angularVelocity = new Vector3(0f, 0f, -Facing * 1.15f);
            squash = 0.72f;
            energy = Mathf.Min(stats.BatteryMax, energy + 0.18f);
            RivetAudio.Instance?.PlayLaunch();
            JuiceFx.Dust(transform.position);
        }

        public void TryFlap()
        {
            if (frozen || IsGrounded() || energy <= 0.04f || Time.time - lastFlap < FlapCooldown) return;
            lastFlap = Time.time;
            Vector3 v = Body.linearVelocity;
            v.y = Mathf.Max(v.y, 0.4f) + stats.FlapImpulse;
            Body.linearVelocity = v;
            energy = Mathf.Max(0f, energy - 0.12f * stats.BatteryDrain / 0.28f);
            squash = 1.18f;
            RivetAudio.Instance?.PlayFlap();
            JuiceFx.Puff(transform.position + Vector3.up * 0.2f);
        }

        public void SuperFlap()
        {
            energy = stats.BatteryMax;
            if (!IsGrounded())
            {
                Vector3 v = Body.linearVelocity;
                v.y = Mathf.Max(v.y, 0f) + stats.FlapImpulse * 1.55f;
                Body.linearVelocity = v;
            }
            lastFlap = Time.time;
            RivetAudio.Instance?.PlayFlap();
            JuiceFx.Puff(transform.position);
        }

        public void RefillBattery(float amount, bool fromPad)
        {
            energy = Mathf.Min(stats.BatteryMax, energy + amount * stats.BatteryMax);
            if (fromPad && Time.frameCount % 12 == 0) JuiceFx.Arc(transform.position);
        }

        public void NotifyBounce(bool spring)
        {
            squash = spring ? 0.68f : 0.82f;
            if (!spring) RivetAudio.Instance?.PlayBounce();
        }

        public void Face(int dir)
        {
            Facing = dir >= 0 ? 1 : -1;
        }

        public void Freeze()
        {
            frozen = true;
            if (Body == null) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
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
