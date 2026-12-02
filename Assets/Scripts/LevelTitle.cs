using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Shows the level's name once play starts. Level 3 opens like an eye first.
/// </summary>
public class LevelTitle : MonoBehaviour
{
    const float FadeInSeconds = 0.45f;
    const float HoldSeconds = 2.1f;
    const float FadeOutSeconds = 0.6f;
    const float EyeOpenSeconds = 1.8f;
    const int EyeWidth = 480;
    const int EyeHeight = 270;

    CanvasGroup group;
    RawImage eye;
    Texture2D eyeTex;
    Color32[] eyePixels;
    float startedAt = -1f;
    float shownAlpha;
    float eyeClock;
    bool waking;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        Show();
    }

    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        Show();
    }

    static void Show()
    {
        if (NameOf(SceneManager.GetActiveScene().name) == null)
            return;

        if (Object.FindAnyObjectByType<LevelTitle>() != null)
            return;

        var host = new GameObject(nameof(LevelTitle));
        host.AddComponent<LevelTitle>();
    }

    public static string NameOf(string scene)
    {
        if (scene == "Level_01")
            return "Dual";
        if (scene == "Level_02")
            return "Momentum";
        if (scene == "Level_03")
            return "Dual Momentum";
        return null;
    }

    void Awake()
    {
        string scene = SceneManager.GetActiveScene().name;
        waking = scene == "Level_03";
        Build(NameOf(scene));
        if (waking)
            PaintEye(0f);
    }

    void Update()
    {
        if (LevelTutorial.Blocking)
            return;

        if (waking && eye != null)
        {
            eyeClock += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(eyeClock / EyeOpenSeconds);
            float open = u * u * (3f - 2f * u);
            PaintEye(open);
            if (u >= 1f)
                Destroy(eye.gameObject);
        }

        if (startedAt < 0f)
            startedAt = Time.unscaledTime;

        float t = Time.unscaledTime - startedAt;
        float alpha;
        if (t < FadeInSeconds)
            alpha = t / FadeInSeconds;
        else if (t < FadeInSeconds + HoldSeconds)
            alpha = 1f;
        else
            alpha = 1f - (t - FadeInSeconds - HoldSeconds) / FadeOutSeconds;

        alpha = Mathf.Clamp01(alpha);
        shownAlpha = alpha * alpha * (3f - 2f * alpha);
        float target = PauseMenu.IsPaused ? 0f : shownAlpha;
        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / 0.12f);
        if (t >= FadeInSeconds + HoldSeconds + FadeOutSeconds && !PauseMenu.IsPaused)
            Destroy(gameObject);
    }

    void PaintEye(float open)
    {
        if (eyeTex == null)
            return;

        float cover = 1f - open;
        for (int y = 0; y < EyeHeight; y++)
        {
            float ny = (y / (float)(EyeHeight - 1)) * 2f - 1f;
            float band = Mathf.SmoothStep(0.2f, 1f, Mathf.Abs(ny));
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(band * cover * 110f), 0, 255);
            var pixel = new Color32(0, 0, 0, a);
            for (int x = 0; x < EyeWidth; x++)
                eyePixels[y * EyeWidth + x] = pixel;
        }

        eyeTex.SetPixels32(eyePixels);
        eyeTex.Apply(false);
    }

    void Build(string title)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (waking)
            BuildEye();

        var titleObject = new GameObject("Title", typeof(RectTransform));
        titleObject.transform.SetParent(transform, false);
        var titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -96f);
        titleRect.sizeDelta = new Vector2(1600f, 220f);
        group = titleObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var font = Resources.Load<Font>("VCR_OSD_MONO");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        const int size = 160;
        font.RequestCharactersInTexture(title, size, FontStyle.Normal);
        if (font.material != null && font.material.mainTexture != null)
            font.material.mainTexture.filterMode = FilterMode.Point;

        var text = titleObject.AddComponent<Text>();
        text.font = font;
        text.text = title;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    void BuildEye()
    {
        eyeTex = new Texture2D(EyeWidth, EyeHeight, TextureFormat.RGBA32, false);
        eyeTex.filterMode = FilterMode.Bilinear;
        eyeTex.wrapMode = TextureWrapMode.Clamp;
        eyePixels = new Color32[EyeWidth * EyeHeight];

        var eyeObject = new GameObject("Eye", typeof(RectTransform));
        eyeObject.transform.SetParent(transform, false);
        var eyeRect = eyeObject.GetComponent<RectTransform>();
        eyeRect.anchorMin = Vector2.zero;
        eyeRect.anchorMax = Vector2.one;
        eyeRect.offsetMin = Vector2.zero;
        eyeRect.offsetMax = Vector2.zero;
        eye = eyeObject.AddComponent<RawImage>();
        eye.texture = eyeTex;
        eye.color = Color.white;
        eye.raycastTarget = false;
    }
}
