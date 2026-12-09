using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class ZombieMovement : MonoBehaviour
{
    [SerializeField] private PlayerMovement target;

    [Header("Обнаружение курьера")]
    [SerializeField, Min(0.1f)] private float detectionRadius = 8f;
    [SerializeField, Min(0.1f)] private float loseTargetRadius = 12f;
    [SerializeField, Min(0f)] private float searchDuration = 3f;
    [SerializeField, Min(0f)] private float eyeHeight = 1.2f;

    [Header("Обычная атака")]
    [SerializeField, Min(0.1f)] private float attackRange = 1.4f;
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField, Min(0f)] private float hitDelay = 0.5f;
    [SerializeField, Min(0.1f)] private float attackDuration = 1.8f;

    [Header("Рывок")]
    [SerializeField] private bool canCharge;
    [SerializeField, Min(0.1f)] private float chargeMinDistance = 3f;
    [SerializeField, Min(0.1f)] private float chargeMaxDistance = 8f;
    [SerializeField, Min(0.1f)] private float windupDuration = 0.8f;
    [SerializeField, Min(0.1f)] private float chargeSpeed = 8f;
    [SerializeField, Min(0.1f)] private float chargeDuration = 1.2f;
    [SerializeField, Min(0.1f)] private float recoveryDuration = 1.2f;
    [SerializeField, Min(0.1f)] private float chargeCooldown = 5f;

    [Header("Предупреждение перед рывком")]
    [SerializeField] private Transform chargeWarning;

    private Transform warningCamera;

    private enum State
    {
        Chase,
        Attack,
        Windup,
        Charge,
        Recovery
    }

    private NavMeshAgent agent;
    private Animator animator;
    private Health health;
    private Health targetHealth;

    private State state;
    private float stateEndTime;
    private float hitTime;
    private float nextChargeTime;
    private bool hitResolved;

    private Vector3 chargeDestination;
    private Vector3 lastSeenPosition;
    private bool hasDetectedTarget;
    private bool canSeeTarget;
    private float lastSeenTime;

    private float normalSpeed;
    private float normalAcceleration;
    private float normalStoppingDistance;

    private bool AgentReady =>
        agent != null &&
        agent.isActiveAndEnabled &&
        agent.isOnNavMesh;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        health = GetComponent<Health>();

        normalSpeed = agent.speed;
        normalAcceleration = agent.acceleration;
        normalStoppingDistance = agent.stoppingDistance;

        Initialize(target);
    }

    public void Initialize(PlayerMovement newTarget)
    {
        ForgetTarget();
        target = newTarget;

        targetHealth = target != null
            ? target.GetComponent<Health>()
            : null;
    }

    private void Update()
    {
        if (!AgentReady)
            return;

        if (!CanAct())
        {
            ForgetTarget();
            return;
        }

        if (!UpdateDetection())
            return;

        switch (state)
        {
            case State.Chase:
                Chase();
                break;

            case State.Attack:
                UpdateAttack();
                break;

            case State.Windup:
                if (Time.time >= stateEndTime)
                    StartCharge();
                break;

            case State.Charge:
                UpdateCharge();
                break;

            case State.Recovery:
                if (Time.time >= stateEndTime)
                    state = State.Chase;
                break;
        }
    }

    private void LateUpdate()
    {
        UpdateChargeWarning();

        if (animator == null)
            return;

        bool isMoving =
            AgentReady &&
            !agent.isStopped &&
            (state == State.Chase || state == State.Charge) &&
            agent.velocity.sqrMagnitude > 0.01f;

        animator.SetBool("IsMoving", isMoving);
    }

    private void Chase()
    {
        float distance = DistanceToTarget();

        if (canSeeTarget && distance <= attackRange)
        {
            StartAttack();
            return;
        }

        if (canCharge && canSeeTarget &&
            Time.time >= nextChargeTime &&
            distance >= chargeMinDistance &&
            distance <= chargeMaxDistance)
        {
            Vector3 destination = target.transform.position;
            destination.y = agent.nextPosition.y;

            if (!agent.Raycast(destination, out NavMeshHit _))
            {
                StartWindup(destination);
                return;
            }
        }

        agent.isStopped = false;
        agent.SetDestination(lastSeenPosition);
    }

    private void StartAttack()
    {
        state = State.Attack;
        hitResolved = false;

        hitTime = Time.time + hitDelay;
        stateEndTime = Time.time +
            Mathf.Max(attackDuration, hitDelay);

        StopMoving();
        FacePosition(target.transform.position);

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetTrigger("Attack");
        }
    }

    private void UpdateAttack()
    {
        if (!hitResolved && Time.time >= hitTime)
        {
            hitResolved = true;

            if (DistanceToTarget() <= attackRange && HasClearSight())
                targetHealth.TakeDamage(damage);
        }

        if (Time.time >= stateEndTime)
            state = State.Chase;
    }

    private void StartWindup(Vector3 destination)
    {
        state = State.Windup;
        chargeDestination = destination;

        stateEndTime = Time.time + windupDuration;
        nextChargeTime = Time.time + chargeCooldown;

        StopMoving();
        FacePosition(chargeDestination);

        if (animator != null)
            animator.SetBool("IsMoving", false);
    }

    private void StartCharge()
    {
        if (agent.Raycast(chargeDestination, out NavMeshHit _))
        {
            StartRecovery();
            return;
        }

        agent.speed = chargeSpeed;
        agent.acceleration = 60f;
        agent.stoppingDistance = 0.1f;
        agent.isStopped = false;

        if (!agent.SetDestination(chargeDestination))
        {
            StartRecovery();
            return;
        }

        state = State.Charge;
        hitResolved = false;
        stateEndTime = Time.time + chargeDuration;
    }

    private void UpdateCharge()
    {
        if (!hitResolved &&
            DistanceToTarget() <= attackRange &&
            HasClearSight())
        {
            hitResolved = true;
            targetHealth.TakeDamage(damage);
            StartRecovery();
            return;
        }

        bool hasArrived =
            !agent.pathPending &&
            agent.remainingDistance <= 0.2f;

        if (hasArrived || Time.time >= stateEndTime)
            StartRecovery();
    }

    private void StartRecovery()
    {
        RestoreMovement();
        StopMoving();

        state = State.Recovery;
        stateEndTime = Time.time + recoveryDuration;

        if (animator != null)
            animator.SetBool("IsMoving", false);
    }

    private void UpdateChargeWarning()
    {
        if (chargeWarning == null)
            return;

        bool visible = canCharge &&
            state == State.Windup &&
            AgentReady &&
            CanAct();

        if (chargeWarning.gameObject.activeSelf != visible)
            chargeWarning.gameObject.SetActive(visible);

        if (!visible)
            return;

        if (warningCamera == null)
        {
            Camera currentCamera = Camera.main;

            if (currentCamera != null)
                warningCamera = currentCamera.transform;
        }

        if (warningCamera != null)
            chargeWarning.rotation = warningCamera.rotation;
    }

    private bool UpdateDetection()
    {
        float distance = DistanceToTarget();
        float allowedRadius = hasDetectedTarget
            ? Mathf.Max(detectionRadius, loseTargetRadius)
            : detectionRadius;

        if (distance > allowedRadius)
        {
            ForgetTarget();
            return false;
        }

        canSeeTarget = HasClearSight();

        if (canSeeTarget)
        {
            hasDetectedTarget = true;
            lastSeenTime = Time.time;
            lastSeenPosition = target.transform.position;
            return true;
        }

        if (!hasDetectedTarget ||
            Time.time - lastSeenTime > searchDuration)
        {
            ForgetTarget();
            return false;
        }

        return true;
    }

    private bool HasClearSight()
    {
        Vector3 start = transform.position + Vector3.up * eyeHeight;
        Vector3 end = target.transform.position + Vector3.up * 0.5f;
        Vector3 direction = end - start;
        float distance = direction.magnitude;

        if (distance < 0.001f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(
            start,
            direction / distance,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            Transform obstacle = hit.collider.transform;

            if (obstacle == transform || obstacle.IsChildOf(transform))
                continue;

            if (obstacle == target.transform ||
                obstacle.IsChildOf(target.transform))
                continue;

            if (hit.collider.GetComponentInParent<ZombieMovement>() != null)
                continue;

            return false;
        }

        return true;
    }

    private void ForgetTarget()
    {
        if (chargeWarning != null)
            chargeWarning.gameObject.SetActive(false);

        hasDetectedTarget = false;
        canSeeTarget = false;
        hitResolved = true;
        state = State.Chase;

        RestoreMovement();
        StopMoving();

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.ResetTrigger("Attack");
        }
    }

    private bool CanAct()
    {
        return !health.IsDead &&
            target != null &&
            target.isActiveAndEnabled &&
            targetHealth != null &&
            !targetHealth.IsDead;
    }

    private float DistanceToTarget()
    {
        Vector3 difference =
            target.transform.position - transform.position;

        difference.y = 0f;

        return difference.magnitude;
    }

    private void FacePosition(Vector3 position)
    {
        Vector3 direction = position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    private void StopMoving()
    {
        if (!AgentReady)
            return;

        agent.isStopped = true;
        agent.ResetPath();
    }

    private void RestoreMovement()
    {
        if (agent == null)
            return;

        agent.speed = normalSpeed;
        agent.acceleration = normalAcceleration;
        agent.stoppingDistance = normalStoppingDistance;
    }

    private void OnDisable()
    {
        ForgetTarget();
    }
}