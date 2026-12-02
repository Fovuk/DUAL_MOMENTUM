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
    [SerializeField] Sprite speakerQuietSprite;
    [SerializeField] Sprite speakerLoudSprite;
    [SerializeField] Sprite speakerMutedSprite;

    const float ShadeSeconds = 0.14f;
    const float ShadeStrength = 0.45f;

    GameObject choices;
    CanvasGroup choicesGroup;
    Image shade;
    GameObject pauseButton;
    Button backwardButton;
    Button forwardButton;
    Image speakerImage;
    RectTransform sliderRect;
    RectTransform sliderHandle;
    UiButtonSound sliderDust;
    float sliderValue;
    int sliderSteps;
    int sliderNext;
    bool sliderReady;
    bool sliderDragging;
    Sprite whiteSprite;
    float shadeT;
    float shadeTarget;

    void Awake()
    {
        IsPaused = false;
        if (!LevelTutorial.Blocking)
            Time.timeScale = 1f;
        EnsureEventSystem();
        BuildUi();
    }

    void OnDestroy()
    {
        IsPaused = false;
        if (!LevelTutorial.Blocking)
            Time.timeScale = 1f;
    }

    void Update()
    {
        if (LevelTutorial.Blocking || GameFinished.Ending)
        {
            if (pauseButton != null && pauseButton.activeSelf)
                pauseButton.SetActive(false);
            return;
        }

        TickShade();

        if (shadeTarget <= 0f && shadeT <= 0f && pauseButton != null && !pauseButton.activeSelf)
            pauseButton.SetActive(true);

        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        if (shadeTarget > 0f)
            Resume();
        else
            Pause();
    }

    public static Sprite HomeIcon
    {
        get
        {
            var menu = FindAnyObjectByType<PauseMenu>();
            return menu != null ? menu.homeSprite : null;
        }
    }

    public void Pause()
    {
        if (LevelTutorial.Blocking || GameFinished.Ending)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        shadeTarget = 1f;
        choices.SetActive(true);
        if (pauseButton != null)
            pauseButton.SetActive(false);
        RefreshLevelButtons();
    }

    public void Resume()
    {
        shadeTarget = 0f;
    }

    void CloseImmediate()
    {
        shadeTarget = 0f;
        shadeT = 0f;
        IsPaused = false;
        if (!LevelTutorial.Blocking)
            Time.timeScale = 1f;
        if (shade != null)
        {
            var color = shade.color;
            color.a = 0f;
            shade.color = color;
            shade.raycastTarget = false;
        }

        if (choicesGroup != null)
        {
            choicesGroup.alpha = 0f;
            choicesGroup.blocksRaycasts = false;
            choicesGroup.interactable = false;
        }

        if (choices != null)
            choices.SetActive(false);
    }

    void TickShade()
    {
        if (shade == null)
            return;

        float rate = ShadeSeconds <= 0.01f ? 1f : Time.unscaledDeltaTime / ShadeSeconds;
        shadeT = Mathf.MoveTowards(shadeT, shadeTarget, rate);
        var color = shade.color;
        color.a = ShadeStrength * shadeT;
        shade.color = color;
        shade.raycastTarget = shadeT > 0.02f;
        if (choicesGroup != null)
        {
            choicesGroup.alpha = shadeT;
            choicesGroup.blocksRaycasts = shadeT > 0.2f;
            choicesGroup.interactable = shadeT > 0.2f;
        }

        if (shadeTarget <= 0f && shadeT <= 0f && IsPaused)
        {
            IsPaused = false;
            if (!LevelTutorial.Blocking)
                Time.timeScale = 1f;
            choices.SetActive(false);
            if (pauseButton != null)
                pauseButton.SetActive(true);
        }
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
        CloseImmediate();
        PlayerWalk.LoadAdjacentLevel(gameObject.scene.name, direction);
    }

    void GoHome()
    {
        CloseImmediate();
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
        shadeObject.transform.SetParent(canvasObject.transform, false);
        var shadeRect = shadeObject.GetComponent<RectTransform>();
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = Vector2.zero;
        shadeRect.offsetMax = Vector2.zero;
        shade = shadeObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0f);
        shade.raycastTarget = false;
        shadeObject.transform.SetAsFirstSibling();

        choicesGroup = choices.AddComponent<CanvasGroup>();
        choicesGroup.alpha = 0f;
        choicesGroup.interactable = false;
        choicesGroup.blocksRaycasts = false;

        backwardButton = CreateIconButton(choices.transform, backwardSprite, new Vector2(-150f, 0f), () => Go(-1));
        CreateIconButton(choices.transform, playSprite, Vector2.zero, Resume);
        forwardButton = CreateIconButton(choices.transform, forwardSprite, new Vector2(150f, 0f), () => Go(1));
        CreateIconButton(choices.transform, homeSprite, new Vector2(32f, -32f), GoHome, topLeft: true);
        BuildMusicSlider(choices.transform);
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
        GameSfx.Bind(button);
        return button;
    }

    void BuildMusicSlider(Transform parent)
    {
        var row = new GameObject("MusicVolume", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.pivot = new Vector2(0.5f, 0.5f);
        rowRect.anchoredPosition = new Vector2(0f, -168f);
        rowRect.sizeDelta = new Vector2(460f, 72f);

        var iconObject = new GameObject("Speaker", typeof(RectTransform));
        iconObject.transform.SetParent(row.transform, false);
        var iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(64f, 64f);
        speakerImage = iconObject.AddComponent<Image>();
        speakerImage.preserveAspect = true;
        speakerImage.raycastTarget = true;
        GameSfx.Bind(iconObject);

        var sliderObject = new GameObject("Slider", typeof(RectTransform));
        sliderObject.transform.SetParent(row.transform, false);
        var sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 0.5f);
        sliderRect.anchorMax = new Vector2(0f, 0.5f);
        sliderRect.pivot = new Vector2(0f, 0.5f);
        sliderRect.anchoredPosition = new Vector2(84f, 0f);
        sliderRect.sizeDelta = new Vector2(360f, 36f);

        var background = CreateBar(sliderObject.transform, "Background", new Color(0.16f, 0.1f, 0.08f, 0.92f));
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        var fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(6f, 0f);
        fillAreaRect.offsetMax = new Vector2(-6f, 0f);
        var fill = CreateBar(fillArea.transform, "Fill", new Color(1f, 0.55f, 0.32f, 1f));
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        var handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(12f, 0f);
        handleAreaRect.offsetMax = new Vector2(-12f, 0f);

        var handleObject = new GameObject("Handle", typeof(RectTransform));
        handleObject.transform.SetParent(handleArea.transform, false);
        var handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0f, 0.5f);
        handleRect.anchorMax = new Vector2(0f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(22f, 22f);
        var handleImage = handleObject.AddComponent<Image>();
        handleImage.sprite = White();
        handleImage.color = Color.white;

        var backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0f, 0.5f);
        backgroundRect.anchorMax = new Vector2(1f, 0.5f);
        backgroundRect.pivot = new Vector2(0.5f, 0.5f);
        backgroundRect.sizeDelta = new Vector2(0f, 8f);
        backgroundRect.anchoredPosition = Vector2.zero;

        var hit = sliderObject.AddComponent<Image>();
        hit.sprite = White();
        hit.color = new Color(1f, 1f, 1f, 0.01f);
        hit.raycastTarget = true;

        var slider = sliderObject.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(SetMusicVolume);
        slider.SetValueWithoutNotify(GameMusic.UserVolume);
        SetMusicVolume(GameMusic.UserVolume);
        GameSfx.Bind(sliderObject);
        this.sliderRect = sliderRect;
        sliderHandle = handleRect;
        sliderDust = sliderObject.GetComponent<UiButtonSound>();
        sliderDust.hoverDust = false;
        sliderObject.AddComponent<SliderDragWatch>().menu = this;
        sliderValue = GameMusic.UserVolume;
        sliderSteps = 0;
        sliderNext = Random.Range(3, 6);
        sliderReady = true;
    }

    Image CreateBar(Transform parent, string name, Color color)
    {
        var bar = new GameObject(name, typeof(RectTransform));
        bar.transform.SetParent(parent, false);
        var image = bar.AddComponent<Image>();
        image.sprite = White();
        image.color = color;
        image.raycastTarget = name == "Background";
        return image;
    }

    void SetMusicVolume(float value)
    {
        GameMusic.SetUserVolume(value);
        if (speakerImage == null)
            return;

        Sprite icon = speakerLoudSprite;
        if (value <= 0.001f)
            icon = speakerMutedSprite;
        else if (value < 0.5f)
            icon = speakerQuietSprite;

        if (icon != null)
            speakerImage.sprite = icon;

        if (!sliderReady || sliderDust == null || sliderRect == null || sliderHandle == null)
        {
            sliderValue = value;
            return;
        }

        float delta = value - sliderValue;
        sliderValue = value;
        if (!sliderDragging || Mathf.Abs(delta) < 0.0008f)
            return;

        sliderSteps++;
        if (sliderSteps < sliderNext)
            return;

        sliderSteps = 0;
        sliderNext = Random.Range(3, 6);
        Vector2 at = sliderRect.InverseTransformPoint(sliderHandle.position);
        sliderDust.SprayOpposite(at, new Vector2(Mathf.Sign(delta), 0f));
    }

    public void SetSliderDragging(bool dragging)
    {
        sliderDragging = dragging;
        if (!dragging)
        {
            sliderSteps = 0;
            sliderNext = Random.Range(3, 6);
        }
    }

    Sprite White()
    {
        if (whiteSprite != null)
            return whiteSprite;

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        texture.filterMode = FilterMode.Point;
        whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        return whiteSprite;
    }
}

/// <summary>
/// The track click jumps the knob. Dust only belongs to a real drag.
/// </summary>
public class SliderDragWatch : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public PauseMenu menu;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (menu != null)
            menu.SetSliderDragging(true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (menu != null)
            menu.SetSliderDragging(true);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (menu != null)
            menu.SetSliderDragging(false);
    }
}
