using UnityEngine;

/// <summary>
/// Jump, landing, fall, quick drop, footsteps, and the sting that plays on a door.
/// </summary>
public class GameSfx : MonoBehaviour
{
    static GameSfx active;

    AudioSource oneshot;
    AudioSource impact;
    AudioSource falling;
    AudioSource enter;
    AudioClip jumpClip;
    AudioClip landClip;
    AudioClip dropClip;
    AudioClip fallClip;
    AudioClip enterClip;
    AudioClip stepClip;
    AudioSource[] stepVoices;
    int stepVoice;
    bool fallWanted;
    float fallVolume;

    const float FallInSeconds = 1.4f;
    const float FallOutSeconds = 0.4f;
    const float FallStartVolume = 0.04f;
    const float FallMaxVolume = 0.38f;

    static GameSfx Ensure()
    {
        if (active != null)
            return active;

        var host = new GameObject(nameof(GameSfx));
        DontDestroyOnLoad(host);
        active = host.AddComponent<GameSfx>();
        return active;
    }

    void Awake()
    {
        oneshot = AddSource(false);
        impact = AddSource(false);
        falling = AddSource(false);
        enter = AddSource(false);
        jumpClip = Resources.Load<AudioClip>("Jump");
        landClip = Resources.Load<AudioClip>("Landing");
        dropClip = Resources.Load<AudioClip>("Quickdrop");
        fallClip = Resources.Load<AudioClip>("Fall");
        enterClip = Resources.Load<AudioClip>("Enter");
        stepClip = Resources.Load<AudioClip>("Step");
        stepVoices = new AudioSource[3];
        for (int i = 0; i < stepVoices.Length; i++)
            stepVoices[i] = AddSource(false);
    }

    AudioSource AddSource(bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = loop;
        return source;
    }

    public static void Step(float momentum)
    {
        var sfx = Ensure();
        if (sfx.stepClip == null || sfx.stepVoices == null || sfx.stepVoices.Length == 0)
            return;

        float speed = Mathf.Lerp(1f, 2.4f, Mathf.Clamp01(momentum));
        float pitch = speed * Random.Range(0.88f, 1.12f);
        var voice = sfx.stepVoices[sfx.stepVoice % sfx.stepVoices.Length];
        sfx.stepVoice++;
        sfx.Play(voice, sfx.stepClip, 0.7f, pitch, vary: false);
    }

    public static void Jump()
    {
        var sfx = Ensure();
        sfx.Play(sfx.oneshot, sfx.jumpClip, 1f, 1f);
    }

    public static void Land()
    {
        var sfx = Ensure();
        sfx.Play(sfx.impact, sfx.landClip, 1f, 2.15f);
    }

    public static void LandHeavy()
    {
        var sfx = Ensure();
        sfx.Play(sfx.impact, sfx.landClip, 1.65f, 1.85f);
    }

    public static void QuickDrop()
    {
        var sfx = Ensure();
        sfx.ApplyFalling(false);
        sfx.Play(sfx.oneshot, sfx.dropClip, 0.3f, 1f);
    }

    public static void SetFalling(bool fallingNow)
    {
        Ensure().ApplyFalling(fallingNow);
    }

    public static void EnterDoor()
    {
        Ensure().PlayEnter();
    }

    void PlayEnter()
    {
        if (enterClip == null)
            return;

        enter.pitch = Random.Range(0.94f, 1.06f);
        enter.Stop();
        enter.clip = enterClip;
        enter.Play();
    }

    void Update()
    {
        if (falling == null || !falling.isPlaying)
            return;

        float target = fallWanted ? FallMaxVolume : 0f;
        float seconds = fallWanted ? FallInSeconds : FallOutSeconds;
        fallVolume = Mathf.MoveTowards(fallVolume, target, Time.deltaTime / seconds * FallMaxVolume);
        falling.volume = fallVolume;
        if (!fallWanted && fallVolume <= 0.001f)
        {
            falling.Stop();
            falling.volume = FallStartVolume;
        }
    }

    void ApplyFalling(bool fallingNow)
    {
        fallWanted = fallingNow && fallClip != null;
        if (!fallWanted || falling.isPlaying)
            return;

        falling.pitch = Random.Range(0.94f, 1.06f);
        falling.clip = fallClip;
        falling.loop = true;
        fallVolume = FallStartVolume;
        falling.volume = fallVolume;
        falling.Play();
    }

    void Play(AudioSource source, AudioClip clip, float volume, float pitchCenter, bool vary = true)
    {
        if (clip == null)
            return;

        source.pitch = vary ? pitchCenter * Random.Range(0.94f, 1.06f) : pitchCenter;
        source.PlayOneShot(clip, volume);
    }
}
