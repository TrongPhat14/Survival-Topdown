using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health), typeof(Rigidbody))]
public sealed class OrbitingSwords : MonoBehaviour
{
    public const int MaxSwords = 3;

    [SerializeField] private OrbitingSwordData data;
    [SerializeField] private SpriteRenderer swordPrefab;

    private const float BladeStart = -0.13f;
    private const float BladeTip = 0.44f;

    private readonly Collider[] hitBuffer = new Collider[32];
    private readonly List<RecentHit> recentHits = new List<RecentHit>(16);
    private readonly SpriteRenderer[] swords = new SpriteRenderer[MaxSwords];
    private Health health;
    private Rigidbody body;
    private Camera viewCamera;
    private float startTime;

    public int Count { get; private set; }
    public OrbitingSwordData Data => data;
    public bool CanCollect => isActiveAndEnabled && !health.IsDead && Count < MaxSwords;

    private void Awake()
    {
        health = GetComponent<Health>();
        body = GetComponent<Rigidbody>();
        if (data == null || swordPrefab == null)
        {
            Debug.LogError("OrbitingSwords needs sword data and a sword prefab.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < swords.Length; i++)
        {
            swords[i] = Instantiate(swordPrefab, transform);
            swords[i].gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        health.Died += HandleDeath;
        RefreshVisibility();
    }

    private void OnDisable()
    {
        health.Died -= HandleDeath;
        RefreshVisibility();
        recentHits.Clear();
    }

    public bool TryAddSword()
    {
        if (!CanCollect)
        {
            return false;
        }

        if (Count == 0)
        {
            startTime = Time.time;
        }

        Count++;
        UpdateVisuals();
        RefreshVisibility();
        return true;
    }

    private void FixedUpdate()
    {
        if (Count == 0 || health.IsDead)
        {
            return;
        }

        float now = Time.fixedTime;
        for (int i = recentHits.Count - 1; i >= 0; i--)
        {
            RecentHit hit = recentHits[i];
            if (hit.Target == null || hit.Target.IsDead || now >= hit.ReadyTime)
            {
                recentHits.RemoveAt(i);
            }
        }

        for (int i = 0; i < Count && Time.timeScale > 0f; i++)
        {
            GetSwordPose(i, now, body.position, out Vector3 position, out Vector3 bladeDirection);
            DamageEnemies(position, bladeDirection, now);
        }
    }

    private void LateUpdate()
    {
        if (Count > 0)
        {
            UpdateVisuals();
        }
    }

    private void UpdateVisuals()
    {
        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        for (int i = 0; i < Count; i++)
        {
            GetSwordPose(i, Time.time, transform.position, out Vector3 position, out Vector3 bladeDirection);
            Vector3 forward = viewCamera != null ? viewCamera.transform.forward : Vector3.down;
            Vector3 bladeUp = Vector3.ProjectOnPlane(bladeDirection, forward);
            if (bladeUp.sqrMagnitude < 0.001f)
            {
                bladeUp = viewCamera != null ? viewCamera.transform.up : Vector3.forward;
            }

            swords[i].transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, bladeUp));
        }
    }

    private void GetSwordPose(
        int index, float time, Vector3 center, out Vector3 position, out Vector3 bladeDirection)
    {
        float turns = Mathf.Max(0f, time - startTime) / data.SecondsPerRevolution;
        float angle = (Mathf.Repeat(turns, 1f) + index / (float)Count) * (2f * Mathf.PI);
        bladeDirection = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        position = center + bladeDirection * data.OrbitRadius + Vector3.up * data.OrbitHeight;
    }

    private void DamageEnemies(Vector3 position, Vector3 bladeDirection, float now)
    {
        int hitCount = Physics.OverlapCapsuleNonAlloc(
            position + bladeDirection * BladeStart,
            position + bladeDirection * BladeTip,
            data.BladeRadius,
            hitBuffer,
            data.EnemyLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount && Time.timeScale > 0f; i++)
        {
            Health target = hitBuffer[i].GetComponentInParent<Health>();
            if (target != null && !target.IsDead && !HasRecentHit(target))
            {
                recentHits.Add(new RecentHit(target, now + data.TargetCooldown));
                target.TakeDamage(data.Damage);
            }
        }
    }

    private bool HasRecentHit(Health target)
    {
        foreach (RecentHit hit in recentHits)
        {
            if (hit.Target == target)
            {
                return true;
            }
        }

        return false;
    }

    private void HandleDeath()
    {
        Count = 0;
        RefreshVisibility();
        recentHits.Clear();
    }

    private void RefreshVisibility()
    {
        for (int i = 0; i < swords.Length; i++)
        {
            if (swords[i] != null)
            {
                swords[i].gameObject.SetActive(isActiveAndEnabled && !health.IsDead && i < Count);
            }
        }
    }

    private readonly struct RecentHit
    {
        public readonly Health Target;
        public readonly float ReadyTime;

        public RecentHit(Health target, float readyTime)
        {
            Target = target;
            ReadyTime = readyTime;
        }
    }
}
