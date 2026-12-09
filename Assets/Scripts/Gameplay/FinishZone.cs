using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class FinishZone : MonoBehaviour
{
    [SerializeField] private CourtyardStage courtyard;
    [SerializeField] private bool startCourtyard;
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
            else
            {
                session.CompleteDelivery();
            }
        }
    }
}