using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Looping level music. Fades up from quiet at a level start, ducks when a level ends,
/// and follows how fast the character is moving. A light waveshaper sits on the voice.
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
    const float Drive = 1.65f;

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

    public static void Lower()
    {
        var music = Ensure();
        music.envelopeTarget = DuckLevel;
        music.fadeSeconds = DuckSeconds;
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
        envelope = LevelEntrance;
        envelopeTarget = 1f;
        fadeSeconds = FadeInSeconds;
    }

    void EnterMenu()
    {
        envelopeTarget = 1f;
        fadeSeconds = 1.2f;
    }

    void Update()
    {
        if (source == null || clip == null)
            return;

        if (!source.isPlaying)
            source.Play();

        float rate = fadeSeconds <= 0.01f ? 1f : 1f / fadeSeconds;
        envelope = Mathf.MoveTowards(envelope, envelopeTarget, Time.unscaledDeltaTime * rate);
        source.volume = UserVolume * envelope;

        if (player == null)
            player = FindAnyObjectByType<PlayerWalk>();

        float targetPitch = 1f;
        if (player != null)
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

        pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, 0.45f, Mathf.Infinity, Time.unscaledDeltaTime);
        source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = (float)Math.Tanh(data[i] * Drive) / DriveNorm;
    }
}
