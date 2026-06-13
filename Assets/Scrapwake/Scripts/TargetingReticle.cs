using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Star Fox-style dual targeting reticle: a near and far marker projected
/// along the ship's TRUE ballistic path (muzzle velocity + inherited ship
/// velocity), not the nose. In normal flight they sit dead ahead; during a
/// drift they slide off-nose to show where shots will actually go — lining
/// the two markers up on a target is the aiming skill.
///
/// Extras: reticles tint when a damageable target is under the gun, and the
/// far reticle pulses on a confirmed damaging hit.
///
/// Setup: put this on a Screen Space - Overlay Canvas with two UI Images
/// (near = larger, far = smaller) assigned below.
/// </summary>
public class TargetingReticle : MonoBehaviour
{
    [Header("References")]
    [SerializeField] ShipFlightController ship;
    [SerializeField] WeaponSystem weapon;
    [SerializeField] Camera cam;                 // defaults to Camera.main
    [SerializeField] RectTransform nearReticle;
    [SerializeField] RectTransform farReticle;

    [Header("Projection")]
    [SerializeField] float nearDistance = 25f;
    [SerializeField] float farDistance = 65f;
    [SerializeField] float screenSmoothing = 30f; // higher = stiffer

    [Header("Target Sense")]
    [SerializeField] float senseRadius = 2.5f;    // spherecast thickness
    [SerializeField] float senseRange = 120f;
    [SerializeField] LayerMask senseMask = ~0;
    [SerializeField] Color normalColor = new Color(0.4f, 1f, 0.6f, 0.9f);
    [SerializeField] Color onTargetColor = new Color(1f, 0.25f, 0.2f, 1f);

    [Header("Hit Pulse")]
    [SerializeField] float pulseScale = 1.45f;
    [SerializeField] float pulseDecay = 9f;

    Rigidbody shipRb;
    Image[] nearImages, farImages;
    Vector3 nearScreenPos, farScreenPos;
    float pulse;       // 0..1, decays
    bool initialized;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (ship != null) shipRb = ship.GetComponent<Rigidbody>();
        if (nearReticle != null) nearImages = nearReticle.GetComponentsInChildren<Image>();
        if (farReticle != null) farImages = farReticle.GetComponentsInChildren<Image>();
    }

    void OnEnable()  => Projectile.AnyHit += OnProjectileHit;
    void OnDisable() => Projectile.AnyHit -= OnProjectileHit;

    void OnProjectileHit(Transform owner, Vector3 point)
    {
        if (ship != null && owner == ship.transform.root)
            pulse = 1f;
    }

    void LateUpdate()
    {
        if (ship == null || weapon == null || cam == null ||
            nearReticle == null || farReticle == null) return;

        // --- True ballistic direction: inherited velocity + muzzle velocity ---
        Vector3 origin = ship.transform.position;
        Vector3 shipVel = shipRb != null ? shipRb.linearVelocity : Vector3.zero;
        Vector3 ballistic = shipVel + ship.transform.forward * weapon.MuzzleVelocity;
        Vector3 dir = ballistic.sqrMagnitude > 0.001f
            ? ballistic.normalized
            : ship.transform.forward;

        // --- Project to screen ---
        bool nearOk = Project(origin + dir * nearDistance, out Vector3 nearTarget);
        bool farOk  = Project(origin + dir * farDistance,  out Vector3 farTarget);

        nearReticle.gameObject.SetActive(nearOk);
        farReticle.gameObject.SetActive(farOk);

        float t = initialized ? 1f - Mathf.Exp(-screenSmoothing * Time.deltaTime) : 1f;
        nearScreenPos = Vector3.Lerp(nearScreenPos, nearTarget, t);
        farScreenPos  = Vector3.Lerp(farScreenPos, farTarget, t);
        nearReticle.position = nearScreenPos;
        farReticle.position  = farScreenPos;
        initialized = true;

        // --- On-target tint ---
        bool onTarget = SenseTarget(origin, dir);
        Color c = onTarget ? onTargetColor : normalColor;
        Tint(nearImages, c);
        Tint(farImages, c);

        // --- Hit pulse on the far reticle ---
        pulse = Mathf.Max(0f, pulse - pulseDecay * Time.deltaTime * pulse);
        if (pulse < 0.01f) pulse = 0f;
        farReticle.localScale = Vector3.one * (1f + (pulseScale - 1f) * pulse);
    }

    bool Project(Vector3 worldPoint, out Vector3 screenPos)
    {
        screenPos = cam.WorldToScreenPoint(worldPoint);
        if (screenPos.z <= 0f) return false; // behind the camera
        return true;
    }

    bool SenseTarget(Vector3 origin, Vector3 dir)
    {
        if (!Physics.SphereCast(origin, senseRadius, dir, out RaycastHit hit,
                                senseRange, senseMask, QueryTriggerInteraction.Ignore))
            return false;

        if (hit.transform.root == ship.transform.root) return false;
        return hit.transform.GetComponentInParent<IDamageable>() != null;
    }

    static void Tint(Image[] images, Color c)
    {
        if (images == null) return;
        foreach (var img in images)
            img.color = c;
    }
}
