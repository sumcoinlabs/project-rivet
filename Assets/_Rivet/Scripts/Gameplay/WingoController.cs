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
        private const float StillSpeed = 1.2f;
        private float respawnGraceUntil = -1f;
        private float lastBoost = -5f;
        private float touchSteer;
        public float SteerInput { get; private set; }
        private LineRenderer pullLine;
        private bool pointerHeldPrev;
        // Per-finger touch tracking so tap-to-flap and drag-to-aim never fight each other,
        // and holding the thumbstick / BOOST with one thumb never blocks a second finger.
        private struct FingerState
        {
            public Vector2 StartPos;
            public Vector2 LastPos;
            public bool Ignored;       // landed on a HUD button, thumbstick, or BOOST
            public bool Aiming;        // this finger became the slingshot drag
            public bool FlappedOnDown; // airborne instant flap already fired on finger-down
        }
        private readonly System.Collections.Generic.Dictionary<int, FingerState> fingers =
            new System.Collections.Generic.Dictionary<int, FingerState>();
        private readonly System.Collections.Generic.List<int> endedFingers = new System.Collections.Generic.List<int>();
        private int aimTouchId = -1;
        private Vector2 aimTouchPos;
        // Keyboard arc aiming: Up/Down arrows shape the grounded launch angle (15-80 degrees).
        private const float MinAimDegrees = 15f;
        private const float MaxAimDegrees = 80f;
        private const float AimAdjustSpeed = 45f;
        private float keyboardPower = 1f;
        private bool keyboardAiming;

        // EV road physics: slope-following drive, uphill drain, downhill regenerative braking.
        private bool onRoad;
        private Vector2 roadTangent = Vector2.right;
        private float roadGrade;
        private bool regenActive;
        private bool stalled;
        private float regenSparkAt;
        public bool RegenActive => regenActive;
        public bool Stalled => stalled;
        public bool UphillDrainActive => onRoad && roadGrade > 0.08f && !regenActive;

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
            // Capture the authored car size once, before any gameplay can alter it.
            if (rig != null && rig.BodyVisual != null)
            {
                baseScaleX = Mathf.Abs(rig.BodyVisual.localScale.x);
                baseScaleY = Mathf.Abs(rig.BodyVisual.localScale.y);
            }
        }

        public void Setup(FirstFlightGame game, Rigidbody rigid, Transform left, Transform right, Camera camera)
        {
            Body = rigid;
            view = camera;
        }

        public bool IsGrounded()
        {
            if (GroundRay()) return true;
            // Resting contact fallback: touching a solid surface while barely moving vertically.
            if (Body != null && Mathf.Abs(Body.linearVelocity.y) < 0.35f &&
                Physics.CheckBox(transform.position + new Vector3(0f, -0.30f, 0f), new Vector3(0.55f, 0.08f, 0.3f),
                    Quaternion.identity, 1 << GameManager.SolidLayer))
                return true;
            return false;
        }

        private bool GroundRay()
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.38f;
                Vector3 origin = transform.position + new Vector3(x, -0.18f, 0f);
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.62f, 1 << GameManager.SolidLayer)
                    && hit.normal.y > 0.40f)
                    return true;
            }
            return false;
        }

        private bool CanAimNow(bool grounded)
        {
            if (Time.time - lastLaunch <= LaunchDelay) return false;
            if (grounded) return true;
            return Body != null && Body.linearVelocity.magnitude < StillSpeed;
        }

        private void Update()
        {
            if (frozen || director == null || !director.IsActive) return;
            Keyboard kb = Keyboard.current;
            bool grounded = IsGrounded();
            bool canLaunch = CanAimNow(grounded);
            ReadPointer(out bool down, out bool up, out bool held, out Vector2 pointer, out int pointerId);

            // Steering: arrow keys only on desktop (never A/D); mobile uses steer zones / held touch.
            float steer = 0f;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.rightArrowKey.isPressed) steer += 1f;
            }
            if (steer == 0f && Mathf.Abs(touchSteer) > 0.01f) steer = touchSteer;
            if (steer == 0f) steer = director.TouchSteer;
            SteerInput = steer;
            if (Mathf.Abs(steer) > 0.1f) Face(steer > 0f ? 1 : -1);
            HandleTouchGestures();

            // 4-way arrow-key arc control.
            if (kb != null && canLaunch)
            {
                float aimDir = 0f;
                if (kb.upArrowKey.isPressed) aimDir += 1f;
                if (kb.downArrowKey.isPressed) aimDir -= 1f;
                if (aimDir != 0f)
                {
                    aimDegrees = Mathf.Clamp(aimDegrees + aimDir * AimAdjustSpeed * Time.deltaTime, MinAimDegrees, MaxAimDegrees);
                    keyboardAiming = true;
                }
                // Left/Right choose launch direction and trim horizontal launch power.
                if (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    keyboardAiming = true;
                    keyboardPower = 1f;
                }
                if (steer != 0 && keyboardAiming)
                    keyboardPower = Mathf.Clamp(keyboardPower + 0.25f * Time.deltaTime, 0.8f, 1.25f);
            }
            if (!canLaunch) keyboardAiming = false;

            // Touch gestures are handled per finger in HandleTouchGestures; this block is mouse-only
            // so the desktop drag-to-aim / click-to-flap behaviour stays exactly as before.
            bool mousePointer = pointerId < 0;
            if (mousePointer && down && canLaunch && !PointerOverUi(pointerId))
            {
                pointerStart = pointer;
                pointerAiming = true;
                director.NotifyPointerUsed();
            }
            if (mousePointer && pointerAiming && held)
            {
                Vector2 drag = pointer - pointerStart;
                if (drag.sqrMagnitude > 120f)
                {
                    Vector2 fling = -drag;
                    aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Abs(fling.y), Mathf.Max(1f, Mathf.Abs(fling.x)))
                        * Mathf.Rad2Deg, 18f, 78f);
                    if (Mathf.Abs(fling.x) > 12f) Face(fling.x > 0f ? 1 : -1);
                }
                DrawPull(pointer);
            }
            if (mousePointer && up && pointerAiming)
            {
                Vector2 delta = pointer - pointerStart;
                pointerAiming = false;
                HidePull();
                if (CanAimNow(IsGrounded()) && delta.magnitude > 24f)
                {
                    Vector2 fling = -delta;
                    aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Max(8f, Mathf.Abs(fling.y)), Mathf.Max(1f, Mathf.Abs(fling.x)))
                        * Mathf.Rad2Deg, 18f, 78f);
                    if (Mathf.Abs(fling.x) > 10f) Face(fling.x > 0f ? 1 : -1);
                    float power = Mathf.Clamp(delta.magnitude / 160f, 0.55f, 1.35f);
                    Launch(power, true);
                }
                else if (delta.magnitude <= 24f && pointerId < 0) TryFlap(); // mouse tap: jump/flap
            }
            // Touch taps, flaps, and drag-aim are handled per finger in HandleTouchGestures.

            bool launchKey = kb != null && (kb.spaceKey.wasPressedThisFrame
                || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (launchKey)
            {
                director.NotifyPointerUsed();
                if (grounded && canLaunch)
                {
                    // Launch along the keyboard-aimed arc (or the default arc) in the chosen direction.
                    if (steer == 0 && !keyboardAiming) Face(1);
                    if (!keyboardAiming) aimDegrees = 50f;
                    Launch(keyboardAiming ? keyboardPower : 1f, true);
                    keyboardAiming = false;
                    keyboardPower = 1f;
                }
                else if (kb.spaceKey.wasPressedThisFrame) TryFlap();
            }

            bool boostPressed = (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame))
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                || director.ConsumeBoostRequest();
            if (boostPressed) Boost();

            if (director.ConsumeFlapRequest()) TryFlap();

            bool flapping = Time.time - lastFlap < 0.2f;
            CarVisualBuilder.AnimateDoors(rig, flapping, Time.time);
            CarVisualBuilder.SpinWheels(rig, Body != null ? Body.linearVelocity.x : 0f);
            CarVisualBuilder.PulseLights(rig, director.IsWon);

            squash = 1f; // no squash/stretch: the car keeps one fixed size at all times
            if (rig != null && rig.BodyVisual != null)
                rig.BodyVisual.localScale = new Vector3(GetBaseScaleX() * (Facing < 0 ? -1f : 1f), GetBaseScaleY(), 1f);

            float previewPower = 1f;
            if (pointerAiming)
            {
                Vector2 live = AimPointerPosition();
                previewPower = Mathf.Clamp((live - pointerStart).magnitude / 160f, 0.55f, 1.35f);
            }
            Vector2 preview = LaunchVector(previewPower);
            if (keyboardAiming && canLaunch && !pointerAiming) preview = LaunchVector(keyboardPower);
            bool showArc = pointerAiming || (keyboardAiming && canLaunch);
            if (pointerAiming)
            {
                Vector2 liveNow = AimPointerPosition();
                if ((liveNow - pointerStart).magnitude <= 24f) preview = LaunchVector(1f);
            }
            director.Aim(transform.position + new Vector3(0f, 0.2f, 0f), preview, showArc, pointerAiming);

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
            // No platform auto-recharge: power only comes from chargers, checkpoints, coins, and charge orbs.
            // No passive recharge while airborne: battery only refills on landing, checkpoints, pads, and orbs.

            // Keep the EV upright. Airborne pitch is pulled back toward level a bit more firmly
            // so repeated flaps stay controllable instead of tumbling off the road.
            float tilt = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
            float levelGain = grounded ? 0.16f : 0.28f;
            Body.angularVelocity = new Vector3(0f, 0f, Mathf.Clamp(-tilt * levelGain, -6f, 6f));

            if (grounded)
            {
                lastGroundedY = transform.position.y;
                hasGroundedY = true;
                if (Physics.Raycast(transform.position + Vector3.up * 0.05f, Vector3.down, out RaycastHit groundHit, 1.4f, 1 << GameManager.SolidLayer))
                    groundedClearance = Mathf.Clamp(transform.position.y - groundHit.point.y, 0.18f, 0.7f);
            }

            SampleRoad(grounded);

            // A flap, launch, or boost must be allowed to leave the road: while the car is rising
            // (or just fired one of those), road driving must not overwrite the upward velocity.
            bool launchingUp = Time.time - lastFlap < 0.22f
                || Time.time - lastLaunch < 0.22f
                || Time.time - lastBoost < 0.28f;
            if (grounded && onRoad && !launchingUp && stats != null)
            {
                DriveOnRoad(ref velocity);
            }
            // Arrow-key / touch steering: drive on platforms, air-steer mid-flight.
            else if (SteerInput != 0 && stats != null)
            {
                float target = SteerInput * (grounded ? stats.GroundSpeed * 1.35f : Mathf.Max(3.2f, stats.GroundSpeed * 1.5f));
                float accel = grounded ? 18f : 11f;
                velocity.x = Mathf.MoveTowards(velocity.x, target, accel * Time.fixedDeltaTime);
            }
            else if (grounded && stats != null)
            {
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, 6f * Time.fixedDeltaTime);
            }

            // Airborne Up/Down arrows: Up = gentle nose-up glide lift, Down = steeper fast dive to stick a landing.
            Keyboard airKb = Keyboard.current;
            if (!grounded && airKb != null)
            {
                if (airKb.upArrowKey.isPressed && velocity.y < 3.5f)
                    velocity.y += 7.5f * Time.fixedDeltaTime;
                if (airKb.downArrowKey.isPressed)
                    velocity.y -= 16f * Time.fixedDeltaTime;
            }
            // Gap-lip stall recovery: a car hanging motionless in mid-air is nudged downward so it drops or lands.
            if (!grounded && velocity.magnitude < 0.25f && director != null && director.IsActive)
            {
                _stallTimer += Time.fixedDeltaTime;
                if (_stallTimer > 1.2f)
                {
                    velocity.y = -2.5f;
                    _stallTimer = 0f;
                }
            }
            else
            {
                _stallTimer = 0f;
            }
            LimitAirborneHop(grounded, ref velocity);
            Body.linearVelocity = velocity;
            UpdateRoadVisuals(grounded);
        }

        private void SampleRoad(bool grounded)
        {
            onRoad = false;
            roadGrade = 0f;
            roadTangent = Vector2.right;
            if (!grounded) return;
            float best = float.MaxValue;
            RaycastHit bestHit = default;
            bool found = false;
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.38f;
                Vector3 origin = transform.position + new Vector3(x, -0.1f, 0f);
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.75f, 1 << GameManager.SolidLayer))
                {
                    if (hit.distance < best) { best = hit.distance; bestHit = hit; found = true; }
                }
            }
            if (!found || bestHit.collider == null || bestHit.collider.GetComponent<RoadSurface>() == null) return;
            if (bestHit.normal.y < 0.35f) return;
            onRoad = true;
            Vector2 n = bestHit.normal;
            Vector2 t = new Vector2(n.y, -n.x); // points to +x along the surface
            if (t.x < 0f) t = -t;
            roadTangent = t.normalized;
            roadGrade = roadTangent.y / Mathf.Max(0.05f, roadTangent.x); // dy/dx of the surface
        }

        private void DriveOnRoad(ref Vector3 velocity)
        {
            float dt = Time.fixedDeltaTime;
            Vector2 t = roadTangent;
            float along = Vector2.Dot(new Vector2(velocity.x, velocity.y), t);
            float maxSpeed = stats.GroundSpeed * 1.35f;
            float power = stats.BatteryMax > 0f ? energy / stats.BatteryMax : 0f;
            stalled = false;

            if (SteerInput != 0)
            {
                float dir = SteerInput > 0 ? 1f : -1f;
                float climb = roadGrade * dir; // >0 climbing, <0 descending
                float target = dir * maxSpeed;
                if (power <= 0.001f && climb > 0.08f)
                {
                    // Empty battery on a steep climb: motor loses torque and the EV rolls back downhill.
                    stalled = true;
                    along = Mathf.MoveTowards(along, 0f, 2.5f * dt);
                }
                else
                {
                    float torque = climb > 0.08f ? Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(climb / 0.5f)) : 1f;
                    along = Mathf.MoveTowards(along, target, 18f * torque * dt);
                }

                // Power model (fraction of battery per second).
                float rate;
                if (climb > 0.08f)
                {
                    // Fraction of battery per second. Was 0.286-0.494, which emptied the first hill.
                    // rate * BatteryMax * dt keeps this a percentage, independent of BatteryMax units.
                    rate = -Mathf.Lerp(0.062f, 0.105f, Mathf.Clamp01((climb - 0.08f) / 0.32f));
                }
                else if (climb < -0.08f && Mathf.Abs(along) > 0.6f)
                {
                    float gradeFactor = Mathf.Clamp01((-climb - 0.08f) / 0.32f);
                    float speedFactor = Mathf.Clamp01(Mathf.Abs(along) / maxSpeed);
                    rate = Mathf.Lerp(0.14f, 0.24f, gradeFactor) * Mathf.Lerp(0.6f, 1f, speedFactor);
                }
                else rate = -0.039f;
                energy = Mathf.Clamp(energy + rate * stats.BatteryMax * dt, 0f, stats.BatteryMax);
                regenActive = rate > 0f;
                if (stalled) director?.FlashBatteryEmpty();
            }
            else
            {
                // Coast: gentle rolling resistance; on slopes gravity naturally pulls downhill.
                along = Mathf.MoveTowards(along, 0f, 3f * dt);
                along -= roadTangent.y * 9.81f * 0.35f * dt;
                // Coasting downhill on a sloped road still regenerates power.
                float velDir = along >= 0f ? 1f : -1f;
                float coastClimb = roadGrade * velDir;
                regenActive = false;
                if (coastClimb < -0.08f && Mathf.Abs(along) > 0.5f)
                {
                    float gradeFactor = Mathf.Clamp01((-coastClimb - 0.08f) / 0.32f);
                    float speedFactor = Mathf.Clamp01(Mathf.Abs(along) / maxSpeed);
                    float rate = Mathf.Lerp(0.14f, 0.24f, gradeFactor) * Mathf.Lerp(0.6f, 1f, speedFactor);
                    energy = Mathf.Min(stats.BatteryMax, energy + rate * stats.BatteryMax * dt);
                    regenActive = true;
                }
            }

            Vector2 v = t * along;
            velocity = new Vector3(v.x, v.y, 0f);
        }

        private void UpdateRoadVisuals(bool grounded)
        {
            if (!grounded || !onRoad) regenActive = false;
            if (rig != null && rig.BodyVisual != null)
            {
                float targetAngle = 0f;
                if (grounded && onRoad)
                    targetAngle = Mathf.Atan2(roadTangent.y, roadTangent.x) * Mathf.Rad2Deg;
                float current = rig.BodyVisual.localEulerAngles.z;
                float next = Mathf.MoveTowardsAngle(current, targetAngle, 220f * Time.fixedDeltaTime);
                rig.BodyVisual.localRotation = Quaternion.Euler(0f, 0f, next);
            }
            if (regenActive && Time.time >= regenSparkAt)
            {
                regenSparkAt = Time.time + 0.12f;
                // Regen sparkle removed: sprayed square pixel particles around the car while driving.
            }
        }

        private Vector2 LaunchVector(float power)
        {
            float radians = aimDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians) * Facing, Mathf.Sin(radians)) * stats.LaunchSpeed * power;
        }

        private void Launch(float power, bool allowStill = false)
        {
            if (Time.time - lastLaunch < LaunchDelay) return;
            bool still = allowStill && Body != null && Body.linearVelocity.magnitude < StillSpeed;
            if (!IsGrounded() && !still) return;
            lastLaunch = Time.time;
            Vector2 shot = LaunchVector(power);
            Body.linearVelocity = new Vector3(shot.x, shot.y, 0f);
            squash = 0.74f;
            RivetAudio.Instance?.PlayLaunch();
            JuiceFx.Dust(transform.position);
            MarkMoved();
        }


        private float _stallTimer = 0f;
        private int flapStreak; private float lastFlapForStreak = -10f;
        private float lastGroundedY;
        private bool hasGroundedY;
        private float groundedClearance = 0.34f;
        private const float MaxHopAboveRoad = 2.6f;
        private const float MaxUpwardSpeed = 4.8f;

        // Keep flap hops near the road. The ceiling is the road directly below the car
        // plus the grounded clearance, or the last grounded car height when over a gap.
        private void LimitAirborneHop(bool grounded, ref Vector3 velocity)
        {
            if (grounded || !hasGroundedY) return;
            if (velocity.y > MaxUpwardSpeed) velocity.y = MaxUpwardSpeed;

            float floorY = lastGroundedY;
            Vector3 origin = transform.position + Vector3.up * 0.05f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 14f, 1 << GameManager.SolidLayer)
                && hit.normal.y > 0.30f)
            {
                float roadAsCarY = hit.point.y + groundedClearance;
                // Use the road under the car when it is near the last grounded height.
                // A much lower hit is a gap, so keep the takeoff height as the reference.
                if (roadAsCarY >= lastGroundedY - 1.25f)
                    floorY = roadAsCarY;
            }

            float ceiling = floorY + MaxHopAboveRoad;
            if (transform.position.y > ceiling && velocity.y > -0.5f)
                velocity.y = Mathf.Min(velocity.y, -0.8f);
        }

        public void TryFlap()
        {
            if (frozen || Time.time - lastFlap < FlapCooldown) return;
            float flapCost = stats.BatteryMax * 0.09f;
            if (energy < flapCost)
            {
                director?.FlashBatteryEmpty();
                return;
            }
            lastFlap = Time.time;
            Vector3 v = Body.linearVelocity;
            bool thruster = stats != null && stats.Thruster;
            // About 62% of the old vertical kick, and a rising car gets less added lift so
            // repeated flaps make short hops instead of stacking into a launch.
            float hop = stats.FlapImpulse * 0.62f * (thruster ? 1.08f : 1f);
            if (v.y > 0.6f) hop *= 0.55f;
            v.y = Mathf.Max(v.y, 0.05f) + hop;
            v.y = Mathf.Min(v.y, 4.8f);
            v.x += Facing * 0.95f;
            Body.linearVelocity = v;
            energy = Mathf.Max(0f, energy - flapCost);
            squash = 1.16f;
            RivetAudio.Instance?.PlayFlap();
            if (!IsGrounded() && Time.time - lastFlapForStreak < 1.6f)
            {
            flapStreak++;
            }
            else if (!IsGrounded())
            {
            flapStreak = 1;
            }
            else
            {
            flapStreak = 0;
            }
            lastFlapForStreak = Time.time;
            if (flapStreak >= 2)
            {
            JuiceFx.FloatText(transform.position + Vector3.up * 1.5f, "FLAP x" + flapStreak, Color.yellow);
            }
            if (stats != null && stats.Thruster) JuiceFx.Thruster(transform.position + new Vector3(-Facing * 0.85f, -0.05f, 0f), Facing);
            else JuiceFx.Puff(transform.position + Vector3.up * 0.2f);
            JuiceFx.Burst(transform.position, Color.cyan, 6);
            JuiceFx.Sparkle(transform.position);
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

        public const float PickupRecharge = 0.10f;
        public const float OrbRecharge = 0.25f;

        // Coins and charge orbs add +30% power (capped at 100%).
        public void AddPickupPower()
        {
            if (stats != null) energy = Mathf.Min(stats.BatteryMax, energy + PickupRecharge * stats.BatteryMax);
        }

        public void ApplyOrbBoost()
        {
            if (stats != null) energy = Mathf.Min(stats.BatteryMax, energy + OrbRecharge * stats.BatteryMax);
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

        public const float BoostCostFraction = 0.25f;

        public void Boost()
        {
            if (frozen || Body == null || stats == null) return;
            if (Time.time - lastBoost < 0.55f) return;
            // BOOST costs 25% battery (was 45.5%) and can fire from 25% battery upward.
            if (energy < stats.BatteryMax * BoostCostFraction) { director?.FlashBatteryEmpty(); return; }
            lastBoost = Time.time;
            energy = Mathf.Max(0f, energy - stats.BatteryMax * BoostCostFraction);
            Vector3 v = Body.linearVelocity;
            // Strong forward surge plus a crisp upward hop, on flat ground, hills, and in the air.
            v.x = Facing * Mathf.Max(Mathf.Abs(v.x) + 5.5f, stats.LaunchSpeed * 1.25f) * RivetUpgrades.BoostMultiplier;
            v.y = Mathf.Max(v.y, 0f) + 2.2f;
            Body.linearVelocity = v;
            squash = 0.82f;
            RivetAudio.Instance?.PlayLaunch();
            RivetAudio.Instance?.PlaySpring();
            Vector3 tail = transform.position + new Vector3(-Facing * 0.9f, 0f, 0f);
            JuiceFx.BoostTrail(tail, Facing);
            JuiceFx.Thruster(tail + Vector3.down * 0.1f, Facing);
            MarkMoved();
        }

        private void DrawPull(Vector2 pointer)
        {
            if (view == null) return;
            if (pullLine == null)
            {
                GameObject go = new GameObject("Slingshot pull");
                pullLine = go.AddComponent<LineRenderer>();
                pullLine.positionCount = 2;
                pullLine.useWorldSpace = true;
                pullLine.widthMultiplier = 0.09f;
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) pullLine.material = new Material(shader);
                pullLine.startColor = new Color(1f, 0.25f, 0.3f, 0.95f);
                pullLine.endColor = new Color(1f, 0.85f, 0.3f, 0.95f);
                pullLine.sortingOrder = 60;
            }
            float depth = Mathf.Abs(view.transform.position.z);
            Vector3 a = view.ScreenToWorldPoint(new Vector3(pointerStart.x, pointerStart.y, depth));
            Vector3 b = view.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, depth));
            a.z = -0.2f; b.z = -0.2f;
            pullLine.enabled = true;
            pullLine.SetPosition(0, a);
            pullLine.SetPosition(1, b);
        }

        private void HidePull()
        {
            if (pullLine != null) pullLine.enabled = false;
        }

        private Vector2 AimPointerPosition()
        {
            if (aimTouchId >= 0) return aimTouchPos;
            ReadPointer(out _, out _, out _, out Vector2 live, out _);
            return live;
        }

        private void CancelTouchAim()
        {
            aimTouchId = -1;
            fingers.Clear();
        }

        public void Respawn(Vector3 at)
        {
            frozen = false;
            pointerAiming = false;
            CancelTouchAim();
            HidePull();
            respawnGraceUntil = Time.time + 0.6f;
            if (Body == null) return;
            Body.isKinematic = false;
            transform.position = at;
            transform.rotation = Quaternion.identity;
            Body.position = at;
            Body.rotation = Quaternion.identity;
            Physics.SyncTransforms();
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            RefillFull();
        }

        public void Freeze()
        {
            frozen = true;
            pointerAiming = false;
            HidePull();
            CancelTouchAim();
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
                JuiceFx.Burst(transform.position, new Color(0.8f, 0.6f, 0.4f), 8);
                if (flapStreak >= 3)
                {
                JuiceFx.FloatText(transform.position + Vector3.up * 1.5f, "CLEAN STREAK x" + flapStreak, Color.yellow);
                }
                flapStreak = 0;
                director?.ShakeCamera(Mathf.Min(collision.relativeVelocity.magnitude * 0.3f, 1.5f));
                if (collision.collider.GetComponent<PinballBumper>() == null &&
                    collision.collider.GetComponent<SpringPad>() == null)
                    RivetAudio.Instance?.PlayBounce();
            }
            // Landing on ordinary platforms/solids does not recharge power.
        }

        // Crisp drag threshold in screen pixels, scaled for high-DPI phones (fallback when DPI is unknown).
        private static float DragThresholdPx()
        {
            float dpi = Screen.dpi;
            if (dpi <= 0f) return 22f;
            return Mathf.Max(18f, dpi * 0.12f);
        }

        // Per-finger touch gestures.
        //  - Finger-down on a HUD button, the thumbstick, or BOOST is ignored for the whole press.
        //  - Grounded / aimable (CanAimNow): finger-down does nothing; if the finger drags past the
        //    threshold it becomes the slingshot aim (tracked by its own touchId) and launches on release.
        //    A short tap that never dragged flaps on release, so drag-to-aim is never stolen by a flap.
        //  - Airborne (!CanAimNow): flap fires immediately on finger-down for zero-latency mid-air hops.
        //  - Each finger is tracked independently, so one thumb on the stick or BOOST never blocks
        //    another finger's drag-aim or tap-to-flap.
        private void HandleTouchGestures()
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null)
            {
                if (aimTouchId >= 0) EndTouchAim(aimTouchPos, false);
                fingers.Clear();
                return;
            }
            float threshold = DragThresholdPx();
            bool aimSeen = false;
            foreach (UnityEngine.InputSystem.Controls.TouchControl touch in ts.touches)
            {
                int id = touch.touchId.ReadValue();
                bool pressed = touch.press.isPressed;
                bool began = touch.press.wasPressedThisFrame;
                bool released = touch.press.wasReleasedThisFrame;
                if (!pressed && !began && !released) continue;
                Vector2 pos = touch.position.ReadValue();

                if (began || !fingers.ContainsKey(id))
                {
                    if (!began && !pressed) continue;
                    // Same touchId pressed again while its previous aim was still open: close that aim first.
                    if (began && aimTouchId == id) EndTouchAim(aimTouchPos, false);
                    FingerState fresh = new FingerState { StartPos = pos, LastPos = pos };
                    fresh.Ignored = TouchHitsControl(pos);
                    if (!fresh.Ignored)
                    {
                        director.NotifyPointerUsed();
                        if (!CanAimNow(IsGrounded()))
                        {
                            TryFlap();
                            fresh.FlappedOnDown = true;
                        }
                    }
                    fingers[id] = fresh;
                    if (!released) continue;
                }

                FingerState f = fingers[id];
                f.LastPos = pos;

                if (!f.Ignored && !f.FlappedOnDown && !f.Aiming && pressed && aimTouchId < 0
                    && CanAimNow(IsGrounded()) && (pos - f.StartPos).magnitude > threshold)
                {
                    f.Aiming = true;
                    aimTouchId = id;
                    pointerStart = f.StartPos;
                    pointerAiming = true;
                }

                if (f.Aiming && id == aimTouchId)
                {
                    aimSeen = true;
                    aimTouchPos = pos;
                    if (pressed && !released)
                    {
                        Vector2 drag = pos - pointerStart;
                        if (drag.sqrMagnitude > 120f)
                        {
                            Vector2 fling = -drag;
                            aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Abs(fling.y), Mathf.Max(1f, Mathf.Abs(fling.x)))
                                * Mathf.Rad2Deg, 18f, 78f);
                            if (Mathf.Abs(fling.x) > 12f) Face(fling.x > 0f ? 1 : -1);
                        }
                        DrawPull(pos);
                    }
                }
                fingers[id] = f;

                if (released || !pressed)
                {
                    if (f.Aiming && id == aimTouchId)
                    {
                        EndTouchAim(pos, true);
                    }
                    else if (!f.Ignored && !f.FlappedOnDown && !f.Aiming
                        && (pos - f.StartPos).magnitude <= threshold && CanAimNow(IsGrounded()))
                    {
                        // Short grounded tap: flap on release (same as a desktop mouse click).
                        TryFlap();
                    }
                    fingers.Remove(id);
                }
            }

            // The aiming finger vanished without a release event: drop the aim without launching.
            if (aimTouchId >= 0 && !aimSeen) EndTouchAim(aimTouchPos, false);

            // Forget fingers that are no longer reported as active.
            endedFingers.Clear();
            foreach (var kv in fingers)
            {
                bool active = false;
                foreach (UnityEngine.InputSystem.Controls.TouchControl touch in ts.touches)
                {
                    if (touch.touchId.ReadValue() == kv.Key && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
                    {
                        active = true;
                        break;
                    }
                }
                if (!active) endedFingers.Add(kv.Key);
            }
            for (int i = 0; i < endedFingers.Count; i++) fingers.Remove(endedFingers[i]);
        }

        private void EndTouchAim(Vector2 pos, bool launch)
        {
            Vector2 delta = pos - pointerStart;
            bool wasAiming = pointerAiming;
            pointerAiming = false;
            aimTouchId = -1;
            HidePull();
            if (!launch || !wasAiming) return;
            if (CanAimNow(IsGrounded()) && delta.magnitude > 24f)
            {
                Vector2 fling = -delta;
                aimDegrees = Mathf.Clamp(Mathf.Atan2(Mathf.Max(8f, Mathf.Abs(fling.y)), Mathf.Max(1f, Mathf.Abs(fling.x)))
                    * Mathf.Rad2Deg, 18f, 78f);
                if (Mathf.Abs(fling.x) > 10f) Face(fling.x > 0f ? 1 : -1);
                float power = Mathf.Clamp(delta.magnitude / 160f, 0.55f, 1.35f);
                Launch(power, true);
            }
        }

        private static bool TouchHitsControl(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = pos };
            uiHits.Clear();
            EventSystem.current.RaycastAll(data, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                GameObject hit = uiHits[i].gameObject;
                if (hit == null) continue;
                if (hit.GetComponentInParent<UnityEngine.UI.Selectable>() != null) return true;
                if (hit.GetComponentInParent<HoldRelay>() != null) return true;
                if (hit.GetComponentInParent<RivetThumbstick>() != null) return true;
            }
            return false;
        }

        private static void ReadPointer(out bool down, out bool up, out bool held, out Vector2 pointer, out int id)
        {
            down = up = held = false;
            pointer = Vector2.zero;
            id = -1;
            Mouse mouse = Mouse.current;
            bool mouseActive = mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame
                || mouse.leftButton.wasReleasedThisFrame);
            // Touch wins over a simulated mouse so iOS taps are never read as mouse events.
            Touchscreen touchscreen = Touchscreen.current;
            bool touchActive = touchscreen != null && (touchscreen.primaryTouch.press.isPressed
                || touchscreen.primaryTouch.press.wasPressedThisFrame || touchscreen.primaryTouch.press.wasReleasedThisFrame);
            if (!touchActive && (mouseActive || mouse != null))
            {
                down = mouse.leftButton.wasPressedThisFrame;
                up = mouse.leftButton.wasReleasedThisFrame;
                held = mouse.leftButton.isPressed;
                pointer = mouse.position.ReadValue();
                id = -1;
            }
            else if (touchActive)
            {
                var touch = touchscreen.primaryTouch;
                pointer = touch.position.ReadValue();
                down = touch.press.wasPressedThisFrame;
                up = touch.press.wasReleasedThisFrame;
                held = touch.press.isPressed;
                id = touch.touchId.ReadValue();
            }
        }

        // Only real buttons/toggles block aiming. Decorative HUD panels and labels never swallow drags.
        private static readonly System.Collections.Generic.List<RaycastResult> uiHits =
            new System.Collections.Generic.List<RaycastResult>();

        private static bool PointerOverUi(int pointerId)
        {
            if (EventSystem.current == null) return false;
            Vector2 pos;
            if (pointerId >= 0 && Touchscreen.current != null) pos = Touchscreen.current.primaryTouch.position.ReadValue();
            else if (Mouse.current != null) pos = Mouse.current.position.ReadValue();
            else return false;
            var data = new PointerEventData(EventSystem.current) { position = pos };
            uiHits.Clear();
            EventSystem.current.RaycastAll(data, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                GameObject hit = uiHits[i].gameObject;
                if (hit == null) continue;
                if (hit.GetComponentInParent<UnityEngine.UI.Selectable>() != null) return true;
                if (hit.GetComponentInParent<HoldRelay>() != null) return true;
                // The thumbstick is neither Selectable nor HoldRelay; touching it must never aim.
                if (hit.GetComponentInParent<RivetThumbstick>() != null) return true;
            }
            return false;
        }
    }
}
