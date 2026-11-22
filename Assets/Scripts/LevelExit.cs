using UnityEngine;

/// <summary>
/// Ends the level when the player walks into the door.
/// </summary>
public class LevelExit : MonoBehaviour
{
    bool used;

    void OnTriggerStay2D(Collider2D other)
    {
        if (used)
            return;

        var player = other.GetComponentInParent<PlayerWalk>();
        if (player == null)
            return;

        if (Mathf.Abs(player.transform.position.x - transform.position.x) > 0.025f)
            return;

        used = true;
        player.FinishLevel();
    }

    public static void ResetAll()
    {
        var exits = Object.FindObjectsByType<LevelExit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < exits.Length; i++)
            exits[i].used = false;
    }
}
