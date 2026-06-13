using UnityEngine;

public interface IDamageable
{
    void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal);
}

/// <summary>
/// Raycast-stepped projectile: each physics tick it casts from its previous
/// position to its next one, so fast shots can't tunnel through thin colliders.
/// No Rigidbody or Collider needed on the prefab.
///
/// v2: fires the static AnyHit event when damage lands, so HUD elements
/// (hit markers, reticle pulse) can react without scene references.
/// </summary>
public class Projectile : MonoBehaviour
{
    /// <summary>(ownerRoot, hitPoint) — raised only when damage was dealt.</summary>
    public static event System.Action<Transform, Vector3> AnyHit;

    [SerializeField] LayerMask hitMask = ~0;

    Vector3 velocity;
    float lifeRemaining;
    float damage;
    Transform ownerRoot;

    public void Launch(Vector3 velocity, float lifetime, float damage, Transform ownerRoot)
    {
        this.velocity = velocity;
        this.lifeRemaining = lifetime;
        this.damage = damage;
        this.ownerRoot = ownerRoot;
        transform.rotation = Quaternion.LookRotation(velocity);
    }

    void FixedUpdate()
    {
        lifeRemaining -= Time.fixedDeltaTime;
        if (lifeRemaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 start = transform.position;
        Vector3 step = velocity * Time.fixedDeltaTime;

        if (Physics.Raycast(start, step.normalized, out RaycastHit hit, step.magnitude,
                            hitMask, QueryTriggerInteraction.Ignore))
        {
            if (ownerRoot == null || hit.transform.root != ownerRoot)
            {
                var damageable = hit.transform.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(damage, hit.point, hit.normal);
                    AnyHit?.Invoke(ownerRoot, hit.point);
                }
                Destroy(gameObject);
                return;
            }
        }

        transform.position = start + step;
    }
}
