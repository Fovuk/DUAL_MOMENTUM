using UnityEngine;

/// <summary>
/// Ends the level when the player walks into the door.
/// </summary>
public class LevelExit : MonoBehaviour
{
    bool used;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used)
            return;

        var player = other.GetComponentInParent<PlayerWalk>();
        if (player == null)
            return;

        used = true;
        player.FinishLevel();
    }
}
