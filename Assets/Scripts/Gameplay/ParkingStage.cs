using UnityEngine;

public class ParkingStage : MonoBehaviour
{
    [SerializeField] private RunSession session;
    [SerializeField] private CourtyardStage courtyard;
    [SerializeField] private Transform deliveryVehicle;
    [SerializeField] private Transform deliveryPoint;
    [SerializeField, Min(0.1f)] private float deliveryRadius = 2.6f;

    [SerializeField] private ParkingEnemies enemies;

    private InteractionHighlight vehicleHighlight;

    public int KilledCount => enemies != null ? enemies.KilledCount : 0;

    public bool IsActive { get; private set; }
    public bool IsDelivered { get; private set; }

    public bool CanDeliver
    {
        get
        {
            if (!IsActive || IsDelivered || session == null ||
                session.IsFinished || deliveryPoint == null ||
                deliveryVehicle == null || courtyard == null || !courtyard.IsComplete)
            {
                return false;
            }

            Vector3 difference = session.transform.position - deliveryPoint.position;
            difference.y = 0f;

            return difference.sqrMagnitude <= deliveryRadius * deliveryRadius && HasClearSight();
        }
    }

    private void Awake()
    {
        if (deliveryVehicle != null && !deliveryVehicle.TryGetComponent(out vehicleHighlight))
            vehicleHighlight = deliveryVehicle.gameObject.AddComponent<InteractionHighlight>();
    }

    private void OnEnable()
    {
        if (vehicleHighlight != null)
            vehicleHighlight.SetHighlighted(IsActive && !IsDelivered);
    }

    private void OnDisable()
    {
        if (vehicleHighlight != null)
            vehicleHighlight.SetHighlighted(false);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (IsActive && !IsDelivered && session != null && !session.IsFinished && enemies != null)
            enemies.Tick();
    }

    public void Enter(RunSession arrivingSession)
    {
        if (IsActive || arrivingSession != session || session == null ||
            !session.HasStarted || session.IsFinished || courtyard == null || !courtyard.IsComplete)
        {
            return;
        }

        IsActive = true;

        if (enemies != null)
            enemies.Begin();

        if (vehicleHighlight != null)
            vehicleHighlight.SetHighlighted(true);
    }

    public void Deliver()
    {
        if (!CanDeliver)
            return;

        IsDelivered = true;

        if (vehicleHighlight != null)
            vehicleHighlight.SetHighlighted(false);

        session.CompleteDelivery();
        if (session.IsDelivered)
            CombatFeedback.Deliver(deliveryPoint.position);
    }

    private bool HasClearSight()
    {
        Vector3 origin = session.transform.position;
        Vector3 direction = deliveryPoint.position - origin;
        float distance = direction.magnitude;

        if (distance < 0.001f)
            return true;

        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction / distance, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Transform obstacle = hit.collider.transform;

            if (obstacle == session.transform || obstacle.IsChildOf(session.transform) ||
                obstacle == deliveryVehicle || obstacle.IsChildOf(deliveryVehicle))
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
