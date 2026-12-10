using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class GolemBossController : EnemyController
{
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");
    private static readonly int Idle = Animator.StringToHash("Base Layer.IDLE");
    private static readonly int Slam = Animator.StringToHash("Base Layer.Attack 2");

    [Header("Ground Slam")]
    [SerializeField, Min(0.1f)] private float slamRadius = 3.8f;
    [SerializeField, Min(0.1f)] private float slamWindup = 0.9f;
    [SerializeField, Min(0f)] private float slamRecovery = 1.15f;
    [SerializeField] private GameObject slamEffect;

    [Header("Charge")]
    [SerializeField, Min(0.1f)] private float chargeRange = 10.5f;
    [SerializeField, Min(0.1f)] private float chargeWidth = 2.2f;
    [SerializeField, Min(0.1f)] private float chargeWindup = 0.75f;
    [SerializeField, Min(0.1f)] private float chargeSpeed = 14f;
    [SerializeField, Min(0f)] private float chargeDamage = 32f;
    [SerializeField, Min(0f)] private float chargeRecovery = 2.25f;
    [Tooltip("Time after the lunge ends before another charge can begin, including recovery.")]
    [SerializeField, Min(0f)] private float chargeCooldown = 6f;

    [Header("Ground Warnings")]
    [SerializeField] private Sprite circleFill;
    [SerializeField] private Sprite circleRing;

    private NavMeshAgent agent;
    private Health bossHealth;
    private WaitForFixedUpdate fixedStep;
    private VfxPool vfxPool;
    private GameObject warningRoot;
    private SpriteRenderer slamRing;
    private SpriteRenderer slamFill;
    private SpriteRenderer lane;
    private SpriteRenderer laneProgress;
    private Sprite squareSprite;
    private bool busy;
    private bool preferCharge;
    private float attackReadyTime;
    private float chargeReadyTime;
    private float nextRepathTime;

    public Health BossHealth => bossHealth;
    public string DisplayName => Data.DisplayName;

    protected override void Awake()
    {
        base.Awake();
        agent = GetComponent<NavMeshAgent>();
        bossHealth = GetComponent<Health>();
        fixedStep = new WaitForFixedUpdate();
        if (ModelAnimator != null)
        {
            ModelAnimator.applyRootMotion = false;
        }
        CreateWarnings();

        if (slamEffect != null)
        {
            vfxPool = VfxPool.FindOrCreate();
            vfxPool.Register(slamEffect, 1, 2);
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        busy = false;
        preferCharge = false;
        attackReadyTime = Time.time + 0.8f;
        chargeReadyTime = Time.time;
        nextRepathTime = 0f;
    }

    protected override void OnDisable()
    {
        StopAllCoroutines();
        OnCombatStopped();
        base.OnDisable();
    }

    protected override void Update()
    {
        if (busy || bossHealth.IsDead || !HasLivingTarget || Time.timeScale <= 0f)
        {
            return;
        }

        SetMoving(Motor.IsMoving);
        Vector3 towardTarget = FlatOffset(transform.position, Target.position);
        float targetDistance = towardTarget.magnitude;
        bool canSlam = targetDistance <= slamRadius;

        if (Time.time >= attackReadyTime)
        {
            if (Time.time >= chargeReadyTime && (!canSlam || preferCharge) &&
                targetDistance <= chargeRange &&
                TryGetChargeRoute(towardTarget, targetDistance, out Vector3 direction, out float chargeDistance))
            {
                StartAttack(Charge(direction, chargeDistance), direction);
                return;
            }

            if (canSlam)
            {
                StartAttack(GroundSlam(), towardTarget);
                return;
            }
        }
        else if (canSlam)
        {
            Motor.Stop();
            SetMoving(false);
            Face(towardTarget);
            return;
        }

        if (Time.time >= nextRepathTime)
        {
            nextRepathTime = Time.time + Data.RepathInterval;
            Motor.SetDestination(Target.position);
        }
    }

    private void StartAttack(IEnumerator attack, Vector3 aim)
    {
        Motor.Stop();
        SetMoving(false);
        Face(aim);
        busy = true;
        StartCoroutine(attack);
    }

    private IEnumerator GroundSlam()
    {
        Vector3 center = transform.position;
        PlayState(Slam);
        PositionWarning(slamRing, center, Quaternion.identity, slamRadius * 2f, slamRadius * 2f);
        SetWarning(true, false);

        float elapsed = 0f;
        while (elapsed < slamWindup)
        {
            float diameter = Mathf.Max(0.02f, elapsed / slamWindup) * slamRadius * 2f;
            PositionWarning(slamFill, center, Quaternion.identity, diameter, diameter);
            yield return null;
            elapsed += Time.deltaTime;
        }

        HideWarning();
        if (slamEffect != null && vfxPool != null)
        {
            vfxPool.Play(slamEffect, center, slamEffect.transform.rotation, slamRadius / 2.5f);
        }

        if (HasLivingTarget && FlatOffset(center, Target.position).sqrMagnitude <= slamRadius * slamRadius)
        {
            DamageTarget(Data.AttackDamage);
        }
        if (!HasLivingTarget)
        {
            yield break;
        }

        yield return new WaitForSeconds(slamRecovery);
        FinishAttack(true);
    }

    private bool TryGetChargeRoute(
        Vector3 towardTarget, float targetDistance, out Vector3 direction, out float distance)
    {
        direction = Vector3.zero;
        distance = 0f;
        if (!agent.enabled || !agent.isOnNavMesh || targetDistance < 0.05f)
        {
            return false;
        }

        Vector3 start = transform.position;
        direction = towardTarget / targetDistance;
        Vector3 end = start + direction * chargeRange;
        if (agent.Raycast(end, out NavMeshHit edge))
        {
            end = edge.position;
        }

        distance = Mathf.Clamp(Vector3.Dot(FlatOffset(start, end), direction), 0f, chargeRange);
        return distance >= Mathf.Max(0.5f, targetDistance);
    }

    private IEnumerator Charge(Vector3 direction, float distance)
    {
        Vector3 start = transform.position;
        SetWarning(false, true);
        ShowLane(lane, start, direction, distance);
        float elapsed = 0f;
        while (elapsed < chargeWindup)
        {
            ShowLane(laneProgress, start, direction, Mathf.Max(0.02f, distance * elapsed / chargeWindup));
            yield return null;
            elapsed += Time.deltaTime;
        }

        HideWarning();
        PlayState(Idle);
        SetMoving(true);
        bool hitPlayer = false;
        float travelled = 0f;
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        // Step along the locked route and check the segment so a fast lunge cannot skip the player.
        while (travelled < distance && agent.enabled && agent.isOnNavMesh && HasLivingTarget)
        {
            float step = Mathf.Min(chargeSpeed * Time.fixedDeltaTime, distance - travelled);
            Vector3 before = agent.nextPosition;
            // Recheck the NavMesh in case the route changed during the windup.
            Vector3 next = before + direction * step;
            bool reachedEdge = agent.Raycast(next, out NavMeshHit edgeHit);
            if (reachedEdge)
            {
                next = edgeHit.position;
            }

            agent.Move(next - before);
            yield return fixedStep;
            if (!HasLivingTarget || !agent.enabled || !agent.isOnNavMesh)
            {
                break;
            }

            Vector3 after = agent.nextPosition;
            travelled += step;

            float targetDistanceAlongLane = Vector3.Dot(FlatOffset(start, Target.position), direction);
            if (!hitPlayer && targetDistanceAlongLane >= 0f && targetDistanceAlongLane <= distance &&
                DistanceToSegmentSquared(Target.position, before, after) <= chargeWidth * chargeWidth * 0.25f)
            {
                hitPlayer = true;
                DamageTarget(chargeDamage);
            }
            if (!HasLivingTarget || reachedEdge)
            {
                break;
            }
        }

        Motor.Stop();
        SetMoving(false);
        if (!HasLivingTarget)
        {
            yield break;
        }

        chargeReadyTime = Time.time + chargeCooldown;
        PlayState(Idle);
        yield return new WaitForSeconds(chargeRecovery);
        FinishAttack(false);
    }

    protected override void OnCombatStopped()
    {
        HideWarning();
        busy = false;
        Motor.Stop();
    }

    private void FinishAttack(bool preferChargeNext)
    {
        PlayState(Idle);
        preferCharge = preferChargeNext;
        busy = false;
        nextRepathTime = 0f;
        attackReadyTime = Time.time + 0.15f;
    }

    private void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }

    private void SetMoving(bool moving)
    {
        if (ModelAnimator != null)
        {
            ModelAnimator.SetBool(IsMoving, moving);
        }
    }

    private void PlayState(int state)
    {
        if (ModelAnimator != null && ModelAnimator.HasState(0, state))
        {
            ModelAnimator.CrossFadeInFixedTime(state, 0.08f);
        }
    }

    private void CreateWarnings()
    {
        warningRoot = new GameObject("Boss Ground Warnings");
        warningRoot.transform.SetParent(transform, false);
        squareSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f,
            Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * 0.5f,
            Texture2D.whiteTexture.width);
        slamRing = CreateWarning("Slam Ring", circleRing, new Color(1f, 0.31f, 0.12f, 0.95f), 12);
        slamFill = CreateWarning("Slam Fill", circleFill, new Color(1f, 0.21f, 0.08f, 0.27f), 11);
        lane = CreateWarning("Charge Lane", squareSprite, new Color(1f, 0.36f, 0.08f, 0.23f), 11);
        laneProgress = CreateWarning("Charge Progress", squareSprite, new Color(1f, 0.58f, 0.12f, 0.49f), 12);
        HideWarning();
    }

    private SpriteRenderer CreateWarning(string objectName, Sprite sprite, Color color, int order)
    {
        GameObject warning = new GameObject(objectName);
        warning.transform.SetParent(warningRoot.transform, false);
        SpriteRenderer renderer = warning.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    private void SetWarning(bool showSlam, bool showLane)
    {
        warningRoot.SetActive(true);
        slamRing.enabled = showSlam;
        slamFill.enabled = showSlam;
        lane.enabled = showLane;
        laneProgress.enabled = showLane;
    }

    private void ShowLane(SpriteRenderer renderer, Vector3 start, Vector3 direction, float length)
    {
        PositionWarning(renderer, start + direction * (length * 0.5f),
            Quaternion.LookRotation(direction, Vector3.up), chargeWidth, length);
    }

    private static void PositionWarning(
        SpriteRenderer renderer, Vector3 center, Quaternion rotation, float width, float length)
    {
        if (renderer.sprite == null)
        {
            return;
        }

        Vector3 size = renderer.sprite.bounds.size;
        renderer.transform.SetPositionAndRotation(center + Vector3.up * 0.07f,
            rotation * Quaternion.Euler(90f, 0f, 0f));
        renderer.transform.localScale = new Vector3(width / size.x, length / size.y, 1f);
    }

    private void HideWarning()
    {
        if (warningRoot != null)
        {
            warningRoot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (squareSprite != null)
        {
            Destroy(squareSprite);
        }
    }

    private static Vector3 FlatOffset(Vector3 start, Vector3 end)
    {
        Vector3 offset = end - start;
        offset.y = 0f;
        return offset;
    }

    private static float DistanceToSegmentSquared(Vector3 point, Vector3 start, Vector3 end)
    {
        Vector3 segment = FlatOffset(start, end);
        Vector3 offset = FlatOffset(start, point);
        float t = segment.sqrMagnitude > 0.0001f
            ? Mathf.Clamp01(Vector3.Dot(offset, segment) / segment.sqrMagnitude)
            : 0f;
        return (offset - t * segment).sqrMagnitude;
    }
}
