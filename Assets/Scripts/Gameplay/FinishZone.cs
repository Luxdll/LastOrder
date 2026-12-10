using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class FinishZone : MonoBehaviour
{
    [SerializeField] private CourtyardStage courtyard;
    [SerializeField] private bool startCourtyard;
    [SerializeField] private ParkingStage parking;
    [SerializeField] private bool startParking;
    private void OnTriggerEnter(Collider other)
    {
        RunSession session =
            other.GetComponentInParent<RunSession>();

        if (session != null)
        {
            if (startCourtyard)
            {
                if (courtyard != null)
                    courtyard.Enter(session);
            }
            else if (startParking)
            {
                if (parking != null)
                    parking.Enter(session);
            }
            else
            {
                session.CompleteDelivery();
            }
        }
    }
}