using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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
    AudioSource uiHover;
    AudioSource uiPress;
    AudioClip jumpClip;
    AudioClip landClip;
    AudioClip dropClip;
    AudioClip fallClip;
    AudioClip enterClip;
    AudioClip stepClip;
    AudioClip hoverClip;
    AudioClip pressClip;
    AudioClip yipClip;
    AudioClip clapClip;
    AudioSource[] yipVoices;
    AudioSource clap;
    int yipVoice;
    AudioSource[] stepVoices;
    int stepVoice;
    bool fallWanted;
    float fallVolume;
    int yipsLeft;
    float yipWait;
    bool clapOn;
    float clapTime;

    const float FallInSeconds = 1.4f;
    const float FallOutSeconds = 0.4f;
    const float FallStartVolume = 0.04f;
    const float FallMaxVolume = 0.38f;
    const int YipCount = 6;
    const float YipGap = 0.16f;
    const float YipVolume = 1f;
    const float ClapVolume = 0.72f;
    const float ClapHold = 3.2f;
    const float ClapFade = 2.6f;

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
        uiHover = AddSource(false);
        uiPress = AddSource(false);
        hoverClip = Blip("UiHover", 1180f, 0.045f, 0.55f, false);
        pressClip = MouseClick();
        yipVoices = new AudioSource[YipCount];
        for (int i = 0; i < yipVoices.Length; i++)
            yipVoices[i] = AddSource(false);
        clap = AddSource(false);
        yipClip = Resources.Load<AudioClip>("Yippee");
        clapClip = Resources.Load<AudioClip>("Clapping");
        jumpClip = Resources.Load<AudioClip>("Jump");
        landClip = Resources.Load<AudioClip>("Landing");
        dropClip = Resources.Load<AudioClip>("Quickdrop");
        fallClip = FallingWind();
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

    public static void Bind(Button button)
    {
        if (button == null)
            return;

        Bind(button.gameObject);
    }

    public static void Bind(GameObject target)
    {
        if (target == null || target.GetComponent<UiButtonSound>() != null)
            return;

        target.AddComponent<UiButtonSound>();
    }

    public static void UiHover()
    {
        var sfx = Ensure();
        float pitch = Random.Range(0.86f, 1.16f);
        sfx.Play(sfx.uiHover, sfx.hoverClip, 0.42f, pitch, vary: false);
    }

    public static void UiPress()
    {
        var sfx = Ensure();
        float pitch = Random.Range(0.94f, 1.06f);
        sfx.Play(sfx.uiPress, sfx.pressClip, 0.85f, pitch, vary: false);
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

    public static void Celebrate()
    {
        Ensure().StartCheer();
    }

    public static void StopCheer()
    {
        if (active != null)
            active.EndCheer();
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
        TickCheer();
        if (falling == null || !falling.isPlaying)
            return;

        float target = fallWanted ? FallMaxVolume : 0f;
        float seconds = fallWanted ? FallInSeconds : FallOutSeconds;
        fallVolume = Mathf.MoveTowards(fallVolume, target, Time.deltaTime / seconds * FallMaxVolume);
        falling.volume = fallVolume;
        if (fallWanted)
            falling.pitch = Mathf.MoveTowards(falling.pitch, 1.35f, Time.deltaTime * 0.4f);
        if (!fallWanted && fallVolume <= 0.001f)
        {
            falling.Stop();
            falling.volume = FallStartVolume;
        }
    }

    void StartCheer()
    {
        yipsLeft = yipClip != null ? YipCount : 0;
        yipWait = 0f;
        if (clapClip == null)
            return;

        clap.Stop();
        clap.clip = clapClip;
        clap.pitch = 1f;
        clap.volume = ClapVolume;
        clap.loop = false;
        clap.time = 0f;
        clap.Play();
        clapOn = true;
        clapTime = 0f;
    }

    void EndCheer()
    {
        yipsLeft = 0;
        clapOn = false;
        if (clap != null)
        {
            clap.Stop();
            clap.volume = 0f;
        }
    }

    void TickCheer()
    {
        if (yipsLeft > 0)
        {
            yipWait -= Time.unscaledDeltaTime;
            if (yipWait <= 0f)
            {
                float pitch = Random.Range(0.9f, 1.14f);
                var voice = yipVoices[yipVoice % yipVoices.Length];
                yipVoice++;
                Play(voice, yipClip, YipVolume, pitch, vary: false);
                yipsLeft--;
                yipWait = YipGap + Random.Range(-0.02f, 0.04f);
            }
        }

        if (!clapOn || clap == null)
            return;

        clapTime += Time.unscaledDeltaTime;
        if (clapTime <= ClapHold)
        {
            clap.volume = ClapVolume;
            return;
        }

        float u = Mathf.Clamp01((clapTime - ClapHold) / ClapFade);
        u = u * u * (3f - 2f * u);
        clap.volume = ClapVolume * (1f - u);
        if (u >= 1f || !clap.isPlaying)
        {
            clap.Stop();
            clapOn = false;
        }
    }

    void ApplyFalling(bool fallingNow)
    {
        fallWanted = fallingNow && fallClip != null;
        if (!fallWanted || falling.isPlaying)
            return;

        falling.pitch = 0.75f;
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

    static AudioClip Blip(string name, float frequency, float seconds, float loudness, bool click)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * seconds);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * (click ? 46f : 78f));
            float tone = Mathf.Sin(t * frequency * Mathf.PI * 2f);
            if (click)
                tone += Mathf.Sin(t * frequency * 2.02f * Mathf.PI * 2f) * 0.35f * Mathf.Exp(-t * 90f);
            data[i] = tone * env * loudness;
        }

        var clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MouseClick()
    {
        const int rate = 44100;
        const float seconds = 0.028f;
        int count = Mathf.CeilToInt(rate * seconds);
        var data = new float[count];
        float previous = 0f;
        var rng = new System.Random(3);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float noise = (float)rng.NextDouble() * 2f - 1f;
            float tick = (noise - previous) * Mathf.Exp(-t * 420f);
            previous = noise;
            float body = Mathf.Sin(t * 140f * Mathf.PI * 2f) * Mathf.Exp(-t * 160f);
            data[i] = Mathf.Clamp(tick * 0.72f + body * 0.38f, -1f, 1f);
        }

        var clip = AudioClip.Create("UiPress", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip FallingWind()
    {
        const int rate = 44100;
        const int count = rate * 2;
        const int fade = rate / 10;
        int total = count + fade;
        var data = new float[total];
        var rng = new System.Random(11);
        float body = 0f;
        float air = 0f;
        for (int i = 0; i < total; i++)
        {
            float white = (float)rng.NextDouble() * 2f - 1f;
            body = body * 0.992f + white * 0.008f;
            air = air * 0.9f + white * 0.1f;
            float t = i / (float)rate;
            float breath = 0.78f + 0.22f * Mathf.Sin(t * 1.7f * Mathf.PI * 2f);
            data[i] = (body * 1.4f + air * 0.05f) * breath;
        }

        for (int i = 0; i < fade; i++)
        {
            float u = i / (float)fade;
            data[i] = data[i] * u + data[count + i] * (1f - u);
        }

        float peak = 0.0001f;
        for (int i = 0; i < count; i++)
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = 0.85f / peak;
        var loop = new float[count];
        for (int i = 0; i < count; i++)
            loop[i] = data[i] * gain;

        var clip = AudioClip.Create("FallWind", count, 1, rate, false);
        clip.SetData(loop, 0);
        return clip;
    }
}

