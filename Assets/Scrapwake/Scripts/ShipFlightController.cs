using UnityEngine;

/// <summary>
/// Arcade flight model v2: adds BOOST and DRIFT to the M0 controller.
///
/// BOOST (hold B): resource-gated speed burst above max speed, with a
/// handling penalty while burning. Meter drains in use, regenerates after
/// a short delay.
///
/// DRIFT (hold LB): decouples velocity from the nose. The ship keeps
/// sliding along its captured vector (slowly bleeding speed — faster if
/// you brake) while the nose aims freely. Release to realign thrust to
/// the nose. Drifting out of a boost preserves boost speed: that's the
/// slingshot, and it's intentional.
///
/// ARCHITECTURE NOTE (netcode seam): unchanged from M0 — inputs gathered
/// into ShipInputs in Update(), simulation consumes the struct in
/// ApplyFlight() during FixedUpdate(). All new state (boost charge, drift
/// vector) lives inside the sim step and will replicate server-side.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ShipFlightController : MonoBehaviour
{
    public struct ShipInputs
    {
        public Vector2 steer;   // x = yaw, y = pitch
        public float roll;      // -1..1
        public float throttle;  // 0..1
        public float brake;     // 0..1
        public bool fire;
        public bool boost;
        public bool drift;
    }

    [Header("Rotation Rates (deg/sec)")]
    [SerializeField] float pitchRate = 90f;
    [SerializeField] float yawRate = 55f;
    [SerializeField] float rollRate = 150f;

    [Header("Speed")]
    [SerializeField] float cruiseSpeed = 18f;
    [SerializeField] float maxSpeed = 50f;
    [SerializeField] float minSpeed = 5f;
    [SerializeField] float acceleration = 22f;

    [Header("Boost")]
    [SerializeField] float boostSpeed = 85f;
    [SerializeField] float boostAcceleration = 60f;
    [SerializeField, Range(0.2f, 1f)] float boostHandlingMultiplier = 0.55f;
    [SerializeField] float boostMaxCharge = 100f;
    [SerializeField] float boostDrainRate = 35f;     // charge/sec while burning
    [SerializeField] float boostRegenRate = 22f;     // charge/sec when idle
    [SerializeField] float boostRegenDelay = 1.0f;   // sec after release
    [SerializeField] float boostMinEngage = 15f;     // charge needed to start

    [Header("Drift")]
    [SerializeField, Range(0.8f, 1.5f)] float driftHandlingMultiplier = 1.15f;
    [SerializeField] float driftSpeedDecay = 6f;     // units/sec^2 passive bleed
    [SerializeField] float driftBrakeDecay = 30f;    // extra bleed at full brake
    [SerializeField] float realignRate = 10f;        // exp rate, velocity -> nose on release

    [Header("Feel")]
    [SerializeField] float inputSmoothing = 9f;
    [SerializeField] bool invertPitch = false;

    [Header("References")]
    [SerializeField] WeaponSystem weaponSystem;

    Rigidbody rb;
    ShipControls controls;
    ShipInputs rawInputs;

    Vector2 smoothedSteer;
    float smoothedRoll;
    float currentSpeed;
    Vector3 velocityDir = Vector3.forward; // actual travel direction
    bool realigning;                       // velocityDir chasing the nose post-drift

    bool isBoosting;
    bool isDrifting;
    float boostCharge;
    float boostRegenTimer;

    // --- Public state for camera, HUD, VFX ---
    public float CurrentSpeed => currentSpeed;
    public float NormalizedSpeed => Mathf.InverseLerp(minSpeed, boostSpeed, currentSpeed);
    public bool IsBoosting => isBoosting;
    public bool IsDrifting => isDrifting;
    public float BoostCharge01 => boostCharge / boostMaxCharge;
    /// <summary>Angle between nose and travel direction (deg). 0 in normal flight.</summary>
    public float SlipAngle => Vector3.Angle(transform.forward, velocityDir);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.freezeRotation = true;

        controls = new ShipControls();
        currentSpeed = cruiseSpeed;
        boostCharge = boostMaxCharge;
        velocityDir = transform.forward;
    }

    void OnEnable()  => controls.Flight.Enable();
    void OnDisable() => controls.Flight.Disable();

    void Update()
    {
        rawInputs.steer    = controls.Flight.Steer.ReadValue<Vector2>();
        rawInputs.roll     = controls.Flight.Roll.ReadValue<float>();
        rawInputs.throttle = controls.Flight.Throttle.ReadValue<float>();
        rawInputs.brake    = controls.Flight.Brake.ReadValue<float>();
        rawInputs.fire     = controls.Flight.Fire.IsPressed();
        rawInputs.boost    = controls.Flight.Boost.IsPressed();
        rawInputs.drift    = controls.Flight.Drift.IsPressed();

        if (weaponSystem != null)
            weaponSystem.SetTrigger(rawInputs.fire);
    }

    void FixedUpdate()
    {
        ApplyFlight(rawInputs, Time.fixedDeltaTime);
        rb.angularVelocity = Vector3.zero;
    }

    void ApplyFlight(ShipInputs inputs, float dt)
    {
        UpdateDriftState(inputs);
        UpdateBoostState(inputs, dt);

        // --- Input smoothing (framerate-independent exponential) ---
        float t = 1f - Mathf.Exp(-inputSmoothing * dt);
        smoothedSteer = Vector2.Lerp(smoothedSteer, inputs.steer, t);
        smoothedRoll  = Mathf.Lerp(smoothedRoll, inputs.roll, t);

        // --- Rotation (nose is always free; rate depends on state) ---
        float rateMul = isBoosting ? boostHandlingMultiplier
                      : isDrifting ? driftHandlingMultiplier
                      : 1f;

        float pitchInput = invertPitch ? smoothedSteer.y : -smoothedSteer.y;
        float pitchDelta = pitchInput * pitchRate * rateMul * dt;
        float yawDelta   = smoothedSteer.x * yawRate * rateMul * dt;
        float rollDelta  = -smoothedRoll * rollRate * rateMul * dt;

        Quaternion newRotation = rb.rotation * Quaternion.Euler(pitchDelta, yawDelta, rollDelta);
        rb.MoveRotation(newRotation);

        Vector3 nose = newRotation * Vector3.forward;

        // --- Speed & travel direction ---
        if (isDrifting)
        {
            // Velocity vector is frozen; speed bleeds (brake bleeds harder).
            float decay = driftSpeedDecay + inputs.brake * driftBrakeDecay;
            currentSpeed = Mathf.MoveTowards(currentSpeed, minSpeed, decay * dt);
        }
        else
        {
            float targetSpeed = isBoosting
                ? boostSpeed
                : Mathf.Lerp(Mathf.Lerp(cruiseSpeed, maxSpeed, inputs.throttle),
                             minSpeed, inputs.brake);

            float accel = isBoosting ? boostAcceleration : acceleration;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accel * dt);

            if (realigning)
            {
                // Post-drift: travel direction chases the nose, then locks.
                float a = 1f - Mathf.Exp(-realignRate * dt);
                velocityDir = Vector3.Slerp(velocityDir, nose, a);
                if (Vector3.Angle(velocityDir, nose) < 1f) realigning = false;
            }
            else
            {
                velocityDir = nose; // normal arcade flight: exactly along the nose
            }
        }

        rb.linearVelocity = velocityDir * currentSpeed;
    }

    void UpdateDriftState(ShipInputs inputs)
    {
        if (inputs.drift && !isDrifting)
        {
            isDrifting = true;
            realigning = false;
            // velocityDir is already our travel direction — it simply stops
            // chasing the nose. Boost cuts on drift entry, but the speed it
            // bought is preserved in currentSpeed: the slingshot.
            isBoosting = false;
        }
        else if (!inputs.drift && isDrifting)
        {
            isDrifting = false;
            realigning = true;
        }
    }

    void UpdateBoostState(ShipInputs inputs, float dt)
    {
        bool wantBoost = inputs.boost && !isDrifting;

        if (isBoosting)
        {
            boostCharge -= boostDrainRate * dt;
            if (!wantBoost || boostCharge <= 0f)
            {
                boostCharge = Mathf.Max(0f, boostCharge);
                isBoosting = false;
                boostRegenTimer = boostRegenDelay;
            }
        }
        else
        {
            if (wantBoost && boostCharge >= boostMinEngage)
            {
                isBoosting = true;
            }
            else
            {
                boostRegenTimer -= dt;
                if (boostRegenTimer <= 0f)
                    boostCharge = Mathf.Min(boostMaxCharge, boostCharge + boostRegenRate * dt);
            }
        }
    }
}
