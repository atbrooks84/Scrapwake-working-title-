using UnityEngine;

/// <summary>
/// Spawns projectiles from one or more muzzle points while the trigger is held.
/// Inherits the ship's velocity so shots track correctly at speed.
/// Slice 1 uses Instantiate/Destroy; swap for pooling (and server-side spawning
/// under NGO) in a later slice.
/// </summary>
public class WeaponSystem : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] Transform[] muzzles;          // alternates between them
    [SerializeField] Projectile projectilePrefab;

    [Header("Ballistics")]
    [SerializeField] float fireRate = 8f;          // rounds/sec
    [SerializeField] float muzzleVelocity = 140f;  // added to ship velocity
    [SerializeField] float projectileLifetime = 3f;
    [SerializeField] float damage = 10f;
    [SerializeField] float heatPerShot = 7f;

    /// <summary>Exposed for the targeting reticle's ballistic projection.</summary>
    public float MuzzleVelocity => muzzleVelocity;

    Rigidbody shipBody;
    ShipStatus shipStatus;
    bool triggerHeld;
    float cooldown;
    int muzzleIndex;

    void Awake()
    {
        shipBody = GetComponentInParent<Rigidbody>();
        shipStatus = GetComponentInParent<ShipStatus>();
    }

    /// <summary>Called by the flight controller. Keeps input ownership in one place.</summary>
    public void SetTrigger(bool held) => triggerHeld = held;

    void Update()
    {
        cooldown -= Time.deltaTime;
        if (triggerHeld && cooldown <= 0f)
        {
            FireOnce();
            cooldown = 1f / fireRate;
        }
    }

    void FireOnce()
    {
        if (muzzles == null || muzzles.Length == 0 || projectilePrefab == null) return;

        Transform muzzle = muzzles[muzzleIndex];
        muzzleIndex = (muzzleIndex + 1) % muzzles.Length;

        Vector3 inherited = shipBody != null ? shipBody.linearVelocity : Vector3.zero;
        Vector3 velocity = inherited + muzzle.forward * muzzleVelocity;

        Projectile p = Instantiate(projectilePrefab, muzzle.position, muzzle.rotation);
        p.Launch(velocity, projectileLifetime, damage, transform.root);

        if (shipStatus != null) shipStatus.AddHeat(heatPerShot);
    }
}
