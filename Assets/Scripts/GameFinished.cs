using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level 3's last door cuts to black, then opens on a separate celebration stage.
/// </summary>
public class GameFinished : MonoBehaviour
{
    const float Pixel = 1f / 80f;
    const float Cell = 8f * Pixel;
    const float StageY = 40f;
    const float GroundCenter = -50f * Pixel;
    const float ActorY = -43f * Pixel;
    const float CameraSize = 0.7f;
    const float HoldBlack = 1.65f;
    const float OpenBlack = 0.85f;
    const float TitleDelay = 2.3f;
    const float TitleFade = 1.8f;
    const float ButtonFade = 0.7f;

    static readonly Color32[] Colors =
    {
        new Color32(255, 0, 77, 255),
        new Color32(255, 163, 0, 255),
        new Color32(255, 236, 39, 255),
        new Color32(0, 228, 54, 255),
        new Color32(41, 173, 255, 255),
        new Color32(255, 119, 168, 255),
        new Color32(255, 241, 232, 255),
    };

    public static bool Ending { get; private set; }

    static PlayerWalk waiting;
    PlayerWalk player;
    Transform stage;
    Transform actor;
    SpriteRenderer actorRenderer;
    Sprite idle;
    Sprite[] steps;
    Transform enemy;
    SpriteRenderer enemyRenderer;
    Camera cam;
    Image black;
    CanvasGroup titleGroup;
    CanvasGroup buttonGroup;
    SpriteRenderer[] motes;
    Vector2[] velocity;
    float[] age;
    float[] life;
    float[] drift;
    float startedAt;
    float revealAt = -1f;
    bool stageBuilt;
    float actorX = -0.42f;
    float actorVx;
    float actorAir;
    float actorTime;
    float actorHeight;
    float actorRest;
    int spinSign = 1;
    bool airborne;
    int frame;
    float frameTimer;
    float enemyVy;
    int enemyDir = 1;
    bool enemyAir;
    float enemyNext = 1.1f;
    bool showered;
    static Sprite pixel;
    static Dictionary<string, Sprite> tiles;

    public static void Show(PlayerWalk player)
    {
        if (Ending || player == null)
            return;

        Ending = true;
        waiting = player;
        var go = new GameObject("GameFinished");
        go.AddComponent<GameFinished>();
    }

    void Awake()
    {
        player = waiting;
        waiting = null;
        startedAt = Time.unscaledTime;
        GameMusic.Cut();
        if (player == null)
            return;

        idle = player.FinaleIdle;
        steps = player.FinaleSteps;
        if (player.FinaleIdle == null)
        {
            var shown = player.GetComponentInChildren<SpriteRenderer>();
            if (shown != null)
                idle = shown.sprite;
        }

        cam = Camera.main;
        BuildBlack();
        BuildTitle();
        BuildScraps();
        BuildStage();
        FrameCamera();
    }

    void OnDestroy()
    {
        Ending = false;
    }

    void Update()
    {
        float now = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        TickBlack(now);
        if (stageBuilt && revealAt >= 0f)
        {
            TickActor(dt);
            TickEnemy(dt);
            if (!showered)
            {
                showered = true;
                DropFromTop(42);
            }
        }

        TickScraps(dt);
        TickTitle(now);
    }

    void LateUpdate()
    {
        FrameCamera();
    }

    void TickBlack(float now)
    {
        if (black == null)
            return;

        float elapsed = now - startedAt;
        float alpha = 1f;
        if (elapsed > HoldBlack)
        {
            if (revealAt < 0f)
            {
                revealAt = now;
                GameSfx.Celebrate();
            }
            float u = Mathf.Clamp01((elapsed - HoldBlack) / OpenBlack);
            u = u * u * (3f - 2f * u);
            alpha = 1f - u;
        }

        var color = black.color;
        color.a = alpha;
        black.color = color;
        black.raycastTarget = alpha > 0.05f;
    }

    void TickActor(float dt)
    {
        if (actor == null)
            return;

        if (!airborne)
        {
            actorRest -= dt;
            actor.localRotation = Quaternion.identity;
            if (idle != null)
                actorRenderer.sprite = idle;
            if (actorRest > 0f)
                return;

            LaunchActor();
        }

        actorTime += dt;
        float u = actorAir <= 0.01f ? 1f : Mathf.Clamp01(actorTime / actorAir);
        float lift = 4f * actorHeight * u * (1f - u);
        actorX = Mathf.Clamp(actorX + actorVx * dt, -ViewSide(), ViewSide());
        actor.localPosition = new Vector3(actorX, ActorY + lift, 0f);
        actorRenderer.flipX = actorVx < 0f;
        int quarter = Mathf.Min(3, Mathf.FloorToInt(u * 4f));
        actor.localRotation = Quaternion.Euler(0f, 0f, spinSign * quarter * 90f);
        if (steps != null && steps.Length > 0)
        {
            frameTimer += dt;
            if (frameTimer > 0.08f)
            {
                frameTimer = 0f;
                frame = (frame + 1) % steps.Length;
                if (steps[frame] != null)
                    actorRenderer.sprite = steps[frame];
            }
        }

        if (u < 1f)
            return;

        airborne = false;
        actor.localRotation = Quaternion.identity;
        actor.localPosition = new Vector3(actorX, ActorY, 0f);
        actorRest = Random.Range(0.55f, 1.05f);
        if (idle != null)
            actorRenderer.sprite = idle;
        GameSfx.Land();
    }