/// <summary>
/// Hover and press sounds, plus pixel dust that leaves the button from under the cursor.
/// </summary>
public class UiButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    const int Motes = 16;
    const float PixelsPerUnit = 80f;

    public bool hoverDust = true;

    Button button;
    RectTransform rect;
    Image[] motes;
    RectTransform[] moteRects;
    Vector2[] velocity;
    float[] age;
    float[] life;
    static Sprite pixel;

    void Awake()
    {
        button = GetComponent<Button>();
        rect = transform as RectTransform;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Live())
            return;

        GameSfx.UiHover();
        if (hoverDust)
            Burst();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!Live())
            return;

        GameSfx.UiPress();
    }

    void Update()
    {
        TickMotes();
    }

    void Burst()
    {
        if (!Live() || rect == null)
            return;

        Vector2 local = rect.rect.center;
        var mouse = Mouse.current;
        if (mouse != null)
            OverCursor(mouse.position.ReadValue(), out local);

        int count = Random.Range(6, 12);
        for (int i = 0; i < count; i++)
            Emit(local);
    }

    bool OverCursor(Vector2 screen, out Vector2 local)
    {
        var canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, cam, out local))
            return false;

        Rect area = rect.rect;
        area.xMin -= 8f;
        area.xMax += 8f;
        area.yMin -= 8f;
        area.yMax += 8f;
        return area.Contains(local);
    }

    void Emit(Vector2 local)
    {
        EnsureMotes();
        int slot = 0;
        float oldest = -1f;
        for (int i = 0; i < Motes; i++)
        {
            float done = life[i] <= 0.001f ? 1f : age[i] / life[i];
            if (done > oldest)
            {
                oldest = done;
                slot = i;
            }
        }

        Rect area = rect.rect;
        Vector2 outward = local - area.center;
        if (outward.sqrMagnitude < 4f)
            outward = Random.insideUnitCircle;
        outward = Rotate(outward.normalized, Random.Range(-75f, 75f));
        Vector2 rim = Edge(area.center, outward, area);
        float unit = GamePixel();

        var moteRect = moteRects[slot];
        moteRect.anchoredPosition = rim + outward * Random.Range(0f, unit) + Random.insideUnitCircle * unit;
        float pixels = Random.value < 0.25f ? unit * 2f : unit;
        moteRect.sizeDelta = new Vector2(pixels, pixels);
        motes[slot].color = Color.white;
        motes[slot].enabled = true;
        velocity[slot] = outward * Random.Range(unit * 10f, unit * 22f);
        age[slot] = 0f;
        life[slot] = Random.Range(0.35f, 0.65f);
        moteRect.SetAsLastSibling();
    }

    public void SprayOpposite(Vector2 local, Vector2 drag)
    {
        if (rect == null || drag.sqrMagnitude < 0.0001f)
            return;

        Vector2 away = -drag.normalized;
        EmitAlong(local, Rotate(away, Random.Range(-40f, 40f)));
    }

    void EmitAlong(Vector2 local, Vector2 direction)
    {
        EnsureMotes();
        int slot = -1;
        for (int i = 0; i < Motes; i++)
        {
            if (!motes[i].enabled || age[i] >= life[i])
            {
                slot = i;
                break;
            }
        }

        if (slot < 0)
            return;

        float unit = GamePixel();
        var moteRect = moteRects[slot];
        moteRect.anchoredPosition = local + direction * Random.Range(0f, unit * 2f) + Random.insideUnitCircle * unit;
        float pixels = Random.value < 0.25f ? unit * 2f : unit;
        moteRect.sizeDelta = new Vector2(pixels, pixels);
        motes[slot].color = Color.white;
        motes[slot].enabled = true;
        velocity[slot] = direction * Random.Range(unit * 10f, unit * 22f);
        age[slot] = 0f;
        life[slot] = Random.Range(0.3f, 0.55f);
        moteRect.SetAsLastSibling();
    }

    float GamePixel()
    {
        var cam = Camera.main;
        float ortho = cam != null && cam.orthographic ? cam.orthographicSize : 1.2f;
        float screen = Screen.height / (ortho * 2f) / PixelsPerUnit;
        var canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        if (scale < 0.01f)
            scale = 1f;
        return Mathf.Max(1f, screen / scale);
    }

    static Vector2 Rotate(Vector2 direction, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    static Vector2 Edge(Vector2 origin, Vector2 direction, Rect area)
    {
        float best = float.PositiveInfinity;
        if (Mathf.Abs(direction.x) > 0.001f)
        {
            float left = (area.xMin - origin.x) / direction.x;
            float right = (area.xMax - origin.x) / direction.x;
            if (left > 0f)
                best = Mathf.Min(best, left);
            if (right > 0f)
                best = Mathf.Min(best, right);
        }

        if (Mathf.Abs(direction.y) > 0.001f)
        {
            float bottom = (area.yMin - origin.y) / direction.y;
            float top = (area.yMax - origin.y) / direction.y;
            if (bottom > 0f)
                best = Mathf.Min(best, bottom);
            if (top > 0f)
                best = Mathf.Min(best, top);
        }

        if (float.IsPositiveInfinity(best))
            return origin;

        return origin + direction * best;
    }

    void TickMotes()
    {
        if (motes == null)
            return;

        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < Motes; i++)
        {
            if (!motes[i].enabled)
                continue;

            age[i] += dt;
            float u = life[i] <= 0.001f ? 1f : age[i] / life[i];
            if (u >= 1f)
            {
                motes[i].enabled = false;
                continue;
            }

            moteRects[i].anchoredPosition += velocity[i] * dt;
            motes[i].color = new Color(1f, 1f, 1f, 1f - u * u);
        }
    }

    void EnsureMotes()
    {
        if (motes != null)
            return;

        motes = new Image[Motes];
        moteRects = new RectTransform[Motes];
        velocity = new Vector2[Motes];
        age = new float[Motes];
        life = new float[Motes];
        for (int i = 0; i < Motes; i++)
        {
            var obj = new GameObject("HoverMote", typeof(RectTransform));
            obj.transform.SetParent(transform, false);
            var moteRect = obj.GetComponent<RectTransform>();
            moteRect.anchorMin = rect.pivot;
            moteRect.anchorMax = rect.pivot;
            moteRect.sizeDelta = new Vector2(1f, 1f);
            var image = obj.AddComponent<Image>();
            image.sprite = Pixel();
            image.raycastTarget = false;
            image.enabled = false;
            motes[i] = image;
            moteRects[i] = moteRect;
            life[i] = 1f;
        }
    }

    static Sprite Pixel()
    {
        if (pixel != null)
            return pixel;

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        pixel = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        return pixel;
    }

    bool Live()
    {
        return button == null || button.interactable;
    }
}
