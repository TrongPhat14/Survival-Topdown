using UnityEngine;

[CreateAssetMenu(fileName = "OrbitingSword", menuName = "Survival/Combat/Orbiting Sword")]
public sealed class OrbitingSwordData : ScriptableObject
{
    [Header("Drop")]
    [SerializeField, Range(0f, 1f)] private float dropChance = 0.15f;
    [SerializeField, Min(0.1f)] private float pickupLifetime = 12f;
    [SerializeField, Min(0.1f)] private float pickupRadius = 0.65f;

    [Header("Orbit")]
    [SerializeField, Min(0.1f)] private float orbitRadius = 1.6f;
    [SerializeField, Min(0f)] private float orbitHeight = 0.9f;
    [SerializeField, Min(0.1f)] private float secondsPerRevolution = 2f;

    [Header("Blade")]
    [SerializeField, Min(0f)] private float damage = 15f;
    [SerializeField, Min(0.02f)] private float targetCooldown = 0.5f;
    [SerializeField, Min(0.01f)] private float bladeRadius = 0.16f;
    [SerializeField] private LayerMask enemyLayers = 1 << 6;

    public float DropChance => Mathf.Clamp01(dropChance);
    public float PickupLifetime => Mathf.Max(0.1f, pickupLifetime);
    public float PickupRadius => Mathf.Max(0.1f, pickupRadius);
    public float OrbitRadius => Mathf.Max(0.1f, orbitRadius);
    public float OrbitHeight => orbitHeight;
    public float SecondsPerRevolution => Mathf.Max(0.1f, secondsPerRevolution);
    public float Damage => damage;
    public float TargetCooldown => Mathf.Max(0.02f, targetCooldown);
    public float BladeRadius => Mathf.Max(0.01f, bladeRadius);
    public LayerMask EnemyLayers => enemyLayers;
}