    void LaunchActor()
    {
        float span = ViewSide();
        float step = Random.Range(0.07f, 0.16f);
        float dest = Mathf.Clamp(actorX + (Random.value < 0.5f ? -step : step), -span, span);
        if (Mathf.Abs(dest - actorX) < 0.05f)
            dest = Mathf.Clamp(actorX + (actorX < 0f ? 0.1f : -0.1f), -span, span);

        float distance = dest - actorX;
        actorAir = Mathf.Clamp(Mathf.Abs(distance) / 0.7f, 0.34f, 0.5f);
        actorHeight = Random.Range(0.1f, 0.18f);
        actorVx = distance / actorAir;
        actorTime = 0f;
        airborne = true;
        spinSign = -spinSign;
        GameSfx.Jump();
        Burst(actor.position, Random.Range(8, 14), true);
    }

    void TickEnemy(float dt)
    {
        if (enemy == null)
            return;

        enemyNext -= dt;
        var pos = enemy.localPosition;
        if (!enemyAir && enemyNext <= 0f)
        {
            enemyAir = true;
            enemyVy = 1.05f;
            enemyDir = Random.value < 0.5f ? -1 : 1;
            enemyNext = Random.Range(1.6f, 2.6f);
            Burst(enemy.position, Random.Range(18, 28), true);
            if (enemyRenderer != null)
                enemyRenderer.flipX = enemyDir < 0;
        }

        if (enemyAir)
        {
            enemyVy -= 9.81f * 0.9f * dt;
            pos.y += enemyVy * dt;
            pos.x = Mathf.Clamp(pos.x + enemyDir * 0.12f * dt, -ViewSide(), ViewSide());
            if (pos.y <= ActorY)
            {
                pos.y = ActorY;
                enemyAir = false;
                enemyVy = 0f;
            }
        }
        else
        {
            pos.y = ActorY;
        }

        enemy.localPosition = pos;
    }

    void BuildStage()
    {
        stage = new GameObject("EndStage").transform;
        stage.position = new Vector3(0f, StageY, 0f);
        var grass = Tile("tilemap_packed_34");
        var stone = Tile("tilemap_packed_2");
        if (grass == null || stone == null)
            return;

        for (int i = -32; i <= 32; i++)
        {
            float x = i * Cell;
            Place(stone, x, GroundCenter - Cell, 0);
            Place(grass, x, GroundCenter, 0);
        }

        Tree(Tile("tilemap_packed_46"), Tile("tilemap_packed_48"), -1.75f, 3);
        Tree(Tile("tilemap_packed_61"), Tile("tilemap_packed_55"), 1.65f, 2);
        Place(Tile("tilemap_packed_80"), -0.95f, GroundCenter + Cell, 2);
        Place(Tile("tilemap_packed_88"), -0.35f, GroundCenter + Cell, 2);
        Place(Tile("tilemap_packed_83"), 0.15f, GroundCenter + Cell, 2);
        Place(Tile("tilemap_packed_65"), 1.15f, GroundCenter + Cell, 2);
        Place(Tile("tilemap_packed_66"), -1.25f, GroundCenter + Cell, 2);
        Place(Tile("tilemap_packed_81"), -0.7f, 0.95f, -2);
        Place(Tile("tilemap_packed_81"), 1.15f, 1.08f, -2);

        var actorObject = new GameObject("EndActor");
        actorObject.transform.SetParent(stage, false);
        actor = actorObject.transform;
        actor.localPosition = new Vector3(actorX, ActorY, 0f);
        actorRenderer = actorObject.AddComponent<SpriteRenderer>();
        actorRenderer.sprite = idle;
        actorRenderer.sortingOrder = 10;

        var living = FindAnyObjectByType<GroundEnemy>();
        if (living != null)
        {
            var copy = Instantiate(living, stage);
            copy.enabled = false;
            enemy = copy.transform;
            enemy.localPosition = new Vector3(0.4f, ActorY, 0f);
            enemyRenderer = copy.GetComponent<SpriteRenderer>();
            if (enemyRenderer != null)
                enemyRenderer.sortingOrder = 9;
            var body = copy.GetComponent<Rigidbody2D>();
            if (body != null)
                body.simulated = false;
            var hits = copy.GetComponents<Collider2D>();
            for (int i = 0; i < hits.Length; i++)
                hits[i].enabled = false;
        }

        stageBuilt = true;
        actorRest = 0.15f;
    }

