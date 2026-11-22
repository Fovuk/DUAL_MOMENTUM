using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu: the supplied backdrop, a centered play button, quit at the bottom right,
/// and a vignette that drifts between the orange and pink phase colors.
/// </summary>
public class MainMenu : MonoBehaviour
{
    static readonly Color PhaseOrange = new Color(1f, 0.6392157f, 0f, 0.9f);
    static readonly Color PhasePink = new Color(1f, 0.4666667f, 0.6588235f, 0.9f);
    const float CycleSeconds = 7f;

    [SerializeField] Sprite background;
    [SerializeField] Sprite playSprite;
    [SerializeField] Sprite quitSprite;

    Image vignette;
    GameObject menuRoot;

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

        float t = Mathf.PingPong(Time.time / CycleSeconds, 1f);
        t = t * t * (3f - 2f * t);
        var color = Color.Lerp(PhaseOrange, PhasePink, t);
        color.a = 0.38f;
        vignette.color = color;
    }

    public void Play()
    {
        if (vignette != null)
            vignette.gameObject.SetActive(false);
        vignette = null;

        var cover = new GameObject("LevelLoadCover");
        DontDestroyOnLoad(cover);
        var canvas = cover.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = cover.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var imageObject = new GameObject("Cover", typeof(RectTransform));
        imageObject.transform.SetParent(cover.transform, false);
        var rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = imageObject.AddComponent<Image>();
        image.sprite = background;
        image.color = Color.white;
        image.raycastTarget = false;

        SceneManager.sceneLoaded += RemoveCover;
        SceneManager.LoadScene("Level_01");

        void RemoveCover(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= RemoveCover;
            if (cover != null)
                Destroy(cover);
        }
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
        canvas.sortingOrder = 0;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        var backdrop = CreateStretch(canvasObject.transform, "Background");
        var backdropImage = backdrop.gameObject.AddComponent<Image>();
        backdropImage.sprite = background;
        backdropImage.preserveAspect = false;
        backdropImage.raycastTarget = false;
        backdropImage.color = Color.white;

        vignette = CreateStretch(canvasObject.transform, "Vignette").gameObject.AddComponent<Image>();
        vignette.sprite = VignetteSprite();
        vignette.raycastTarget = false;
        vignette.color = PhaseOrange;

        CreateIcon(canvasObject.transform, playSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f), Play);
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
                float alpha = Mathf.InverseLerp(0.82f, 1.28f, distance);
                alpha = Mathf.Clamp01(alpha);
                alpha = Mathf.Pow(alpha, 2.1f);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }
}
