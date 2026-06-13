using UnityEngine;

/// <summary>
/// Shootable placeholder target. Flashes on hit, "dies" by hiding itself,
/// respawns after a delay with full health.
/// </summary>
public class TargetDummy : MonoBehaviour, IDamageable
{
    [SerializeField] float maxHealth = 50f;
    [SerializeField] float respawnDelay = 3f;
    [SerializeField] Color flashColor = Color.red;
    [SerializeField] float flashDuration = 0.1f;

    float health;
    Renderer[] renderers;
    Collider[] colliders;
    MaterialPropertyBlock propBlock;
    float flashUntil;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP lit
    static readonly int ColorId = Shader.PropertyToID("_Color");         // built-in fallback

    void Awake()
    {
        health = maxHealth;
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();
        propBlock = new MaterialPropertyBlock();
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (health <= 0f) return;

        health -= amount;
        flashUntil = Time.time + flashDuration;
        SetFlash(true);

        if (health <= 0f) Die();
    }

    void Update()
    {
        if (flashUntil > 0f && Time.time >= flashUntil)
        {
            flashUntil = 0f;
            SetFlash(false);
        }
    }

    void SetFlash(bool on)
    {
        foreach (var r in renderers)
        {
            r.GetPropertyBlock(propBlock);
            if (on)
            {
                propBlock.SetColor(BaseColorId, flashColor);
                propBlock.SetColor(ColorId, flashColor);
            }
            else
            {
                propBlock.Clear();
            }
            r.SetPropertyBlock(propBlock);
        }
    }

    void Die()
    {
        foreach (var r in renderers) r.enabled = false;
        foreach (var c in colliders) c.enabled = false;
        Invoke(nameof(Respawn), respawnDelay);
    }

    void Respawn()
    {
        health = maxHealth;
        SetFlash(false);
        foreach (var r in renderers) r.enabled = true;
        foreach (var c in colliders) c.enabled = true;
    }
}
