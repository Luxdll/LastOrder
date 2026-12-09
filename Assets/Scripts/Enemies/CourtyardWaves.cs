using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class CourtyardWaves : MonoBehaviour
{
    [SerializeField] private RunSession session;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private ZombieMovement zombiePrefab;
    [SerializeField] private ZombieMovement runnerPrefab;
    [SerializeField] private Transform spawnPointsRoot;
    [SerializeField, Min(1)] private int waveCount = 3;
    [SerializeField, Min(1)] private int zombiesPerWave = 4;
    [SerializeField, Min(1f)] private float waveInterval = 10f;
    [SerializeField, Min(1)] private int maxAlive = 8;
    [SerializeField, Min(1f)] private float minPlayerDistance = 6f;
    [SerializeField, Min(1f)] private float minZombieDistance = 3.5f;

    private readonly List<Health> zombies = new();
    private readonly List<Health> runners = new();
    private NavMeshPath path;
    private NavMeshQueryFilter navigationFilter;
    private int nextWave;
    private int pendingZombies;
    private int spawnedCount;
    private int nextSpawnPoint;
    private float nextAttemptTime;
    private bool hasStarted;
    private bool bossSpawned;
    private Health bossHealth;

    [SerializeField] private ZombieMovement bossPrefab;

    public Health BossHealth => bossHealth;
    public bool IsBossDefeated { get; private set; }
    public int AliveCount => CountAlive(zombies);

    public int KilledCount { get; private set; }

    private void Awake()
    {
        path = new NavMeshPath();
    }

    public void Begin()
    {
        if (hasStarted)
            return;

        if (session == null || player == null || zombiePrefab == null ||
            spawnPointsRoot == null || spawnPointsRoot.childCount == 0 ||
            !zombiePrefab.TryGetComponent(out NavMeshAgent agent) ||
            zombiePrefab.GetComponent<Health>() == null)
        {
            Debug.LogError("Проверь ссылки Courtyard Waves: игрок, сессия, префаб и точки появления.", this);
            return;
        }

        if (runnerPrefab != null &&
            (!runnerPrefab.TryGetComponent(out NavMeshAgent runnerAgent) ||
             runnerPrefab.GetComponent<Health>() == null ||
             runnerAgent.agentTypeID != agent.agentTypeID))
        {
            Debug.LogError("Проверь префаб бегуна во дворе: Health и тот же Agent Type.", this);
            return;
        }

        if (bossPrefab == null ||
            !bossPrefab.TryGetComponent(out NavMeshAgent bossAgent) ||
            bossPrefab.GetComponent<Health>() == null ||
            bossAgent.agentTypeID != agent.agentTypeID)
        {
            Debug.LogError("Проверь Boss Prefab во дворе: Health и тот же Agent Type.", this);
            return;
        }

        navigationFilter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = NavMesh.AllAreas
        };

        nextSpawnPoint = Random.Range(0, spawnPointsRoot.childCount);
        hasStarted = true;
    }

    // Called only while the courtyard gate countdown is running.
    public void Tick(float elapsed)
    {
        if (!hasStarted || session.IsFinished || !player.isActiveAndEnabled)
            return;

        while (nextWave < waveCount && elapsed >= nextWave * waveInterval)
        {
            pendingZombies += zombiesPerWave;
            nextWave++;
        }

        if (Time.time < nextAttemptTime || pendingZombies == 0)
            return;

        nextAttemptTime = Time.time + 0.4f;

        while (pendingZombies > 0 && CountAlive(zombies) < maxAlive)
        {
            if (!TrySpawn())
                break;

            pendingZombies--;
        }
    }

    public void TickBoss()
    {
        pendingZombies = 0;

        if (!hasStarted || bossSpawned || session.IsFinished ||
            !player.isActiveAndEnabled || AliveCount > 0 || Time.time < nextAttemptTime)
        {
            return;
        }

        nextAttemptTime = Time.time + 0.4f;
        TrySpawn(true);
    }

    private bool TrySpawn(bool spawnBoss = false)
    {
        if (!NavMesh.SamplePosition(player.transform.position,
            out NavMeshHit targetHit, 2.5f, navigationFilter))
        {
            return false;
        }

        bool spawnRunner = !spawnBoss && runnerPrefab != null &&
            (spawnedCount + 1) % zombiesPerWave == 0 && CountAlive(runners) == 0;
        ZombieMovement prefab = spawnBoss
            ? bossPrefab
            : spawnRunner ? runnerPrefab : zombiePrefab;

        Physics.SyncTransforms();

        for (int attempt = 0; attempt < spawnPointsRoot.childCount * 3; attempt++)
        {
            Transform point = spawnPointsRoot.GetChild(nextSpawnPoint);
            nextSpawnPoint = (nextSpawnPoint + 1) % spawnPointsRoot.childCount;
            Vector2 offset = Random.insideUnitCircle * 1.2f;
            Vector3 candidate = point.position + new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, navigationFilter))
                continue;

            Vector3 direction = player.transform.position - hit.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < minPlayerDistance * minPlayerDistance ||
                !IsSeparated(hit.position) ||
                (spawnBoss
                    ? Physics.CheckCapsule(hit.position + Vector3.up * 0.8f,
                        hit.position + Vector3.up * 2f, 0.75f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    : Physics.CheckSphere(hit.position + Vector3.up * 0.9f, 0.6f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)))
            {
                continue;
            }

            if (!NavMesh.CalculatePath(hit.position, targetHit.position, navigationFilter, path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            ZombieMovement zombie = Instantiate(prefab, hit.position,
                Quaternion.LookRotation(direction), transform);
            zombie.Initialize(player);

            Health health = zombie.GetComponent<Health>();
            health.Died += HandleDeath;
            zombies.Add(health);

            if (spawnBoss)
            {
                bossSpawned = true;
                bossHealth = health;
                bossHealth.Died += HandleBossDeath;
            }
            else if (spawnRunner)
            {
                runners.Add(health);
            }

            spawnedCount++;
            return true;
        }

        // Retry later rather than place an enemy inside an obstacle or near the player.
        return false;
    }

    private bool IsSeparated(Vector3 position)
    {
        foreach (Health health in zombies)
        {
            if (health == null || health.IsDead)
                continue;

            Vector3 difference = health.transform.position - position;
            difference.y = 0f;

            if (difference.sqrMagnitude < minZombieDistance * minZombieDistance)
                return false;
        }

        return true;
    }

    private static int CountAlive(List<Health> group)
    {
        int count = 0;

        foreach (Health health in group)
        {
            if (health != null && !health.IsDead)
                count++;
        }

        return count;
    }

    private void HandleDeath()
    {
        if (session != null && !session.IsFinished)
            KilledCount++;
    }

    private void HandleBossDeath()
    {
        IsBossDefeated = true;
    }

    private void OnDestroy()
    {
        if (bossHealth != null)
            bossHealth.Died -= HandleBossDeath;

        foreach (Health health in zombies)
        {
            if (health != null)
                health.Died -= HandleDeath;
        }
    }
}
