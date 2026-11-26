using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fades through the level's peach background so a scene change does not cut.
/// </summary>
public class LevelFade : MonoBehaviour
{
    static readonly Color Veil = new Color(1f, 0.7960785f, 0.6745098f, 1f);
    const float FadeOutSeconds = 0.32f;
    const float FadeInSeconds = 0.38f;

    static LevelFade active;

    Image veil;
    string sceneName;
    float alpha;
    bool loaded;
    int holdFrames;

    public static void Load(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || active != null)
            return;

        GameMusic.Lower();
        var root = new GameObject("LevelFade");
        DontDestroyOnLoad(root);
        active = root.AddComponent<LevelFade>();
        active.sceneName = sceneName;
        active.Build();
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var imageObject = new GameObject("Veil", typeof(RectTransform));
        imageObject.transform.SetParent(transform, false);
        var rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        veil = imageObject.AddComponent<Image>();
        veil.color = new Color(Veil.r, Veil.g, Veil.b, 0f);
        veil.raycastTarget = true;
    }

    void Update()
    {
        if (!loaded)
        {
            alpha = Mathf.MoveTowards(alpha, 1f, Time.unscaledDeltaTime / FadeOutSeconds);
            Paint();
            if (alpha < 1f)
                return;

            loaded = true;
            holdFrames = 2;
            SceneManager.sceneLoaded += CoverFirstFrames;
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (holdFrames > 0)
        {
            holdFrames--;
            alpha = 1f;
            Paint();
            return;
        }

        alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime / FadeInSeconds);
        Paint();
        if (alpha > 0f)
            return;

        active = null;
        Destroy(gameObject);
    }

    void CoverFirstFrames(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= CoverFirstFrames;
        holdFrames = 2;
    }

    void Paint()
    {
        if (veil == null)
            return;

        veil.color = new Color(Veil.r, Veil.g, Veil.b, alpha);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= CoverFirstFrames;
        if (active == this)
            active = null;
    }
}
