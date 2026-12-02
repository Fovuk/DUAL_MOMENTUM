using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Looping level music. Fades up from quiet at a level start, ducks when a level ends,
/// and follows how fast the character is moving. Pause sinks it under a low-pass,
/// like hearing it through water. A light waveshaper sits on the voice.
/// </summary>
public class GameMusic : MonoBehaviour
{
    const string VolumeKey = "dual.music.volume";
    const float FadeInSeconds = 1.8f;
    const float DuckSeconds = 0.6f;
    const float DuckLevel = 0.2f;
    const float LevelEntrance = 0.04f;
    const float SlowPitch = 0.84f;
    const float FastPitch = 1.32f;
    const float DeathPitch = 0.62f;
    const float DeathSinkSeconds = 1.15f;
    const float Drive = 1.65f;
    const float UnderwaterHz = 560f;
    const float OpenHz = 17000f;
    const float MuffleSeconds = 0.28f;

    static readonly float DriveNorm = (float)Math.Tanh(Drive);

    public static float UserVolume { get; private set; } = 0.6f;

    static GameMusic active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadVolume()
    {
        UserVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.6f));
    }

    AudioSource source;
    AudioClip clip;
    PlayerWalk player;
    float envelope = LevelEntrance;
    float envelopeTarget = 1f;
    float fadeSeconds = FadeInSeconds;
    float pitch = 1f;
    float pitchVelocity;
    float sinkUntil;
    bool inMenu;
    bool silenced;
    System.Action afterDepart;
    int cachedRate;
    volatile float muffleTarget;
    volatile float wetCoeff = 0.2f;
    volatile float dryCoeff = 1f;
    volatile float muffleFollow = 0.0001f;
    volatile float wobbleStep;
    float muffle;
    float wobblePhase;
    float lowLeft;
    float lowRight;
    float lowLeft2;
    float lowRight2;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    public static void SetUserVolume(float value)
    {
        UserVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, UserVolume);
    }

    public static void Sink()
    {
        var music = Ensure();
        music.sinkUntil = Time.unscaledTime + DeathSinkSeconds;
    }

    public static void Cut()
    {
        var music = Ensure();
        music.silenced = true;
        music.envelope = 0f;
        music.envelopeTarget = 0f;
        music.afterDepart = null;
        if (music.source == null)
            return;

        music.source.volume = 0f;
        music.source.Stop();
    }

    public static void Lower()
    {
        var music = Ensure();
        music.envelopeTarget = DuckLevel;
        music.fadeSeconds = DuckSeconds;
    }

    public static void DepartForLevel(System.Action then)
    {
        var music = Ensure();
        if (music.source == null || music.clip == null)
        {
            then?.Invoke();
            return;
        }

        music.afterDepart = then;
        music.envelopeTarget = 0f;
        music.fadeSeconds = 0.5f;
    }

    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        var music = Ensure();
        if (IsLevel(scene.name))
            music.EnterLevel();
        else
            music.EnterMenu();
    }

    static bool IsLevel(string sceneName)
    {
        return sceneName == "Level_01" || sceneName == "Level_02" || sceneName == "Level_03";
    }

    static GameMusic Ensure()
    {
        if (active != null)
            return active;

        var host = new GameObject(nameof(GameMusic));
        DontDestroyOnLoad(host);
        active = host.AddComponent<GameMusic>();
        return active;
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.pitch = 1f;
        source.volume = 0f;
        clip = Resources.Load<AudioClip>("Music");
        if (clip == null)
            return;

        source.clip = clip;
        source.Play();
    }

    void EnterLevel()
    {
        silenced = false;
        inMenu = false;
        player = null;
        envelope = LevelEntrance;
        envelopeTarget = 1f;
        fadeSeconds = FadeInSeconds;
    }

    void EnterMenu()
    {
        silenced = false;
        inMenu = true;
        envelopeTarget = 1f;
        fadeSeconds = 1.2f;
        if (source != null && !source.isPlaying)
        {
            source.time = 0f;
            source.Play();
        }
    }

    void Update()
    {
        if (source == null || clip == null)
            return;

        if (silenced)
        {
            source.volume = 0f;
            if (source.isPlaying)
                source.Stop();
            return;
        }

        if (!source.isPlaying)
            source.Play();

        float rate = fadeSeconds <= 0.01f ? 1f : 1f / fadeSeconds;
        envelope = Mathf.MoveTowards(envelope, envelopeTarget, Time.unscaledDeltaTime * rate);
        source.volume = UserVolume * envelope;

        if (afterDepart != null && envelope <= 0.008f)
        {
            source.Stop();
            source.time = 0f;
            source.Play();
            envelope = 0f;
            source.volume = 0f;
            var next = afterDepart;
            afterDepart = null;
            next();
        }

        if (player == null)
            player = FindAnyObjectByType<PlayerWalk>();

        bool sinking = Time.unscaledTime < sinkUntil;
        float targetPitch = 1f;
        if (sinking)
            targetPitch = DeathPitch;
        else if (player != null)
        {
            float speed = player.HorizontalSpeed;
            if (speed < 0.12f)
                targetPitch = SlowPitch;
            else
            {
                float t = Mathf.Clamp01((speed - 0.25f) / 7f);
                t = t * t * (3f - 2f * t);
                targetPitch = Mathf.Lerp(1f, FastPitch, t);
            }
        }

        pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, sinking ? 0.2f : 0.45f, Mathf.Infinity, Time.unscaledDeltaTime);
        source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        muffleTarget = inMenu || PauseMenu.IsPaused || sinking ? 1f : 0f;
        PrepareMuffle();
    }

    void PrepareMuffle()
    {
        int rate = AudioSettings.outputSampleRate;
        if (rate < 8000)
            rate = 48000;
        if (rate == cachedRate)
            return;

        cachedRate = rate;
        wetCoeff = 1f - (float)Math.Exp(-2.0 * Math.PI * UnderwaterHz / rate);
        dryCoeff = 1f - (float)Math.Exp(-2.0 * Math.PI * OpenHz / rate);
        muffleFollow = 1f / (rate * MuffleSeconds);
        wobbleStep = (float)(2.0 * Math.PI * 0.35 / rate);
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        float target = muffleTarget;
        float wet = wetCoeff;
        float dry = dryCoeff;
        float follow = muffleFollow;
        float step = wobbleStep;
        int count = data.Length;

        if (channels >= 2)
        {
            for (int i = 0; i + 1 < count; i += channels)
            {
                muffle += (target - muffle) * follow;
                wobblePhase += step;
                float breath = 0.86f + 0.14f * (float)Math.Sin(wobblePhase);
                float coeff = dry + ((wet * breath) - dry) * muffle;
                data[i] = Muffle(data[i], coeff, ref lowLeft, ref lowLeft2);
                data[i + 1] = Muffle(data[i + 1], coeff, ref lowRight, ref lowRight2);
            }
            return;
        }

        for (int i = 0; i < count; i++)
        {
            muffle += (target - muffle) * follow;
            float coeff = dry + (wet - dry) * muffle;
            data[i] = Muffle(data[i], coeff, ref lowLeft, ref lowLeft2);
        }
    }

    static float Muffle(float sample, float coeff, ref float pole, ref float pole2)
    {
        float driven = (float)Math.Tanh(sample * Drive) / DriveNorm;
        pole += coeff * (driven - pole);
        pole2 += coeff * (pole - pole2);
        return pole2;
    }
}
