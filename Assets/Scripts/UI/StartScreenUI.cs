using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public class StartScreenUI : MonoBehaviour
{
    [SerializeField] private RoundCountdown countdown;
    [SerializeField] private UnityEngine.UI.Button originalStartButton;

    private GameObject screen;
    private TMP_FontAsset font;
    private bool starting;

    private static Color Ink => new Color(0.035f, 0.055f, 0.07f, 1f);
    private static Color Panel => new Color(0.065f, 0.095f, 0.11f, 1f);
    private static Color Raised => new Color(0.10f, 0.14f, 0.16f, 1f);
    private static Color Green => new Color(0.40f, 0.93f, 0.63f, 1f);
    private static Color Paper => new Color(0.94f, 0.94f, 0.88f, 1f);
    private static Color Muted => new Color(0.65f, 0.73f, 0.73f, 1f);

    private void Start()
    {
        if (countdown == null || originalStartButton == null)
        {
            Debug.LogError("Назначь Countdown и Original Start Button в StartScreenUI.", this);
            enabled = false;
            return;
        }

        TMP_Text sourceText = originalStartButton.GetComponentInChildren<TMP_Text>(true);
        font = sourceText != null ? sourceText.font : TMP_Settings.defaultFontAsset;
        originalStartButton.gameObject.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BuildScreen();

        if (RunResultUI.ConsumeRetryRequest())
            BeginDelivery();
    }

    private void BuildScreen()
    {
        screen = new GameObject("LastOrderStartScreen", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = screen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = screen.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 800f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        RectTransform backdrop = Box("Backdrop", screen.transform, 0, 0, 0, 0,
            new Color(Ink.r, Ink.g, Ink.b, 0.96f));
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        backdrop.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        RectTransform card = Box("MenuCard", screen.transform, 0, 0, 1050, 600, Panel);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        Box("TopAccent", card, 0, 0, 1050, 4, Green);
        Label("Kicker", card, 50, 42, 580, 26, "СЛУЖБА ДОСТАВКИ / НОЧНАЯ СМЕНА", 16, Green);
        Label("Title", card, 46, 90, 580, 95, "LAST ORDER", 72, Paper, true);
        Label("Mission", card, 50, 198, 565, 80,
            "Последний заказ этой смены.\nДоставь его через склад, двор и парковку.", 24, Paper);

        RouteCard(card, 50, "01", "СКЛАД");
        RouteCard(card, 238, "02", "ДВОР И БОСС");
        RouteCard(card, 426, "03", "ДОСТАВКА");
        MakeButton("BeginDeliveryButton", card, 50, 425, 548, 62,
            "Начать доставку", true, BeginDelivery);
        MakeButton("QuitButton", card, 50, 503, 180, 44, "Выход", false, Quit);
        Label("MusicCredit", card, 50, 559, 565, 24,
            "Оригинальная музыка — Александр Смирнов", 16, Muted);

        RectTransform guide = Box("CourierGuide", card, 650, 48, 350, 504, Raised);
        Label("GuideTitle", guide, 24, 24, 304, 28, "ПАМЯТКА КУРЬЕРА", 20, Paper, true);
        ControlRow(guide, 88, "WASD", "Движение");
        ControlRow(guide, 145, "МЫШЬ", "Обзор");
        ControlRow(guide, 202, "ЛКМ", "Бросить пакет");
        ControlRow(guide, 259, "E", "Взаимодействие");
        Box("GuideRule", guide, 24, 332, 302, 1, new Color(0.25f, 0.34f, 0.35f));
        Label("Hint", guide, 24, 353, 302, 57,
            "Зелёный ореол указывает,\nс чем можно взаимодействовать.", 18, Paper);
        Label("BeatHint", guide, 24, 430, 302, 56,
            "После запуска — отсчёт под музыку.\nЗатем начинается твоя доставка.", 16, Muted);
    }

    private void RouteCard(Transform parent, float x, string number, string title)
    {
        RectTransform item = Box("Route" + number, parent, x, 306, 172, 76, Raised);
        Label("Number", item, 14, 10, 142, 28, number, 25, Green, true);
        Label("Stage", item, 14, 44, 150, 24, title, 16, Paper);
    }

    private void ControlRow(Transform parent, float y, string key, string action)
    {
        RectTransform keyBox = Box("Key" + key, parent, 24, y, 88, 38, Panel);
        TMP_Text keyText = Label("KeyLabel", keyBox, 0, 0, 88, 38, key, 17, Green, true);
        keyText.alignment = TextAlignmentOptions.Center;
        TMP_Text actionText = Label("Action", parent, 128, y, 205, 38, action, 19, Paper);
        actionText.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private UnityEngine.UI.Button MakeButton(string name, Transform parent, float x, float y,
        float width, float height, string caption, bool primary, UnityAction action)
    {
        RectTransform rect = Box(name, parent, x, y, width, height, primary ? Green : Raised);
        UnityEngine.UI.Image image = rect.GetComponent<UnityEngine.UI.Image>();
        image.raycastTarget = true;
        UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.84f, 1f, 0.90f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.65f, 0.80f, 0.70f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        TMP_Text label = Label("Caption", rect, 0, 0, width, height,
            caption, primary ? 26 : 20, primary ? Ink : Paper, true);
        label.alignment = TextAlignmentOptions.Center;
        button.onClick.AddListener(action);
        return button;
    }

    private static RectTransform Box(string name, Transform parent, float x, float y,
        float width, float height, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(UnityEngine.UI.Image));
        RectTransform rect = Place(item, parent, x, y, width, height);
        UnityEngine.UI.Image image = item.GetComponent<UnityEngine.UI.Image>();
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

    public void BeginDelivery()
    {
        if (starting || countdown == null || originalStartButton == null ||
            !originalStartButton.interactable)
        {
            return;
        }

        starting = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        originalStartButton.gameObject.SetActive(true);
        screen.SetActive(false);
        countdown.BeginCountdown();
    }

    public void Quit()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }

    private void OnDestroy()
    {
        if (screen != null)
            Destroy(screen);
    }
}
