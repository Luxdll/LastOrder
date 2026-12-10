using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ParkingEnemies : MonoBehaviour
{
    [SerializeField] private RunSession session;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private ZombieMovement zombiePrefab;
    [SerializeField] private ZombieMovement runnerPrefab;
    [SerializeField] private Transform spawnPointsRoot;
    [SerializeField, Min(1)] private int totalEnemies = 6;
    [SerializeField, Min(1f)] private float minPlayerDistance = 7f;
    [SerializeField, Min(1f)] private float minZombieDistance = 4f;

    private readonly List<Health> enemies = new();
    private NavMeshPath path;
    private NavMeshQueryFilter navigationFilter;
    private int spawnedCount;
    private int nextSpawnPoint;
    private float nextAttemptTime;
    private bool hasStarted;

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
            Debug.LogError("Проверь ссылки Parking Enemies: сессия, игрок, префаб и точки появления.", this);
            return;
        }

        if (runnerPrefab != null &&
            (!runnerPrefab.TryGetComponent(out NavMeshAgent runnerAgent) ||
             runnerPrefab.GetComponent<Health>() == null ||
             runnerAgent.agentTypeID != agent.agentTypeID))
        {
            Debug.LogError("Проверь префаб бегуна парковки: Health и тот же Agent Type.", this);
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

    // ParkingStage owns when this encounter is allowed to spawn.
    public void Tick()
    {
        if (!hasStarted || session.IsFinished || !player.isActiveAndEnabled ||
            spawnedCount >= totalEnemies || Time.time < nextAttemptTime)
        {
            return;
        }

        nextAttemptTime = Time.time + 0.4f;

        while (spawnedCount < totalEnemies)
        {
            if (!TrySpawn())
                break;
        }
    }

    private bool TrySpawn()
    {
        if (!NavMesh.SamplePosition(player.transform.position,
            out NavMeshHit targetHit, 2.5f, navigationFilter))
        {
            return false;
        }

        // One runner per visit; killed enemies are not replaced.
        ZombieMovement prefab = spawnedCount == 0 && runnerPrefab != null
            ? runnerPrefab : zombiePrefab;
        Physics.SyncTransforms();

        for (int attempt = 0; attempt < spawnPointsRoot.childCount * 3; attempt++)
        {
            Transform point = spawnPointsRoot.GetChild(nextSpawnPoint);
            nextSpawnPoint = (nextSpawnPoint + 1) % spawnPointsRoot.childCount;
            Vector2 offset = Random.insideUnitCircle * 0.8f;
            Vector3 candidate = point.position + new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, navigationFilter))
                continue;

            Vector3 direction = player.transform.position - hit.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < minPlayerDistance * minPlayerDistance ||
                !IsSeparated(hit.position) ||
                Physics.CheckSphere(hit.position + Vector3.up * 0.9f, 0.6f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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
            enemies.Add(health);
            spawnedCount++;
            return true;
        }

        return false;
    }

    private bool IsSeparated(Vector3 position)
    {
        foreach (Health health in enemies)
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

    private void HandleDeath()
    {
        if (session != null && !session.IsFinished)
            KilledCount++;
    }

    private void OnDestroy()
    {
        foreach (Health health in enemies)
        {
            if (health != null)
                health.Died -= HandleDeath;
        }
    }
}
