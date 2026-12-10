using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class WaveController : MonoBehaviour
{
    public enum WaveState
    {
        Idle,
        Preparing,
        Spawning,
        Fighting,
        Completed
    }

    [SerializeField] private WaveData[] waves;
    [SerializeField] private EnemyFactory enemyFactory;
    [SerializeField] private Transform spawnPointRoot;
    [SerializeField, Min(0f)] private float preparationDuration = 2f;
    [SerializeField] private bool playOnStart = true;

    [Header("Final Wave Boss")]
    [SerializeField] private GolemBossController finalBossPrefab;
    [SerializeField, Min(0f)] private float bossArrivalDelay = 1.2f;

    private readonly List<Transform> spawnPoints = new();
    private Coroutine waveRoutine;
    private int aliveEnemyCount;
    private bool playerDefeated;

    public event Action<int> WaveStarted;
    public event Action<int> WaveCompleted;
    public event Action<int> AliveEnemyCountChanged;
    public event Action<GolemBossController> ActiveBossChanged;
    public event Action AllWavesCompleted;

    public WaveState State { get; private set; } = WaveState.Idle;
    public int CurrentWave { get; private set; }
    public int AliveEnemyCount => aliveEnemyCount;
    public GolemBossController ActiveBoss { get; private set; }
    public int TotalWaves => waves != null ? waves.Length : 0;

    private void Awake()
    {
        CacheSpawnPoints();
        RegisterEnemyPrefabs();
    }

    private void OnEnable()
    {
        if (enemyFactory != null)
        {
            enemyFactory.EnemyDefeated += HandleEnemyDefeated;
        }
        PlayerController.PlayerDied += HandlePlayerDied;
    }

    private void Start()
    {
        if (playOnStart)
        {
            StartWaves();
        }
    }

    private void OnDisable()
    {
        if (enemyFactory != null)
        {
            enemyFactory.EnemyDefeated -= HandleEnemyDefeated;
        }
        PlayerController.PlayerDied -= HandlePlayerDied;
        SetActiveBoss(null);

        if (waveRoutine != null)
        {
            StopCoroutine(waveRoutine);
            waveRoutine = null;
        }
    }

    public void StartWaves()
    {
        if (waveRoutine != null || playerDefeated)
        {
            return;
        }

        if (enemyFactory == null || spawnPoints.Count == 0)
        {
            Debug.LogError("WaveController is missing EnemyFactory or spawn points.", this);
            return;
        }

        if (TotalWaves == 0)
        {
            Debug.LogWarning("WaveController has no WaveData assigned.", this);
            return;
        }

        waveRoutine = StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        SetAliveEnemyCount(0);

        for (int waveIndex = 0; waveIndex < waves.Length; waveIndex++)
        {
            WaveData wave = waves[waveIndex];
            if (wave == null)
            {
                continue;
            }

            CurrentWave = waveIndex + 1;
            State = WaveState.Preparing;
            WaveStarted?.Invoke(CurrentWave);

            if (preparationDuration > 0f)
            {
                yield return new WaitForSeconds(preparationDuration);
            }

            State = WaveState.Spawning;
            yield return SpawnWave(wave);

            State = WaveState.Fighting;
            while (aliveEnemyCount > 0 && !playerDefeated)
            {
                yield return null;
            }

            if (waveIndex == waves.Length - 1 && finalBossPrefab != null && !playerDefeated)
            {
                if (bossArrivalDelay > 0f)
                {
                    yield return new WaitForSeconds(bossArrivalDelay);
                }

                if (playerDefeated || !SpawnFinalBoss())
                {
                    waveRoutine = null;
                    yield break;
                }

                while (aliveEnemyCount > 0 && !playerDefeated)
                {
                    yield return null;
                }

                SetActiveBoss(null);
            }

            if (playerDefeated)
            {
                waveRoutine = null;
                yield break;
            }

            State = WaveState.Completed;
            WaveCompleted?.Invoke(CurrentWave);
        }

        waveRoutine = null;
        AllWavesCompleted?.Invoke();
    }

    private IEnumerator SpawnWave(WaveData wave)
    {
        foreach (WaveData.SpawnGroup group in wave.SpawnGroups)
        {
            if (group == null || group.EnemyPrefab == null)
            {
                continue;
            }

            int spawnCount = group.RollCount();

            for (int i = 0; i < spawnCount; i++)
            {
                if (playerDefeated)
                {
                    yield break;
                }

                Transform spawnPoint = spawnPoints[
                    UnityEngine.Random.Range(0, spawnPoints.Count)];
                EnemyController enemy = enemyFactory.Spawn(
                    group.EnemyPrefab,
                    spawnPoint.position,
                    spawnPoint.rotation);

                if (enemy != null)
                {
                    SetAliveEnemyCount(aliveEnemyCount + 1);
                }

                if (group.SpawnInterval > 0f)
                {
                    yield return new WaitForSeconds(group.SpawnInterval);
                }
            }
        }
    }

    private bool SpawnFinalBoss()
    {
        Transform spawnPoint = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Count)];
        GolemBossController boss = enemyFactory.Spawn(finalBossPrefab, spawnPoint.position, spawnPoint.rotation)
            as GolemBossController;
        if (boss == null)
        {
            Debug.LogError("The final wave could not spawn its boss.", this);
            return false;
        }

        SetAliveEnemyCount(aliveEnemyCount + 1);
        SetActiveBoss(boss);

        return true;
    }

    private void HandlePlayerDied()
    {
        playerDefeated = true;
        SetActiveBoss(null);
    }

    private void HandleEnemyDefeated(EnemyController enemy)
    {
        SetAliveEnemyCount(Mathf.Max(0, aliveEnemyCount - 1));
        if (enemy == ActiveBoss)
        {
            SetActiveBoss(null);
        }
    }

    private void SetAliveEnemyCount(int count)
    {
        if (aliveEnemyCount != count)
        {
            aliveEnemyCount = count;
            AliveEnemyCountChanged?.Invoke(count);
        }
    }

    private void SetActiveBoss(GolemBossController boss)
    {
        if (ActiveBoss == boss)
        {
            return;
        }

        ActiveBoss = boss;
        ActiveBossChanged?.Invoke(boss);
    }

    private void CacheSpawnPoints()
    {
        spawnPoints.Clear();

        if (spawnPointRoot == null)
        {
            return;
        }

        for (int i = 0; i < spawnPointRoot.childCount; i++)
        {
            Transform spawnPoint = spawnPointRoot.GetChild(i);
            if (spawnPoint.gameObject.activeInHierarchy)
            {
                spawnPoints.Add(spawnPoint);
            }
        }
    }

    private void RegisterEnemyPrefabs()
    {
        if (enemyFactory == null || waves == null)
        {
            return;
        }

        if (finalBossPrefab != null)
        {
            enemyFactory.Register(finalBossPrefab, 1);
        }

        foreach (WaveData wave in waves)
        {
            if (wave == null)
            {
                continue;
            }

            foreach (WaveData.SpawnGroup group in wave.SpawnGroups)
            {
                if (group != null && group.EnemyPrefab != null)
                {
                    enemyFactory.Register(group.EnemyPrefab);
                }
            }
        }
    }

}
