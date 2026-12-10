using UnityEngine;

[DisallowMultipleComponent]
public sealed class SwordDropSpawner : MonoBehaviour
{
    [SerializeField] private EnemyFactory enemyFactory;
    [SerializeField] private OrbitingSwords playerSwords;
    [SerializeField] private SwordPickup pickupPrefab;
    [SerializeField, Min(1)] private int poolCapacity = 8;

    private SwordPickup[] pickups;
    private OrbitingSwordData data;
    private Rigidbody playerBody;
    private Health playerHealth;

    private void Awake()
    {
        if (enemyFactory == null || playerSwords == null || pickupPrefab == null || playerSwords.Data == null)
        {
            Debug.LogError("SwordDropSpawner needs an enemy factory, a player with sword data and a pickup prefab.", this);
            enabled = false;
            return;
        }

        data = playerSwords.Data;
        playerBody = playerSwords.GetComponent<Rigidbody>();
        playerHealth = playerSwords.GetComponent<Health>();
        pickups = new SwordPickup[Mathf.Max(1, poolCapacity)];
        for (int i = 0; i < pickups.Length; i++)
        {
            pickups[i] = Instantiate(pickupPrefab, transform);
            pickups[i].gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        enemyFactory.EnemyDefeated += HandleEnemyDefeated;
        playerHealth.Died += HandlePlayerDied;
    }

    private void OnDisable()
    {
        if (enemyFactory != null)
        {
            enemyFactory.EnemyDefeated -= HandleEnemyDefeated;
        }
        if (playerHealth != null)
        {
            playerHealth.Died -= HandlePlayerDied;
        }

        ClearPickups();
    }

    private void HandleEnemyDefeated(EnemyController enemy)
    {
        if (playerSwords == null || !playerSwords.CanCollect || data.DropChance <= 0f ||
            (data.DropChance < 1f && Random.value >= data.DropChance))
        {
            return;
        }

        foreach (SwordPickup pickup in pickups)
        {
            if (!pickup.gameObject.activeSelf)
            {
                pickup.Spawn(enemy.transform.position);
                return;
            }
        }
    }

    private void FixedUpdate()
    {
        if (playerBody == null || playerSwords == null)
        {
            enabled = false;
            return;
        }

        Vector3 playerPosition = playerBody.position;
        float radiusSquared = data.PickupRadius * data.PickupRadius;

        foreach (SwordPickup pickup in pickups)
        {
            if (!pickup.gameObject.activeSelf)
            {
                continue;
            }

            if (pickup.IsExpired(data.PickupLifetime))
            {
                pickup.gameObject.SetActive(false);
                continue;
            }

            // Collection is measured on the arena floor, independently of the animation.
            Vector3 offset = pickup.transform.position - playerPosition;
            offset.y = 0f;
            if (offset.sqrMagnitude <= radiusSquared && playerSwords.TryAddSword())
            {
                pickup.gameObject.SetActive(false);
            }
        }
    }

    private void HandlePlayerDied()
    {
        // The player and its body are destroyed after the death animation.
        enabled = false;
    }

    private void ClearPickups()
    {
        if (pickups == null)
        {
            return;
        }

        foreach (SwordPickup pickup in pickups)
        {
            if (pickup != null)
            {
                pickup.gameObject.SetActive(false);
            }
        }
    }
}
