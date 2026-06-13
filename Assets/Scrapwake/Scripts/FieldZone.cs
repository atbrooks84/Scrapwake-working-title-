using UnityEngine;

/// <summary>
/// A trigger volume that continuously affects any ShipStatus inside it.
/// Generic on purpose: a repair zone is positive repairRate, a damage zone is
/// negative, a coolant cloud is positive ventRate. The Wake's later hazards
/// reuse this same component — don't make a separate damage script.
///
/// Setup: empty GameObject + a Collider with Is Trigger ON (sphere/box).
/// The ship root needs a Collider too (any kind) for trigger detection.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FieldZone : MonoBehaviour
{
    [Header("Effect (per second)")]
    [Tooltip("Heat removed per second. Negative adds heat (hazard).")]
    [SerializeField] float ventRate = 30f;
    [Tooltip("Health restored per second. Negative deals damage (hazard).")]
    [SerializeField] float repairRate = 15f;

    [Header("Visual pulse (optional)")]
    [SerializeField] bool pulseEmission = false;
    [SerializeField] Renderer zoneRenderer;
    [SerializeField] Color zoneColor = new Color(0.3f, 0.7f, 1f, 1f);
    [SerializeField] float pulseSpeed = 2f;

    MaterialPropertyBlock propBlock;
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (!col.isTrigger)
        {
            Debug.LogWarning($"FieldZone on '{name}': collider should be a trigger. Forcing isTrigger = true.", this);
            col.isTrigger = true;
        }
        if (pulseEmission && zoneRenderer != null)
            propBlock = new MaterialPropertyBlock();
    }

    void OnTriggerStay(Collider other)
    {
        // ShipStatus may be on the root while the collider is a child, or vice versa.
        var status = other.GetComponentInParent<ShipStatus>();
        if (status == null || status.IsDead) return;

        float dt = Time.deltaTime;

        if (ventRate > 0f) status.VentHeat(ventRate * dt);
        else if (ventRate < 0f) status.AddHeat(-ventRate * dt);

        if (repairRate > 0f) status.Repair(repairRate * dt);
        else if (repairRate < 0f)
            status.TakeDamage(-repairRate * dt, transform.position, Vector3.up);
    }

    void Update()
    {
        if (!pulseEmission || zoneRenderer == null) return;
        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        zoneRenderer.GetPropertyBlock(propBlock);
        propBlock.SetColor(EmissionId, zoneColor * t);
        zoneRenderer.SetPropertyBlock(propBlock);
    }
}
