using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level 1 and Level 2 open on a paper note. The game stays frozen until the note is clicked away.
/// </summary>
public class LevelTutorial : MonoBehaviour
{
    const float LockSeconds = 2f;
    const float FadeInSeconds = 0.45f;
    const float FadeOutSeconds = 0.35f;

    public static bool Blocking { get; private set; }

    CanvasGroup group;
    float shownAt;
    float alpha;
    bool closing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        ShowIfTutorial();
    }

    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        ShowIfTutorial();
    }

    static void ShowIfTutorial()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene != "Level_01" && scene != "Level_02")
        {
            Blocking = false;
            return;
        }

        if (Object.FindAnyObjectByType<LevelTutorial>() != null)
            return;

        var host = new GameObject(nameof(LevelTutorial));
        host.AddComponent<LevelTutorial>();
    }

    void Awake()
    {
        Blocking = true;
        shownAt = Time.unscaledTime;
        Build();
    }

    void Start()
    {
        Time.timeScale = 0f;
    }

    void OnDestroy()
    {
        Blocking = false;
        if (!PauseMenu.IsPaused)
            Time.timeScale = 1f;
    }

    void Update()
    {
        if (!closing)
        {
            alpha = Mathf.MoveTowards(alpha, 1f, Time.unscaledDeltaTime / FadeInSeconds);
            group.alpha = alpha;

            bool open = alpha >= 1f && Time.unscaledTime - shownAt >= LockSeconds;
            var mouse = Mouse.current;
            if (open && mouse != null && mouse.leftButton.wasPressedThisFrame)
                closing = true;
            return;
        }

        alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime / FadeOutSeconds);
        group.alpha = alpha;
        if (alpha > 0f)
            return;

        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var shadeObject = new GameObject("Shade", typeof(RectTransform));
        shadeObject.transform.SetParent(transform, false);
        var shadeRect = shadeObject.GetComponent<RectTransform>();
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = Vector2.zero;
        shadeRect.offsetMax = Vector2.zero;
        var shade = shadeObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0.4f);
        shade.raycastTarget = false;

        var art = new GameObject("Drawing", typeof(RectTransform));
        art.transform.SetParent(transform, false);
        var artRect = art.GetComponent<RectTransform>();
        artRect.anchorMin = new Vector2(0.5f, 0.5f);
        artRect.anchorMax = new Vector2(0.5f, 0.5f);
        artRect.sizeDelta = new Vector2(540f, 902f);
        var image = art.AddComponent<Image>();
        string drawing = SceneManager.GetActiveScene().name == "Level_02"
            ? "LevelTutorialMomentum"
            : "LevelTutorial";
        image.sprite = Resources.Load<Sprite>(drawing);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }
}