    void Tree(Sprite trunk, Sprite crown, float x, int height)
    {
        if (trunk == null)
            return;

        for (int i = 1; i <= height; i++)
            Place(trunk, x, GroundCenter + i * Cell, 2);
        if (crown != null)
            Place(crown, x, GroundCenter + (height + 1) * Cell, 3);
    }

    void Place(Sprite sprite, float x, float y, int order)
    {
        if (sprite == null || stage == null)
            return;

        var tile = new GameObject("Decor");
        tile.transform.SetParent(stage, false);
        float snappedX = Mathf.Round(x / Pixel) * Pixel;
        float snappedY = Mathf.Round(y / Pixel) * Pixel;
        tile.transform.localPosition = new Vector3(snappedX, snappedY, 0f);
        var renderer = tile.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
    }

    float ViewSide()
    {
        if (cam == null)
            cam = Camera.main;
        if (cam == null)
            return 0.9f;

        float half = cam.orthographicSize * Mathf.Max(cam.aspect, 1f);
        return Mathf.Max(0.35f, half - 0.22f);
    }

    void FrameCamera()
    {
        if (cam == null)
            cam = Camera.main;
        if (cam == null)
            return;

        cam.orthographic = true;
        int texels = Screen.height > 1 ? Mathf.Max(1, Mathf.RoundToInt(Screen.height / (160f * CameraSize))) : 8;
        cam.orthographicSize = Screen.height > 1 ? Screen.height / (160f * texels) : CameraSize;
        cam.backgroundColor = new Color(1f, 0.7960785f, 0.6745098f, 1f);
        var position = new Vector3(0f, StageY - 18f * Pixel, -10f);
        if (Screen.height > 1)
        {
            float step = cam.orthographicSize * 2f / Screen.height;
            position.x = Mathf.Round(position.x / step) * step;
            position.y = Mathf.Round(position.y / step) * step;
        }

        cam.transform.position = position;
    }

