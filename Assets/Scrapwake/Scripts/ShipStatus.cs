using UnityEngine;
using System;

/// <summary>
/// Ship-wide vital state: health and heat. Single owner for both, so weapons,
/// field zones, projectiles, and (later) the netcode all read/write through
/// one component instead of scattered scripts.
///
/// HEAT: weapons add heat via AddHeat(). Heat dissipates passively. Above the
/// overheat threshold the ship takes self-damage at a rate scaled by how far
/// over it is — firing hot literally cooks your hull. OverheatFactor (0..1) is
/// exposed so individual weapons can apply family-specific penalties later.
///
/// HEALTH: damaged via IDamageable.TakeDamage (shared with TargetDummy, so
/// projectiles hit ships and dummies the same way). At zero health the ship
/// dies and respawns at its spawn pose after RespawnDelay (default 0).
///
/// ARCHITECTURE NOTE (netcode seam): all mutable state here is plain fields.
/// Under NGO these become NetworkVariables and the death/respawn flow runs
/// server-side. Keep zone/weapon code talking to the public API, not the fields.
/// </summary>
public class ShipStatus : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] float maxHealth = 100f;
    [SerializeField] float respawnDelay = 0f;        // adjustable; 0 for testing

    [Header("Heat")]
    [SerializeField] float maxHeat = 100f;
    [SerializeField] float heatDissipation = 18f;    // units/sec passive cooling
    [SerializeField, Range(0.5f, 1f)] float overheatThreshold = 0.85f; // fraction of max
    [SerializeField] float overheatDamageRate = 25f; // hull dmg/sec at full overheat

    [Header("Death/Respawn")]
    [SerializeField] bool resetHeatOnRespawn = true;

    // --- State ---
    float health;
    float heat;
    bool dead;
    Vector3 spawnPos;
    Quaternion spawnRot;
    Rigidbody rb;

    // --- Events (HUD, VFX, audio, score hooks) ---
    public event Action<float> HealthChanged;   // normalized 0..1
    public event Action<float> HeatChanged;      // normalized 0..1
    public event Action OverheatEntered;
    public event Action OverheatExited;
    public event Action Died;
    public event Action Respawned;

    bool wasOverheating;

    // --- Public read API ---
    public float Health01 => health / maxHealth;
    public float Heat01 => heat / maxHeat;
    public bool IsDead => dead;
    public bool IsOverheating => heat >= maxHeat * overheatThreshold;
    /// <summary>0 below threshold, ramps to 1 at max heat. For weapon penalties.</summary>
    public float OverheatFactor =>
        Mathf.InverseLerp(maxHeat * overheatThreshold, maxHeat, heat);

    void Awake()
    {
        health = maxHealth;
        heat = 0f;
        spawnPos = transform.position;
        spawnRot = transform.rotation;
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (dead) return;

        float dt = Time.deltaTime;

        // Passive cooling.
        if (heat > 0f)
        {
            SetHeat(heat - heatDissipation * dt);
        }

        // Overheat self-damage, scaled by how far over the line we are.
        if (IsOverheating)
        {
            float dmg = overheatDamageRate * OverheatFactor * dt;
            ApplyDamage(dmg);
        }

        // Overheat enter/exit edges for VFX/audio.
        bool now = IsOverheating;
        if (now && !wasOverheating) OverheatEntered?.Invoke();
        if (!now && wasOverheating) OverheatExited?.Invoke();
        wasOverheating = now;
    }

    // --- Heat API ---
    public void AddHeat(float amount)
    {
        if (dead || amount <= 0f) return;
        SetHeat(heat + amount);
    }

    void SetHeat(float value)
    {
        heat = Mathf.Clamp(value, 0f, maxHeat);
        HeatChanged?.Invoke(Heat01);
    }

    /// <summary>Field zones call this to vent heat (positive amount removed).</summary>
    public void VentHeat(float amount)
    {
        if (amount <= 0f) return;
        SetHeat(heat - amount);
    }

    // --- Health API ---
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (dead) return;
        ApplyDamage(amount);
    }

    /// <summary>Field zones call this to repair (positive amount added).</summary>
    public void Repair(float amount)
    {
        if (dead || amount <= 0f) return;
        SetHealth(health + amount);
    }

    void ApplyDamage(float amount)
    {
        if (amount <= 0f) return;
        SetHealth(health - amount);
        if (health <= 0f) Die();
    }

    void SetHealth(float value)
    {
        health = Mathf.Clamp(value, 0f, maxHealth);
        HealthChanged?.Invoke(Health01);
    }

    // --- Death / Respawn ---
    void Die()
    {
        if (dead) return;
        dead = true;
        Died?.Invoke();

        if (respawnDelay <= 0f) Respawn();
        else Invoke(nameof(Respawn), respawnDelay);
    }

    void Respawn()
    {
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        health = maxHealth;
        if (resetHeatOnRespawn) heat = 0f;
        dead = false;
        wasOverheating = false;

        HealthChanged?.Invoke(Health01);
        HeatChanged?.Invoke(Heat01);
        Respawned?.Invoke();
    }
}
