using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public sealed class DamageFeedback : MonoBehaviour
{
    [SerializeField] private bool shakeCamera;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Damaged += HandleDamaged;
    }

    private void OnDisable()
    {
        health.Damaged -= HandleDamaged;
    }

    private void HandleDamaged(float damage, DamageType damageType)
    {
        SoundManager.PlayAt(SoundId.Hit, transform.position);
        if (shakeCamera)
        {
            CameraShake.PlayPlayerDamaged();
        }
    }
}