    void BuildBlack()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var cover = new GameObject("Black", typeof(RectTransform));
        cover.transform.SetParent(transform, false);
        var rect = cover.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        black = cover.AddComponent<Image>();
        black.sprite = PixelSprite();
        black.color = Color.black;
        black.raycastTarget = true;
    }

    void BuildTitle()
    {
        var canvasObject = new GameObject("EndWords");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 420;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        var font = Resources.Load<Font>("VCR_OSD_MONO");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        const string line = "The end";
        const int size = 210;
        font.RequestCharactersInTexture(line, size, FontStyle.Normal);
        if (font.material != null && font.material.mainTexture != null)
            font.material.mainTexture.filterMode = FilterMode.Point;

        var titleObject = new GameObject("TheEnd", typeof(RectTransform));
        titleObject.transform.SetParent(canvasObject.transform, false);
        var titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, 210f);
        titleRect.sizeDelta = new Vector2(1700f, 320f);
        titleGroup = titleObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        titleGroup.interactable = false;
        titleGroup.blocksRaycasts = false;

        var text = titleObject.AddComponent<Text>();
        text.font = font;
        text.text = line;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        var buttonObject = new GameObject("MainMenu", typeof(RectTransform));
        buttonObject.transform.SetParent(canvasObject.transform, false);
        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0f, 1f);
        buttonRect.anchorMax = new Vector2(0f, 1f);
        buttonRect.pivot = new Vector2(0f, 1f);
        buttonRect.anchoredPosition = new Vector2(20f, -20f);
        buttonRect.sizeDelta = new Vector2(56f, 56f);
        buttonGroup = buttonObject.AddComponent<CanvasGroup>();
        buttonGroup.alpha = 0f;
        buttonGroup.interactable = false;
        buttonGroup.blocksRaycasts = false;

        var image = buttonObject.AddComponent<Image>();
        image.sprite = PauseMenu.HomeIcon;
        image.preserveAspect = true;
        image.color = Color.white;
        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(GoHome);
        GameSfx.Bind(button);
    }

    void TickTitle(float now)
    {
        if (revealAt < 0f || titleGroup == null)
            return;

        float elapsed = now - revealAt;
        float title = Mathf.Clamp01((elapsed - TitleDelay) / TitleFade);
        title = title * title * (3f - 2f * title);
        titleGroup.alpha = title;
        if (title < 1f || buttonGroup == null)
            return;

        float button = Mathf.Clamp01((elapsed - TitleDelay - TitleFade) / ButtonFade);
        button = button * button * (3f - 2f * button);
        buttonGroup.alpha = button;
        buttonGroup.interactable = button > 0.85f;
        buttonGroup.blocksRaycasts = button > 0.85f;
    }

    void GoHome()
    {
        Time.timeScale = 1f;
        GameSfx.StopCheer();
        SceneManager.LoadScene("Main_Menu");
    }

    void BuildScraps()
    {
        const int count = 160;
        motes = new SpriteRenderer[count];
        velocity = new Vector2[count];
        age = new float[count];
        life = new float[count];
        drift = new float[count];
        var dot = PixelSprite();
        var root = new GameObject("Confetti").transform;
        for (int i = 0; i < count; i++)
        {
            var mote = new GameObject("Scrap");
            mote.transform.SetParent(root, false);
            var renderer = mote.AddComponent<SpriteRenderer>();
            renderer.sprite = dot;
            renderer.sortingOrder = i % 2 == 0 ? 16 : 6;
            renderer.enabled = false;
            motes[i] = renderer;
            life[i] = 0.001f;
            age[i] = 1f;
        }
    }

    void DropFromTop(int count)
    {
        if (cam == null)
            return;

        float half = cam.orthographicSize * Mathf.Max(cam.aspect, 1f);
        float top = cam.transform.position.y + cam.orthographicSize + 0.04f;
        for (int n = 0; n < count; n++)
        {
            float x = cam.transform.position.x + Random.Range(-half, half);
            float fall = Random.Range(0.08f, 0.55f);
            float drop = Random.Range(-0.22f, -0.02f) - fall * 0.35f;
            Emit(new Vector3(x, top, 0f), new Vector2(Random.Range(-0.06f, 0.06f), drop), Random.Range(5.5f, 8f), fall);
        }
    }

    void Burst(Vector3 origin, int count, bool hard)
    {
        for (int n = 0; n < count; n++)
        {
            var direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.01f)
                direction = Vector2.up;
            direction.Normalize();
            if (direction.y < 0.1f)
                direction.y = Mathf.Abs(direction.y) + 0.25f;
            direction.Normalize();
            float speed = hard ? Random.Range(0.9f, 2.1f) : Random.Range(0.45f, 1.1f);
            Emit(origin, direction * speed, Random.Range(0.7f, 1.3f), 1.15f);
        }
    }

    void Emit(Vector3 origin, Vector2 push, float duration, float fall)
    {
        int slot = FreeMote();
        velocity[slot] = push;
        drift[slot] = fall;
        age[slot] = 0f;
        life[slot] = duration;
        var renderer = motes[slot];
        renderer.enabled = true;
        renderer.color = Colors[Random.Range(0, Colors.Length)];
        float size = Random.value < 0.22f ? 2f : 1f;
        renderer.transform.localScale = new Vector3(size, size, 1f);
        renderer.transform.position = origin;
        renderer.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0, 4) * 90f);
    }

    int FreeMote()
    {
        int oldest = 0;
        float done = -1f;
        for (int i = 0; i < motes.Length; i++)
        {
            if (!motes[i].enabled || age[i] >= life[i])
                return i;

            float spent = age[i] / life[i];
            if (spent > done)
            {
                done = spent;
                oldest = i;
            }
        }

        return oldest;
    }

    void TickScraps(float dt)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            if (!motes[i].enabled)
                continue;

            age[i] += dt;
            if (age[i] >= life[i])
            {
                motes[i].enabled = false;
                continue;
            }

            velocity[i].y -= drift[i] * dt;
            var position = (Vector2)motes[i].transform.position + velocity[i] * dt;
            motes[i].transform.position = new Vector3(position.x, position.y, 0f);
            var color = motes[i].color;
            color.a = Mathf.Clamp01((life[i] - age[i]) / 0.35f);
            motes[i].color = color;
        }
    }

    static Sprite Tile(string name)
    {
        if (tiles == null)
        {
            tiles = new Dictionary<string, Sprite>();
            var loaded = Resources.FindObjectsOfTypeAll<Sprite>();
            for (int i = 0; i < loaded.Length; i++)
            {
                var sprite = loaded[i];
                if (sprite != null && !tiles.ContainsKey(sprite.name))
                    tiles.Add(sprite.name, sprite);
            }
        }

        tiles.TryGetValue(name, out var found);
        return found;
    }

    static Sprite PixelSprite()
    {
        if (pixel != null)
            return pixel;

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        texture.filterMode = FilterMode.Point;
        pixel = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 80f);
        return pixel;
    }
}
