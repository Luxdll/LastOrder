using UnityEngine;

public class CourtyardStage : MonoBehaviour
{
    [SerializeField] private RunSession session;
    [SerializeField] private MusicPlayback music;
    [SerializeField] private ZombieSpawner warehouseSpawner;
    [SerializeField] private Transform controlPanel;
    [SerializeField] private SwingGate exitGate;
    [SerializeField, Min(0.1f)] private float activationRadius = 2.2f;
    [SerializeField, Min(1f)] private float openingDelay = 30f;

    [SerializeField] private CourtyardWaves waves;

    private float activationTime;
    private InteractionHighlight panelHighlight;

    private void Awake()
    {
        if (controlPanel != null && !controlPanel.TryGetComponent(out panelHighlight))
            panelHighlight = controlPanel.gameObject.AddComponent<InteractionHighlight>();
    }

    private void OnEnable()
    {
        if (panelHighlight != null)
            panelHighlight.SetHighlighted(IsActive && !IsActivated);
    }

    private void OnDisable()
    {
        if (panelHighlight != null)
            panelHighlight.SetHighlighted(false);
    }

    public int KilledCount => waves != null ? waves.KilledCount : 0;

    public Health BossHealth => waves != null ? waves.BossHealth : null;
    public bool IsWaitingForBoss => IsActivated && RemainingSeconds <= 0f && !IsComplete;
    public int AliveEnemies => waves != null ? waves.AliveCount : 0;

    public bool IsActive { get; private set; }
    public bool IsActivated { get; private set; }
    public bool IsComplete { get; private set; }

    public float RemainingSeconds => !IsActivated
        ? openingDelay
        : Mathf.Max(0f, openingDelay - (Time.time - activationTime));

    public bool CanActivate
    {
        get
        {
            if (!IsActive || IsActivated || IsComplete ||
                session == null || session.IsFinished ||
                controlPanel == null)
            {
                return false;
            }

            Vector3 difference = session.transform.position - controlPanel.position;
            difference.y = 0f;

            return difference.sqrMagnitude <= activationRadius * activationRadius
                && HasPanelSight();
        }
    }

    public void Enter(RunSession arrivingSession)
    {
        if (IsActive || arrivingSession != session ||
            session == null || !session.HasStarted || session.IsFinished ||
            warehouseSpawner == null || !warehouseSpawner.IsCleared)
        {
            return;
        }

        IsActive = true;

        if (music != null)
            music.PlayCourtyardBeat();

        if (panelHighlight != null)
            panelHighlight.SetHighlighted(true);
    }

    public void Activate()
    {
        if (!CanActivate || exitGate == null)
            return;

        IsActivated = true;
        CombatFeedback.ActivatePanel(controlPanel.position);

        if (panelHighlight != null)
            panelHighlight.SetHighlighted(false);
        activationTime = Time.time;

        if (waves != null)
            waves.Begin();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (!IsActivated || IsComplete || session == null || session.IsFinished)
            return;

        if (RemainingSeconds <= 0f)
        {
            if (waves != null)
            {
                waves.TickBoss();

                if (!waves.IsBossDefeated)
                    return;
            }

            IsComplete = true;
            exitGate.Open();
            return;
        }

        if (waves != null)
            waves.Tick(openingDelay - RemainingSeconds);
    }

    private bool HasPanelSight()
    {
        Vector3 start = session.transform.position;
        Vector3 end = controlPanel.position + Vector3.up * 1.35f;
        Vector3 direction = end - start;
        float distance = direction.magnitude;

        if (distance < 0.001f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(
            start, direction / distance, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            Transform obstacle = hit.collider.transform;

            if (obstacle == session.transform || obstacle.IsChildOf(session.transform))
                continue;

            if (obstacle == controlPanel || obstacle.IsChildOf(controlPanel))
                continue;

            return false;
        }

        return true;
    }
}
