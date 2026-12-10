using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ZombieSpawner : MonoBehaviour
{
    [SerializeField] private ZombieMovement zombiePrefab;
    [SerializeField] private ZombieMovement runnerPrefab;
    [SerializeField, Min(2)] private int runnerEvery = 5;
    [SerializeField, Min(1)] private int maxAliveRunners = 1;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Transform spawnPointsRoot;
    [SerializeField] private SwingGate exitGate;
    [SerializeField] private ServiceDoorEvent serviceDoorEvent;
    [SerializeField, Min(1)] private int serviceDoorGroupSize = 3;

    [SerializeField, Min(1)] private int totalZombies = 50;
    [SerializeField, Min(1)] private int maxAlive = 10;
    [SerializeField, Min(0f)] private float spawnRadius = 1.5f;
    [SerializeField, Min(1f)] private float minPlayerDistance = 6f;
    [SerializeField, Min(1f)] private float minZombieDistance = 5f;

    private readonly List<Health> spawnedZombies = new();
    private readonly List<Health> spawnedRunners = new();
    private readonly List<ZombieMovement> waitingRoomZombies = new();
    private int reservedDoorCount;
    private int ordinarySpawnedCount;
    private int doorSpawnedCount;

    private Health playerHealth;
    private PlayerShooting playerShooting;
    private LineRenderer playerTracer;
    private Animator playerAnimator;
    private Transform[] spawnPoints;
    private NavMeshQueryFilter navigationFilter;

    private int spawnedCount;
    private int killedCount;
    private int aliveCount;
    private int nextSpawnPointIndex;
    private bool hasStarted;
    private float nextSpawnTime;

    public int AliveCount => aliveCount;
    public int KilledCount => killedCount;
    public int RemainingKills => Mathf.Max(0, totalZombies - killedCount);
    public bool IsCleared { get; private set; }
    public bool IsFinished { get; private set; }

    private void Start()
    {
        if (zombiePrefab == null ||
            player == null ||
            spawnPointsRoot == null ||
            spawnPointsRoot.childCount == 0 ||
            exitGate == null)
        {
            Debug.LogError(
                "Назначь Zombie Prefab, Player, Spawn Points Root и Exit Gate.",
                this
            );

            enabled = false;
            return;
        }

        playerHealth = player.GetComponent<Health>();
        playerShooting = player.GetComponent<PlayerShooting>();
        playerTracer = player.GetComponent<LineRenderer>();
        playerAnimator = player.GetComponentInChildren<Animator>();

        if (playerHealth == null)
        {
            Debug.LogError("На Player отсутствует Health.", player);
            enabled = false;
            return;
        }

        NavMeshAgent prefabAgent =
            zombiePrefab.GetComponent<NavMeshAgent>();

        if (prefabAgent == null ||
            zombiePrefab.GetComponent<Health>() == null)
        {
            Debug.LogError(
                "На префабе зомби нужны NavMeshAgent и Health.",
                zombiePrefab
            );

            enabled = false;
            return;
        }

        if (runnerPrefab != null)
        {
            NavMeshAgent runnerAgent =
                runnerPrefab.GetComponent<NavMeshAgent>();

            if (runnerAgent == null ||
                runnerPrefab.GetComponent<Health>() == null ||
                runnerAgent.agentTypeID != prefabAgent.agentTypeID)
            {
                Debug.LogError(
                    "Проверь Runner Prefab: нужны Health, NavMeshAgent " +
                    "и тот же Agent Type, что у обычного зомби.",
                    this
                );

                enabled = false;
                return;
            }
        }

        if (serviceDoorEvent != null)
        {
            if (!serviceDoorEvent.IsConfigured || !serviceDoorEvent.isActiveAndEnabled)
            {
                Debug.LogError("Проверь настройки Service Door Event.", this);
                enabled = false;
                return;
            }

            reservedDoorCount = Mathf.Max(0, Mathf.Min(
                serviceDoorGroupSize,
                totalZombies - 1,
                maxAlive,
                serviceDoorEvent.SpawnPointsRoot.childCount
            ));

            serviceDoorEvent.Opened += ReleaseRoomZombies;
        }

        spawnPoints = new Transform[spawnPointsRoot.childCount];

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            spawnPoints[i] = spawnPointsRoot.GetChild(i);
        }

        ShuffleSpawnPoints();

        navigationFilter = new NavMeshQueryFilter
        {
            agentTypeID = prefabAgent.agentTypeID,
            areaMask = NavMesh.AllAreas
        };
    }

    private void ShuffleSpawnPoints()
    {
        for (int i = spawnPoints.Length - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            Transform temporary = spawnPoints[i];
            spawnPoints[i] = spawnPoints[randomIndex];
            spawnPoints[randomIndex] = temporary;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (IsFinished ||
            IsCleared ||
            playerHealth.IsDead ||
            !player.isActiveAndEnabled)
        {
            return;
        }

        hasStarted = true;

        if (Time.time < nextSpawnTime)
        {
            return;
        }

        nextSpawnTime = Time.time + 0.25f;

        bool prepareDoor = reservedDoorCount > 0 &&
            !serviceDoorEvent.HasStarted &&
            (killedCount >= serviceDoorEvent.TriggerAfterKills ||
                ordinarySpawnedCount >= totalZombies - reservedDoorCount);

        if (prepareDoor)
        {
            PrepareDoorGroup();
            return;
        }

        while (aliveCount < maxAlive &&
            ordinarySpawnedCount < totalZombies - reservedDoorCount)
        {
            if (!TrySpawnZombie())
            {
                break;
            }
        }
    }

    private void LateUpdate()
    {
        if (!hasStarted || IsFinished)
        {
            return;
        }

        if (playerHealth.IsDead)
        {
            FinishDefeat();
        }
        else if (!IsCleared && killedCount >= totalZombies)
        {
            CompleteWarehouse();
        }
    }

    private bool TrySpawnZombie()
    {
        Physics.SyncTransforms();

        bool spawnRunner = runnerPrefab != null &&
            (spawnedCount + 1) % Mathf.Max(2, runnerEvery) == 0 &&
            CountAliveRunners() < maxAliveRunners;

        ZombieMovement selectedPrefab = spawnRunner
            ? runnerPrefab
            : zombiePrefab;

        int maxAttempts = Mathf.Max(30, spawnPoints.Length * 3);

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            Transform spawnPoint = spawnPoints[nextSpawnPointIndex];

            nextSpawnPointIndex =
                (nextSpawnPointIndex + 1) % spawnPoints.Length;

            Vector2 offset = Random.insideUnitCircle * spawnRadius;

            Vector3 candidate = spawnPoint.position
                + new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(
                    candidate,
                    out NavMeshHit hit,
                    1.5f,
                    navigationFilter))
            {
                continue;
            }

            Vector3 direction = player.transform.position - hit.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <
                minPlayerDistance * minPlayerDistance)
            {
                continue;
            }

            if (!IsFarFromOtherZombies(hit.position))
            {
                continue;
            }

            if (Physics.CheckSphere(
                    hit.position + Vector3.up * 0.9f,
                    0.6f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            ZombieMovement zombie = Instantiate(
                selectedPrefab,
                hit.position,
                Quaternion.LookRotation(direction),
                transform
            );

            zombie.Initialize(player);

            Health zombieHealth = zombie.GetComponent<Health>();
            zombieHealth.Died += HandleZombieDeath;
            spawnedZombies.Add(zombieHealth);

            if (spawnRunner)
                spawnedRunners.Add(zombieHealth);

            spawnedCount++;
            ordinarySpawnedCount++;
            aliveCount++;

            return true;
        }

        return false;
    }

    private void PrepareDoorGroup()
    {
        int remaining = reservedDoorCount - doorSpawnedCount;

        if (aliveCount + remaining > maxAlive)
            return;

        while (doorSpawnedCount < reservedDoorCount)
        {
            Transform point = serviceDoorEvent.SpawnPointsRoot
                .GetChild(doorSpawnedCount);

            Physics.SyncTransforms();

            if (!NavMesh.SamplePosition(
                    point.position, out NavMeshHit hit, 0.75f, navigationFilter))
            {
                return;
            }

            if (Physics.CheckSphere(
                    hit.position + Vector3.up * 0.9f,
                    0.5f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                return;
            }

            Vector3 direction = player.transform.position - hit.position;
            direction.y = 0f;

            Quaternion rotation = direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direction)
                : Quaternion.identity;

            ZombieMovement zombie = Instantiate(
                zombiePrefab, hit.position, rotation, transform
            );

            zombie.Initialize(player);
            zombie.enabled = false;
            waitingRoomZombies.Add(zombie);

            Health zombieHealth = zombie.GetComponent<Health>();
            zombieHealth.Died += HandleZombieDeath;
            spawnedZombies.Add(zombieHealth);

            doorSpawnedCount++;
            spawnedCount++;
            aliveCount++;
        }

        serviceDoorEvent.Begin();
    }

    private void ReleaseRoomZombies()
    {
        if (IsFinished)
            return;

        foreach (ZombieMovement zombie in waitingRoomZombies)
        {
            if (zombie != null &&
                zombie.gameObject.activeInHierarchy &&
                !zombie.GetComponent<Health>().IsDead)
            {
                zombie.enabled = true;
            }
        }

        waitingRoomZombies.Clear();
    }

    private int CountAliveRunners()
    {
        int count = 0;

        foreach (Health runnerHealth in spawnedRunners)
        {
            if (runnerHealth != null && !runnerHealth.IsDead)
                count++;
        }

        return count;
    }

    private bool IsFarFromOtherZombies(Vector3 position)
    {
        float minimumDistanceSquared =
            minZombieDistance * minZombieDistance;

        foreach (Health zombieHealth in spawnedZombies)
        {
            if (zombieHealth == null || zombieHealth.IsDead)
            {
                continue;
            }

            Vector3 difference =
                zombieHealth.transform.position - position;

            difference.y = 0f;

            if (difference.sqrMagnitude < minimumDistanceSquared)
            {
                return false;
            }
        }

        return true;
    }

    private void HandleZombieDeath()
    {
        aliveCount--;
        killedCount++;
    }

    private void CompleteWarehouse()
    {
        IsCleared = true;
        exitGate.Open();

        Debug.Log("Склад зачищен. Выход во двор открыт.", this);
    }

    private void FinishDefeat()
    {
        IsFinished = true;

        player.enabled = false;

        if (playerShooting != null)
        {
            playerShooting.enabled = false;
        }

        if (playerTracer != null)
        {
            playerTracer.enabled = false;
        }

        if (playerAnimator != null)
        {
            playerAnimator.SetBool("IsMoving", false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Поражение.", this);
    }

    private void OnDestroy()
    {
        if (serviceDoorEvent != null)
            serviceDoorEvent.Opened -= ReleaseRoomZombies;

        foreach (Health zombieHealth in spawnedZombies)
        {
            if (zombieHealth != null)
            {
                zombieHealth.Died -= HandleZombieDeath;
            }
        }
    }
}