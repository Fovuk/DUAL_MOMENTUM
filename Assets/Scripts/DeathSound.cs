using UnityEngine;

/// <summary>
/// Plays the death recording when the character dies.
/// </summary>
public class DeathSound : MonoBehaviour
{
    const float RetriggerDelay = 0.15f;

    static DeathSound active;

    AudioSource source;
    AudioClip clip;
    float startedAt;

    public static void Play()
    {
        if (active == null)
        {
            var host = new GameObject(nameof(DeathSound));
            DontDestroyOnLoad(host);
            active = host.AddComponent<DeathSound>();
        }

        active.StartSequence();
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = false;
        clip = Resources.Load<AudioClip>("Death");
    }

    void StartSequence()
    {
        if (clip == null)
            return;

        if (source.isPlaying && Time.unscaledTime - startedAt < RetriggerDelay)
            return;

        source.Stop();
        source.pitch = Random.Range(0.94f, 1.06f);
        source.clip = clip;
        source.Play();
        startedAt = Time.unscaledTime;
    }
}
