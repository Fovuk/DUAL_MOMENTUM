using UnityEngine;

/// <summary>
/// Shown when the last level is cleared.
/// </summary>
public class GameFinished : MonoBehaviour
{
    GUIStyle style;

    public static void Show()
    {
        if (FindAnyObjectByType<GameFinished>() != null)
            return;

        var go = new GameObject("GameFinished");
        go.AddComponent<GameFinished>();
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(24, Mathf.RoundToInt(Screen.height * 0.08f)),
            };
            style.normal.textColor = Color.white;
        }

        GUI.Label(new Rect(0f, Screen.height * 0.38f, Screen.width, Screen.height * 0.24f), "Oyun bitti", style);
    }
}
