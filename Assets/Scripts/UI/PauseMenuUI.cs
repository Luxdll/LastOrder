using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private RunSession session;
    [SerializeField] private TMP_Text fontSource;

    private GameObject screen;
    private bool isPaused;
    private float previousTimeScale;
    private bool previousAudioPause;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Start()
    {
        if (session == null || fontSource == null)
        {
            Debug.LogError("Назначь Session и Font Source в PauseMenuUI.", this);
            enabled = false;
            return;
        }

        screen = new GameObject("LastOrderPauseScreen", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = screen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler scaler = screen.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        RectTransform dim = Panel("Dim", screen.transform, new Vector2(1280, 800),
            new Color(0.02f, 0.04f, 0.05f, 0.88f));
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        RectTransform card = Panel("PauseCard", screen.transform, new Vector2(560, 410),
            new Color(0.065f, 0.095f, 0.11f));
        RectTransform accent = Panel("Accent", card, new Vector2(560, 4), Green);
        accent.anchoredPosition = new Vector2(0, 203);
        Label("Title", card, "ДОСТАВКА НА ПАУЗЕ", 32, new Vector2(0, 135), new Vector2(500, 60));
        Label("Description", card, "Игра и музыка остановлены.", 22,
            new Vector2(0, 78), new Vector2(500, 40));
        AddButton(card, "ContinueButton", "Продолжить", 10, true, Resume);
        AddButton(card, "MainMenuButton", "В главное меню", -68, false, ReturnToMenu);
        Label("Hint", card, "Esc — продолжить.\nВозврат в меню начнёт заказ заново.", 18,
            new Vector2(0, -150), new Vector2(500, 60));
        screen.SetActive(false);
    }

    private static Color Green => new Color(0.40f, 0.93f, 0.63f);

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        if (isPaused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        if (isPaused || screen == null || session == null ||
            !session.HasStarted || session.IsFinished || Time.timeScale <= 0f)
        {
            return;
        }

        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        isPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        screen.SetActive(true);
    }

    public void Resume()
    {
        if (!isPaused)
            return;

        isPaused = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (screen != null)
            screen.SetActive(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void ReturnToMenu()
    {
        if (!isPaused)
            return;

        Resume();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    private static RectTransform Panel(string name, Transform parent, Vector2 size, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(UnityEngine.UI.Image));
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        UnityEngine.UI.Image image = item.GetComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = true;
        return rect;
    }

    private void Label(string name, Transform parent, string text, float size,
        Vector2 position, Vector2 dimensions)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        TMP_Text label = item.GetComponent<TextMeshProUGUI>();
        label.font = fontSource.font;
        label.text = text;
        label.fontSize = size;
        label.color = new Color(0.94f, 0.94f, 0.88f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private void AddButton(Transform parent, string name, string caption, float y,
        bool primary, UnityEngine.Events.UnityAction callback)
    {
        RectTransform rect = Panel(name, parent, new Vector2(456, 62),
            primary ? Green : new Color(0.13f, 0.18f, 0.20f));
        rect.anchoredPosition = new Vector2(0, y);
        UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color(0.82f, 1f, 0.88f);
        colors.pressedColor = new Color(0.65f, 0.80f, 0.70f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        Label("Caption", rect, caption, 24, Vector2.zero, new Vector2(456, 62));
        if (primary)
            rect.GetComponentInChildren<TMP_Text>().color = new Color(0.03f, 0.06f, 0.06f);
        button.onClick.AddListener(callback);
    }

    private void OnDisable()
    {
        Resume();
    }

    private void OnDestroy()
    {
        Resume();
        if (screen != null)
            Destroy(screen);
    }
}
