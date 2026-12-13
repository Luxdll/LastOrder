using UnityEngine;

public class HealthPickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int healAmount = 3;

    private bool isCollected;
    private InteractionHighlight highlight;

    private void Awake()
    {
        if (!TryGetComponent(out highlight))
            highlight = gameObject.AddComponent<InteractionHighlight>();
    }

    private void OnEnable()
    {
        if (highlight != null)
            highlight.SetHighlighted(!isCollected);
    }

    private void OnDisable()
    {
        if (highlight != null)
            highlight.SetHighlighted(false);
    }

    public bool TryPickUp(Health playerHealth)
    {
        if (isCollected || playerHealth == null)
        {
            return false;
        }

        if (!playerHealth.Heal(healAmount))
        {
            return false;
        }

        isCollected = true;
        CombatFeedback.Pickup(transform.position);

        gameObject.SetActive(false);
        Destroy(gameObject);

        return true;
    }
}