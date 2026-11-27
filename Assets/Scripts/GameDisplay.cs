using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Borderless fullscreen for the built game. F11 and Alt+Enter toggle it.
/// The choice is remembered. In the editor the same toggle fills the Game view.
/// </summary>
public class GameDisplay : MonoBehaviour
{
    const string Key = "dual.fullscreen";

    static GameDisplay active;

    public static bool IsFullscreen
    {
        get
        {
#if UNITY_EDITOR
            return EditorMaximized();
#else
            return Screen.fullScreen;
#endif
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (active != null)
            return;

        var host = new GameObject(nameof(GameDisplay));
        DontDestroyOnLoad(host);
        active = host.AddComponent<GameDisplay>();

#if !UNITY_EDITOR
        ApplyPlayer(PlayerPrefs.GetInt(Key, 1) == 1);
#endif
    }

    public static void Toggle()
    {
        Set(!IsFullscreen);
    }

    public static void Set(bool fullscreen)
    {
#if UNITY_EDITOR
        SetEditorMaximized(fullscreen);
#else
        ApplyPlayer(fullscreen);
#endif
        PlayerPrefs.SetInt(Key, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        bool alt = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
        bool toggle = keyboard.f11Key.wasPressedThisFrame
            || (alt && keyboard.enterKey.wasPressedThisFrame);
        if (toggle)
            Toggle();
    }

#if !UNITY_EDITOR
    static void ApplyPlayer(bool fullscreen)
    {
        var resolution = Screen.currentResolution;
        if (fullscreen)
        {
            Screen.SetResolution(resolution.width, resolution.height, FullScreenMode.FullScreenWindow);
            return;
        }

        int height = Mathf.Min(900, Mathf.Max(480, resolution.height - 160));
        int width = Mathf.RoundToInt(height * 16f / 9f);
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
    }
#endif

#if UNITY_EDITOR
    static bool EditorMaximized()
    {
        var window = GameView(create: false);
        return window != null && window.maximized;
    }

    static void SetEditorMaximized(bool fullscreen)
    {
        var window = GameView(create: true);
        if (window != null && window.maximized != fullscreen)
            window.maximized = fullscreen;
    }

    static UnityEditor.EditorWindow GameView(bool create)
    {
        var type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
        if (type == null)
            return null;

        var views = Resources.FindObjectsOfTypeAll(type);
        if (views != null && views.Length > 0)
            return views[0] as UnityEditor.EditorWindow;

        if (!create)
            return null;

        return UnityEditor.EditorWindow.GetWindow(type);
    }
#endif
}
