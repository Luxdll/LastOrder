using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(TextMeshProUGUI))]
public class ZombieCounterUI : MonoBehaviour
{
    [SerializeField] private ZombieSpawner spawner;
    [SerializeField] private CourtyardStage courtyard;
    [SerializeField] private ParkingStage parking;

    private TMP_Text counterText;
    private int displayedRemaining = -1;
    private RectTransform bossBar;
    private RectTransform bossFill;
    private TMP_Text bossTitle;

    private void Awake()
    {
        counterText = GetComponent<TextMeshProUGUI>();
    }

    private void Start()
    {
        if (spawner == null)
        {
            Debug.LogError(
                "Назначь Spawner в ZombieCounterUI.",
                this
            );

            enabled = false;
            return;
        }

        Refresh();
    }

    private void LateUpdate()
    {
        RefreshBossBar();

        if (parking != null && parking.IsActive)
        {
            counterText.text = parking.IsDelivered ? "Заказ доставлен" : "Дойдите до машины";
            return;
        }
        if (courtyard != null && courtyard.IsActive)
        {
            string message = courtyard.IsComplete
                ? "Путь открыт"
                : courtyard.IsWaitingForBoss
                    ? courtyard.BossHealth != null
                        ? "Победите грузчика"
                        : courtyard.AliveEnemies > 0
                            ? $"Зачистите двор: {courtyard.AliveEnemies}"
                            : "Грузчик приближается"
                    : courtyard.IsActivated
                        ? $"Ворота: {Mathf.CeilToInt(courtyard.RemainingSeconds)} с"
                        : "Найдите пульт";

            if (counterText.text != message)
                counterText.text = message;

            displayedRemaining = -1;
            return;
        }

        if (spawner != null &&
            spawner.RemainingKills != displayedRemaining)
        {
            Refresh();
        }
    }

    private void RefreshBossBar()
    {
        Health health = courtyard != null ? courtyard.BossHealth : null;
        bool visible = health != null && !health.IsDead;

        if (visible && bossBar == null)
            CreateBossBar();

        if (bossBar == null)
            return;

        bossBar.gameObject.SetActive(visible);

        if (!visible)
            return;

        bossFill.sizeDelta = new Vector2(
            354f * health.CurrentHealth / health.MaxHealth, -6f);
        bossTitle.text = $"ГРУЗЧИК  {health.CurrentHealth} / {health.MaxHealth}";
    }

    private void CreateBossBar()
    {
        Canvas canvas = counterText.canvas;

        if (canvas == null)
            return;

        GameObject barObject = new GameObject("CourtyardBossHealth",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bossBar = barObject.GetComponent<RectTransform>();
        bossBar.SetParent(canvas.rootCanvas.transform, false);
        bossBar.anchorMin = bossBar.anchorMax = new Vector2(0.5f, 1f);
        bossBar.pivot = new Vector2(0.5f, 1f);
        bossBar.anchoredPosition = new Vector2(0f, -76f);
        bossBar.sizeDelta = new Vector2(360f, 20f);
        Image background = barObject.GetComponent<Image>();
        background.color = new Color(0.08f, 0.11f, 0.14f, 0.95f);
        background.raycastTarget = false;

        GameObject fillObject = new GameObject("Fill",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bossFill = fillObject.GetComponent<RectTransform>();
        bossFill.SetParent(bossBar, false);
        bossFill.anchorMin = Vector2.zero;
        bossFill.anchorMax = new Vector2(0f, 1f);
        bossFill.pivot = new Vector2(0f, 0.5f);
        bossFill.anchoredPosition = new Vector2(3f, 0f);
        Image fill = fillObject.GetComponent<Image>();
        fill.color = new Color(0.85f, 0.23f, 0.18f);
        fill.raycastTarget = false;

        GameObject titleObject = new GameObject("Title",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.SetParent(bossBar, false);
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, 18f);
        titleRect.sizeDelta = new Vector2(360f, 30f);
        bossTitle = titleObject.GetComponent<TextMeshProUGUI>();
        bossTitle.font = counterText.font;
        bossTitle.fontSize = 20f;
        bossTitle.alignment = TextAlignmentOptions.Center;
        bossTitle.color = Color.white;
        bossTitle.raycastTarget = false;
    }

    private void OnDestroy()
    {
        if (bossBar != null)
            Destroy(bossBar.gameObject);
    }

    private void Refresh()
    {
        displayedRemaining = spawner.RemainingKills;
        counterText.text = $"Осталось: {displayedRemaining}";
    }
}