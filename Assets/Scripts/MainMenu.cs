using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu over a live slice of the game. Play sits in the sky, quit in the corner,
/// and a light vignette keeps the edges dark.
/// </summary>
public class MainMenu : MonoBehaviour
{
    static readonly Color PhaseOrange = new Color(1f, 0.6392157f, 0f, 0.9f);
    static readonly Color PhasePink = new Color(1f, 0.4666667f, 0.6588235f, 0.9f);
    const float CycleSeconds = 7f;

    [SerializeField] Sprite playSprite;
    [SerializeField] Sprite quitSprite;

    Image vignette;
    Image wash;
    GameObject menuRoot;
    bool starting;

    void Awake()
    {
        Time.timeScale = 1f;
        EnsureEventSystem();
        Build();
    }

    void Update()
    {
        if (vignette == null)
            return;

        if (wash == null)
            return;

        float t = Mathf.PingPong(Time.time / CycleSeconds, 1f);
        t = t * t * (3f - 2f * t);
        var color = Color.Lerp(PhaseOrange, PhasePink, t);
        color.a = 0.1f;
        wash.color = color;
    }

    public void Play()
    {
        if (starting)
            return;

        starting = true;
        var blackout = MenuBlackout.Show();
        GameMusic.DepartForLevel(blackout.LevelReady);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        var eventObject = new GameObject("EventSystem");
        eventObject.AddComponent<EventSystem>();
        eventObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    void Build()
    {
        var canvasObject = new GameObject("MainMenuUI");
        menuRoot = canvasObject;
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        var stage = GetComponent<MenuStage>();
        if (stage != null)
            stage.Play();

        var washRect = CreateStretch(canvasObject.transform, "Wash");
        wash = washRect.gameObject.AddComponent<Image>();
        wash.sprite = WhiteSprite();
        wash.raycastTarget = false;
        wash.color = new Color(PhaseOrange.r, PhaseOrange.g, PhaseOrange.b, 0.1f);

        vignette = CreateStretch(canvasObject.transform, "Vignette").gameObject.AddComponent<Image>();
        vignette.sprite = VignetteSprite();
        vignette.raycastTarget = false;
        vignette.color = new Color(0f, 0f, 0f, 1f);

        const float playHeight = 180f;
        float playWidth = playHeight * (32f / 56f);
        float playShift = playWidth * ((16f - 11.38f) / 32f);
        CreateIcon(canvasObject.transform, playSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(playShift, 0f), new Vector2(playWidth, playHeight), Play);
        CreateIcon(canvasObject.transform, quitSprite, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(110f, 110f), Quit);
    }

    static RectTransform CreateStretch(Transform parent, string name)
    {
        var item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        var rect = item.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    static void CreateIcon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var buttonObject = new GameObject(sprite != null ? sprite.name : "Button", typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var image = buttonObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = Color.white;

        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        GameSfx.Bind(button);
    }

    static Sprite VignetteSprite()
    {
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.InverseLerp(0.7f, 1.25f, distance);
                alpha = Mathf.Clamp01(alpha);
                alpha = Mathf.Pow(alpha, 1.6f) * 0.42f;
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(0, 0, 0, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    static Sprite WhiteSprite()
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }
}

/// <summary>
/// Fades the menu to black, then fades that black away once level 1 is open.
/// </summary>
public class MenuBlackout : MonoBehaviour
{
    const float FadeInSeconds = 0.75f;
    const float FadeOutSeconds = 0.85f;

    Image veil;
    bool levelReady;
    bool loading;
    bool opening;
    int hold;
    float fadeT;

    public static MenuBlackout Show()
    {
        var root = new GameObject("LevelLoadCover");
        Object.DontDestroyOnLoad(root);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var imageObject = new GameObject("Cover", typeof(RectTransform));
        imageObject.transform.SetParent(root.transform, false);
        var rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = imageObject.AddComponent<Image>();
        image.sprite = White();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = true;

        var blackout = root.AddComponent<MenuBlackout>();
        blackout.veil = image;
        return blackout;
    }

    public void LevelReady()
    {
        levelReady = true;
    }

    void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnLoaded;
        opening = true;
        hold = 2;
        fadeT = 0f;
    }

    void Update()
    {
        if (veil == null)
            return;

        if (!opening)
        {
            fadeT = Mathf.MoveTowards(fadeT, 1f, Time.unscaledDeltaTime / FadeInSeconds);
            float inCurve = fadeT * fadeT * (3f - 2f * fadeT);
            veil.color = new Color(0f, 0f, 0f, inCurve);
            if (fadeT >= 1f && levelReady && !loading)
            {
                loading = true;
                SceneManager.sceneLoaded += OnLoaded;
                SceneManager.LoadScene("Level_01");
            }
            return;
        }

        if (hold > 0)
        {
            hold--;
            veil.color = Color.black;
            return;
        }

        fadeT = Mathf.MoveTowards(fadeT, 1f, Time.unscaledDeltaTime / FadeOutSeconds);
        float outCurve = fadeT * fadeT * (3f - 2f * fadeT);
        veil.color = new Color(0f, 0f, 0f, 1f - outCurve);
        if (fadeT >= 1f)
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnLoaded;
    }

    static Sprite White()
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }
}
