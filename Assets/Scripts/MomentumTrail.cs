using UnityEngine;

/// <summary>
/// Afterimage that stretches farther behind the character as speed rises.
/// </summary>
public class MomentumTrail : MonoBehaviour
{
    const int Ghosts = 28;

    PlayerWalk player;
    SpriteRenderer source;
    SpriteRenderer[] ghosts;
    float[] age;
    float[] life;
    float[] shownAtBirth;
    float dropTimer;

    public static MomentumTrail Attach(PlayerWalk owner, SpriteRenderer sprite)
    {
        var trail = owner.gameObject.AddComponent<MomentumTrail>();
        trail.player = owner;
        trail.source = sprite;
        trail.ghosts = new SpriteRenderer[Ghosts];
        trail.age = new float[Ghosts];
        trail.life = new float[Ghosts];
        trail.shownAtBirth = new float[Ghosts];
        for (int i = 0; i < Ghosts; i++)
        {
            var ghostObject = new GameObject("SpeedTrail");
            ghostObject.transform.SetParent(null, false);
            var renderer = ghostObject.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 9;
            renderer.enabled = false;
            trail.ghosts[i] = renderer;
            trail.age[i] = 1f;
            trail.life[i] = 1f;
        }

        return trail;
    }

    void OnDestroy()
    {
        if (ghosts == null)
            return;

        for (int i = 0; i < ghosts.Length; i++)
        {
            if (ghosts[i] != null)
                Destroy(ghosts[i].gameObject);
        }
    }

    public void Clear()
    {
        if (ghosts == null)
            return;

        for (int i = 0; i < ghosts.Length; i++)
        {
            age[i] = life[i];
            ghosts[i].enabled = false;
        }
    }

    void LateUpdate()
    {
        if (player == null || source == null || PauseMenu.IsPaused)
            return;

        float speed = player.HorizontalSpeed;
        for (int i = 0; i < ghosts.Length; i++)
        {
            if (!ghosts[i].enabled)
                continue;

            age[i] += Time.deltaTime;
            if (age[i] >= life[i])
            {
                ghosts[i].enabled = false;
                continue;
            }

            var color = ghosts[i].color;
            color.a = shownAtBirth[i] * (1f - age[i] / life[i]) * 0.75f;
            ghosts[i].color = color;
        }

        if (speed < 0.35f)
            return;

        float span = 0.12f + speed * 0.09f;
        float interval = Mathf.Lerp(0.05f, 0.018f, Mathf.Clamp01(speed / 3f));
        dropTimer += Time.deltaTime;
        if (dropTimer < interval)
            return;

        dropTimer = 0f;
        int slot = 0;
        float oldest = -1f;
        for (int i = 0; i < age.Length; i++)
        {
            float done = life[i] <= 0.001f ? 1f : age[i] / life[i];
            if (done > oldest)
            {
                oldest = done;
                slot = i;
            }
        }

        var ghost = ghosts[slot];
        ghost.sprite = source.sprite;
        ghost.flipX = source.flipX;
        ghost.sortingOrder = source.sortingOrder - 1;
        ghost.transform.position = source.transform.position;
        ghost.transform.rotation = source.transform.rotation;
        float shown = Mathf.Clamp01(speed / 1.2f);
        float heat = Mathf.Clamp01((speed - 0.7f) / 2.2f);
        var tint = Color.Lerp(source.color, Color.white, heat);
        tint.a = shown * 0.75f;
        ghost.color = tint;
        ghost.enabled = true;
        age[slot] = 0f;
        life[slot] = span;
        shownAtBirth[slot] = shown;
    }
}
