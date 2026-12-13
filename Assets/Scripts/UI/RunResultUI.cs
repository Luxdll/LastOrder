using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RunResultUI : MonoBehaviour
{
    [SerializeField] private RunSession session;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultStats;
    [SerializeField] private Button retryButton;
    [SerializeField] private GameObject crosshair;

    private GameObject screen;
    private TMP_FontAsset font;
    private TMP_Text title;
    private TMP_Text description;
    private TMP_Text timeValue;
    private TMP_Text killsValue;
    private TMP_Text healthValue;
    private Image accent;
    private Button repeatButton;
    private Button menuButton;
    private bool loading;
    private static bool retryRequested;

    private static Color Ink => new Color(0.035f, 0.055f, 0.07f);
    private static Color Panel => new Color(0.065f, 0.095f, 0.11f);
    private static Color Raised => new Color(0.10f, 0.14f, 0.16f);
    private static Color Green => new Color(0.40f, 0.93f, 0.63f);
    private static Color Red => new Color(1f, 0.48f, 0.44f);
    private static Color Paper => new Color(0.94f, 0.94f, 0.88f);
    private static Color Muted => new Color(0.65f, 0.73f, 0.73f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRetryRequest()
    {
        retryRequested = false;
    }

    public static bool ConsumeRetryRequest()
    {
        bool requested = retryRequested;
        retryRequested = false;
        return requested;
    }

    private void Awake()
    {
        if (session == null || resultPanel == null || resultTitle == null ||
            resultStats == null || retryButton == null)
        {
            Debug.LogError("Заполни ссылки в компоненте RunResultUI.", this);
            enabled = false;
            return;
        }

        font = resultTitle.font;
        resultPanel.SetActive(false);
        BuildScreen();
    }

    private void OnEnable()
    {
        if (session != null)
            session.Finished += ShowResult;
    }

    private void Start()
    {
        if (session.IsFinished)
            ShowResult();
    }

    private void OnDisable()
    {
        if (session != null)
            session.Finished -= ShowResult;
    }

    private void BuildScreen()
    {
        screen = new GameObject("LastOrderResultScreen", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = screen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        CanvasScaler scaler = screen.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        RectTransform backdrop = Box("Backdrop", screen.transform, 0, 0, 0, 0,
            new Color(Ink.r, Ink.g, Ink.b, 0.96f));
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        backdrop.GetComponent<Image>().raycastTarget = true;

        RectTransform card = Box("ResultCard", screen.transform, 0, 0, 1000, 560, Panel);
        card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        accent = Box("Accent", card, 0, 0, 1000, 4, Green).GetComponent<Image>();
        Label("Brand", card, 48, 36, 904, 30, "LAST ORDER / ИТОГ ДОСТАВКИ", 18, Muted);
        title = Label("ResultTitle", card, 44, 94, 912, 68, "", 48, Paper, true);
        description = Label("Description", card, 48, 178, 904, 52, "", 22, Paper);

        timeValue = Stat(card, 48, "ВРЕМЯ ДОСТАВКИ");
        killsValue = Stat(card, 356, "УНИЧТОЖЕНО ЗОМБИ");
        healthValue = Stat(card, 664, "ОСТАЛОСЬ СЕРДЕЦ");
        repeatButton = MakeButton("RepeatButton", card, 48, 408, 440, 64,
            "Повторить заказ", true, RestartRun);
        menuButton = MakeButton("MainMenuButton", card, 512, 408, 440, 64,
            "В главное меню", false, ReturnToMenu);
        Label("Footer", card, 48, 504, 904, 28,
            "Оригинальная музыка — Александр Смирнов", 16, Muted);
        screen.SetActive(false);
    }

    private TMP_Text Stat(Transform parent, float x, string caption)
    {
        RectTransform card = Box(caption, parent, x, 260, 288, 108, Raised);
        Label("Caption", card, 20, 14, 248, 26, caption, 16, Muted);
        return Label("Value", card, 20, 47, 248, 48, "0", 38, Paper, true);
    }

    private void ShowResult()
    {
        if (screen == null || !session.IsFinished)
            return;

        bool delivered = session.IsDelivered;
        Color statusColor = delivered ? Green : Red;
        accent.color = statusColor;
        title.color = statusColor;
        title.text = delivered ? "Заказ доставлен" : "Заказ не доставлен";
        description.text = delivered
            ? "Склад, двор и парковка позади. Последний заказ смены у получателя."
            : "Курьер не добрался до получателя. Попробуй доставить заказ ещё раз.";
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(session.ElapsedTime));
        timeValue.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        killsValue.text = session.KilledCount.ToString();
        healthValue.text = session.RemainingHealth.ToString();
        if (crosshair != null)
            crosshair.SetActive(false);
        resultPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        screen.SetActive(true);
    }

    private void RestartRun()
    {
        Reload(true);
    }

    private void ReturnToMenu()
    {
        Reload(false);
    }

    private void Reload(bool repeat)
    {
        if (loading || !session.IsFinished)
            return;

        loading = true;
        repeatButton.interactable = false;
        menuButton.interactable = false;
        retryRequested = repeat;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    private Button MakeButton(string name, Transform parent, float x, float y,
        float width, float height, string caption, bool primary, UnityAction action)
    {
        RectTransform rect = Box(name, parent, x, y, width, height, primary ? Green : Raised);
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color(0.84f, 1f, 0.90f);
        colors.pressedColor = new Color(0.65f, 0.80f, 0.70f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        TMP_Text label = Label("Caption", rect, 0, 0, width, height,
            caption, 25, primary ? Ink : Paper, true);
        label.alignment = TextAlignmentOptions.Center;
        button.onClick.AddListener(action);
        return button;
    }

    private static RectTransform Box(string name, Transform parent, float x, float y,
        float width, float height, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image));
        RectTransform rect = Place(item, parent, x, y, width, height);
        Image image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private TMP_Text Label(string name, Transform parent, float x, float y,
        float width, float height, string text, float size, Color color, bool bold = false)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        Place(item, parent, x, y, width, height);
        TMP_Text label = item.GetComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = color;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Place(GameObject item, Transform parent, float x, float y,
        float width, float height)
    {
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private void OnDestroy()
    {
        if (screen != null)
            Destroy(screen);
    }
}
