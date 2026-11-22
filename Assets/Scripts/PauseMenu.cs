using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pause icon stays on the camera. Esc or the icon freezes the game and shows play, back, and forward.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    static readonly Color DisabledTint = new Color(0.55f, 0.55f, 0.55f, 0.35f);

    [SerializeField] Sprite pauseSprite;
    [SerializeField] Sprite playSprite;
    [SerializeField] Sprite backwardSprite;
    [SerializeField] Sprite forwardSprite;
    [SerializeField] Sprite homeSprite;

    GameObject choices;
    GameObject pauseButton;
    Button backwardButton;
    Button forwardButton;

    void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        EnsureEventSystem();
        BuildUi();
    }

    void OnDestroy()
    {
        IsPaused = false;
        Time.timeScale = 1f;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        if (IsPaused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        choices.SetActive(true);
        if (pauseButton != null)
            pauseButton.SetActive(false);
        RefreshLevelButtons();
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        choices.SetActive(false);
        if (pauseButton != null)
            pauseButton.SetActive(true);
    }

    void RefreshLevelButtons()
    {
        string scene = gameObject.scene.name;
        SetAvailable(backwardButton, PlayerWalk.HasPreviousLevel(scene));
        SetAvailable(forwardButton, PlayerWalk.HasNextLevel(scene));
    }

    static void SetAvailable(Button button, bool available)
    {
        button.interactable = available;
        var colors = button.colors;
        colors.disabledColor = DisabledTint;
        button.colors = colors;
    }

    void Go(int direction)
    {
        Time.timeScale = 1f;
        IsPaused = false;
        PlayerWalk.LoadAdjacentLevel(gameObject.scene.name, direction);
    }

    void GoHome()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene("Main_Menu");
    }

    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        var eventObject = new GameObject("EventSystem");
        eventObject.AddComponent<EventSystem>();
        eventObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    void BuildUi()
    {
        var canvasObject = new GameObject("PauseUI");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = GetComponent<Camera>();
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        choices = new GameObject("PauseChoices", typeof(RectTransform));
        choices.transform.SetParent(canvasObject.transform, false);
        var choicesRect = choices.GetComponent<RectTransform>();
        choicesRect.anchorMin = Vector2.zero;
        choicesRect.anchorMax = Vector2.one;
        choicesRect.offsetMin = Vector2.zero;
        choicesRect.offsetMax = Vector2.zero;

        var shadeObject = new GameObject("Shade", typeof(RectTransform));
        shadeObject.transform.SetParent(choices.transform, false);
        var shadeRect = shadeObject.GetComponent<RectTransform>();
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = Vector2.zero;
        shadeRect.offsetMax = Vector2.zero;
        var shade = shadeObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0.45f);
        shade.raycastTarget = true;

        backwardButton = CreateIconButton(choices.transform, backwardSprite, new Vector2(-150f, 0f), () => Go(-1));
        CreateIconButton(choices.transform, playSprite, Vector2.zero, Resume);
        forwardButton = CreateIconButton(choices.transform, forwardSprite, new Vector2(150f, 0f), () => Go(1));
        CreateIconButton(choices.transform, homeSprite, new Vector2(32f, -32f), GoHome, topLeft: true);
        choices.SetActive(false);

        pauseButton = CreateIconButton(canvasObject.transform, pauseSprite, new Vector2(32f, -32f), Pause, topLeft: true).gameObject;
    }

    Button CreateIconButton(Transform parent, Sprite sprite, Vector2 position, UnityEngine.Events.UnityAction onClick, bool topLeft = false)
    {
        var buttonObject = new GameObject(sprite != null ? sprite.name : "Button", typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        if (topLeft)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
        }
        else
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(96f, 96f);

        var image = buttonObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = Color.white;

        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.disabledColor = DisabledTint;
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        return button;
    }
}
