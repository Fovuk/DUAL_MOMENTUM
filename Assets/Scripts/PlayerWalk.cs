using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Moves the red character left and right and swaps its walk frames.
/// </summary>
public class PlayerWalk : MonoBehaviour
{
    public static event System.Action Jumped;

    [SerializeField] float moveSpeed = 0.4f;
    [SerializeField] bool useMomentum;
    [SerializeField] float momentumAcceleration = 1.8f;
    [SerializeField] float momentumBrake = 2.2f;
    [SerializeField] float momentumReverse = 1.5f;
    [SerializeField] float jumpSpeed = 1.55f;
    [SerializeField] float coyoteTime = 0.12f;
    [SerializeField] float riseGravityScale = 0.35f;
    [SerializeField] float fallGravityScale = 0.9f;
    [SerializeField] float frameTime = 0.12f;
    [SerializeField] bool frameCameraOnPlay = true;
    [SerializeField] float playCameraSize = 0.8f;
    [SerializeField] SpriteRenderer animatedRenderer;
    [SerializeField] Sprite idleSprite;
    [SerializeField] Sprite[] walkSprites;
    [SerializeField] Sprite landingSprite;
    [SerializeField] float quickDropSpeed = 3.2f;
    [SerializeField] float quickDropGravity = 2.6f;

    const float GroundCheckDistance = 0.02f;
    const float JumpBufferTime = 0.1f;
    const float WalkStartDelay = 0.08f;
    const float LandingPoseTime = 0.16f;
    const float SeamWeld = 0.012f;
    const float MaxStepHeight = 0.02f;

    SpriteRenderer[] renderers;
    Rigidbody2D body;
    BoxCollider2D box;
    PhysicsMaterial2D slideMaterial;
    ContactFilter2D groundFilter;
    readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
    float frameTimer;
    float jumpBufferUntil;
    float coyoteUntil;
    bool jumpUsed;
    int frameIndex;
    int stepFrame;
    float moveInput;
    float groundedTime;
    bool jumpHeld;
    bool wasAirborne;
    Vector3 spawnPosition;
    KillZone killZone;
    bool facingLeft;
    bool wasMoving;
    bool finished;
    bool quickDropping;
    bool leftGround;
    bool heavyLand;
    bool waitForJumpRelease;
    float landingUntil;
    int settleFrames;
    MomentumTrail speedTrail;
    SpeedWind speedWind;
    WalkDust walkDust;
    float turnCarry;
    float cameraZoomVelocity;
    float cameraLook;
    float cameraLookVelocity;

    public float HorizontalSpeed => body == null ? 0f : Mathf.Abs(body.linearVelocity.x);

    public float MomentumAmount
    {
        get
        {
            if (!useMomentum)
                return 0f;
            return Mathf.Clamp01(HorizontalSpeed / 1.6f);
        }
    }

    void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        if (animatedRenderer == null)
            animatedRenderer = GetComponent<SpriteRenderer>();
        SeparateVisualFromBody();

        if (Physics2D.defaultContactOffset > 0.002f)
            Physics2D.defaultContactOffset = 0.001f;

        EnsureBody();
        groundFilter = new ContactFilter2D();
        groundFilter.useTriggers = false;
        groundFilter.useLayerMask = false;
    }

    void Start()
    {
        string scene = gameObject.scene.name;
        if (scene == "Level_02" || scene == "Level_03")
            useMomentum = true;
        if (useMomentum)
        {
            speedTrail = MomentumTrail.Attach(this, animatedRenderer);
            speedWind = SpeedWind.Attach(this);
        }

        walkDust = WalkDust.Attach(this);

        spawnPosition = transform.position;
        EnsureTilemapColliders();
        bool fromAbove = restartFromAbove;
        restartFromAbove = false;
        if (!fromAbove && SpawnDoor.TryArrival(gameObject.scene, spawnPosition, FeetLift(), out var arrival))
            PlaceAt(arrival, snapToGround: true);
        KillZone.PlaceBelowLevel(gameObject.scene);
        killZone = FindKillZone();

        if (!frameCameraOnPlay)
            return;

        var cam = Camera.main;
        if (cam == null)
            return;

        if (hasCameraHandoff)
        {
            cam.transform.position = new Vector3(cameraHandoff.x, cameraHandoff.y, cam.transform.position.z);
            hasCameraHandoff = false;
        }

        if (cam.orthographic && cam.orthographicSize > 2f)
            cam.orthographicSize = playCameraSize;
    }

    void Update()
    {
        if (PauseMenu.IsPaused || LevelTutorial.Blocking)
        {
            GameSfx.SetFalling(false);
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame && !GameFinished.Ending)
        {
            RestartLevel();
            return;
        }

        if (finished)
            return;

        moveInput = ReadHorizontal();
        jumpHeld = keyboard != null && keyboard.wKey.isPressed;
        if (waitForJumpRelease)
        {
            if (!jumpHeld)
                waitForJumpRelease = false;
            jumpHeld = false;
        }
        else if (keyboard != null && keyboard.wKey.wasPressedThisFrame)
        {
            bool placedOnTop = false;
            if (DualPhaseController.AlternatingEnabled && DualPhaseController.Current != null)
            {
                bool rising = IsGrounded() || Time.time <= coyoteUntil || (body != null && body.linearVelocity.y > 0.02f);
                placedOnTop = DualPhaseController.Current.Swap(rising);
            }

            if (placedOnTop)
            {
                waitForJumpRelease = true;
                jumpHeld = false;
                jumpBufferUntil = 0f;
                coyoteUntil = 0f;
                jumpUsed = true;
            }
            else if (IsGrounded() || Time.time <= coyoteUntil)
            {
                jumpBufferUntil = Time.time + JumpBufferTime;
            }
        }

        if (keyboard != null && keyboard.sKey.wasPressedThisFrame && !IsGrounded() && !quickDropping)
        {
            quickDropping = true;
            GameSfx.QuickDrop();
        }

        if (useMomentum && body != null && Mathf.Abs(body.linearVelocity.x) > 0.12f)
            facingLeft = body.linearVelocity.x < 0f;
        else if (moveInput < 0f)
            facingLeft = true;
        else if (moveInput > 0f)
            facingLeft = false;

        for (int i = 0; i < renderers.Length; i++)
            renderers[i].flipX = facingLeft;

        bool grounded = IsGrounded();
        if (!grounded)
        {
            groundedTime = 0f;
            wasAirborne = true;
        }
        else
        {
            groundedTime += Time.deltaTime;
            if (groundedTime >= WalkStartDelay)
                wasAirborne = false;
        }

        if (Time.time < landingUntil)
        {
            wasMoving = false;
            if (landingSprite != null && animatedRenderer != null)
            {
                animatedRenderer.sprite = landingSprite;
                animatedRenderer.transform.localPosition = new Vector3(0f, -LandingDrop(), 0f);
            }
            return;
        }

        if (animatedRenderer != null)
            animatedRenderer.transform.localPosition = Vector3.zero;

        bool sliding = useMomentum && grounded && body != null && Mathf.Abs(body.linearVelocity.x) > 0.12f;
        bool walking = grounded && !wasAirborne && (Mathf.Abs(moveInput) > 0.01f || sliding);
        Animate(walking);
    }

    void FixedUpdate()
    {
        if (body == null || PauseMenu.IsPaused || LevelTutorial.Blocking)
            return;

        if (finished)
        {
            body.linearVelocity = Vector2.zero;
            body.gravityScale = 0f;
            return;
        }

        bool grounded = IsGrounded();
        if (settleFrames > 0)
        {
            settleFrames--;
            var settled = body.linearVelocity;
            settled.y = Mathf.Min(settled.y, 0f);
            body.linearVelocity = settled;
            jumpBufferUntil = 0f;
            jumpHeld = false;
        }

        // A ceiling that cancels the lift must not spend the jump.
        if (jumpUsed && grounded && body.linearVelocity.y <= 0.05f)
            jumpUsed = false;

        if (grounded && !jumpUsed)
            coyoteUntil = Time.time + coyoteTime;
        if (!grounded)
            jumpUsed = false;

        if (jumpHeld && !jumpUsed)
            jumpBufferUntil = Time.time + JumpBufferTime;

        var velocity = body.linearVelocity;
        ApplyRunSpeed(ref velocity, grounded);
        bool jumped = false;
        if (Time.time <= jumpBufferUntil && Time.time <= coyoteUntil)
        {
            velocity.y = jumpSpeed;
            jumpBufferUntil = 0f;
            coyoteUntil = 0f;
            jumpUsed = true;
            jumped = true;
        }

        if (quickDropping && grounded)
        {
            quickDropping = false;
            heavyLand = true;
            landingUntil = Time.time + LandingPoseTime;
            velocity.y = Mathf.Min(velocity.y, 0f);
        }

        if (quickDropping)
        {
            velocity.y = Mathf.Min(velocity.y, -quickDropSpeed);
            body.gravityScale = quickDropGravity;
        }
        else
        {
            // Slow climb, then a quicker drop once the jump is near its peak.
            body.gravityScale = velocity.y > 0.45f ? riseGravityScale : fallGravityScale;
        }

        body.linearVelocity = velocity;
        bool falling = !grounded && !quickDropping && velocity.y < -0.05f;
        GameSfx.SetFalling(falling);
        if (grounded && leftGround)
        {
            leftGround = false;
            if (heavyLand)
                GameSfx.LandHeavy();
            else
                GameSfx.Land();
            walkDust?.Land(heavyLand);
            heavyLand = false;
        }
        else if (!grounded)
        {
            leftGround = true;
        }

        if (jumped)
        {
            GameSfx.Jump();
            Jumped?.Invoke();
        }
        TryStepOverSeam();

        if (Doorway.Contains(body.position))
        {
            FinishLevel();
            return;
        }

        if (killZone != null && body.position.y <= killZone.Top && spawnPosition.y > killZone.Top)
            Respawn();
    }

    static readonly string[] LevelOrder = { "Level_01", "Level_02", "Level_03" };
    static bool restartFromAbove;
    static bool hasCameraHandoff;
    static Vector3 cameraHandoff;

    bool restartGlide;
    Vector3 glideFrom;
    Vector3 glideTo;
    float glideT;
    float glideDuration;
    GameObject restartGhost;
    bool ghostFading;

    public void FinishLevel()
    {
        if (finished)
            return;

        finished = true;
        leftGround = false;
        heavyLand = false;
        GameSfx.SetFalling(false);
        moveInput = 0f;
        jumpHeld = false;
        jumpBufferUntil = 0f;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.gravityScale = 0f;
        }

        string next = NextLevel(gameObject.scene.name);
        if (next != null)
        {
            GameSfx.EnterDoor();
            GameMusic.Lower();
            LevelFade.Load(next);
            return;
        }

        if (gameObject.scene.name == "Level_03")
        {
            HideForFinale();
            GameFinished.Show(this);
        }
    }

    public static bool HasNextLevel(string sceneName)
    {
        return NextLevel(sceneName) != null;
    }

    public static bool HasPreviousLevel(string sceneName)
    {
        return PreviousLevel(sceneName) != null;
    }

    public static void LoadAdjacentLevel(string sceneName, int direction)
    {
        string target = direction < 0 ? PreviousLevel(sceneName) : NextLevel(sceneName);
        if (target != null)
            LevelFade.Load(target);
    }

    static string NextLevel(string sceneName)
    {
        for (int i = 0; i < LevelOrder.Length - 1; i++)
        {
            if (LevelOrder[i] == sceneName)
                return LevelOrder[i + 1];
        }

        return null;
    }

    static string PreviousLevel(string sceneName)
    {
        for (int i = 1; i < LevelOrder.Length; i++)
        {
            if (LevelOrder[i] == sceneName)
                return LevelOrder[i - 1];
        }

        return null;
    }

    public void RestartLevel()
    {
        if (restartGlide)
            return;

        Time.timeScale = 1f;
        finished = true;
        moveInput = 0f;
        jumpHeld = false;
        jumpBufferUntil = 0f;
        turnCarry = 0f;
        speedWind?.Clear();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.gravityScale = 0f;
        }

        var banner = FindAnyObjectByType<GameFinished>();
        if (banner != null)
            Destroy(banner.gameObject);

        var phase = FindAnyObjectByType<DualPhaseController>();
        if (phase != null)
            phase.ResetPhase();
        LevelExit.ResetAll();

        var cam = Camera.main;
        glideFrom = cam != null ? cam.transform.position : transform.position;
        glideTo = new Vector3(spawnPosition.x, spawnPosition.y, glideFrom.z);
        float distance = Vector2.Distance(glideFrom, glideTo);
        if (distance >= 0.04f)
            LeaveVisualBehind();
        HoldAtDrop();

        if (distance < 0.04f)
        {
            ReleaseFall();
            return;
        }

        glideDuration = Mathf.Clamp(distance / 2.8f, 0.32f, 0.8f);
        glideT = 0f;
        restartGlide = true;
    }

    void LeaveVisualBehind()
    {
        if (restartGhost != null)
            Destroy(restartGhost);
        ghostFading = false;

        if (animatedRenderer == null)
            return;

        restartGhost = new GameObject("RestartGhost");
        restartGhost.transform.position = animatedRenderer.transform.position;
        restartGhost.transform.rotation = animatedRenderer.transform.rotation;
        restartGhost.transform.localScale = animatedRenderer.transform.lossyScale;
        var ghostRenderer = restartGhost.AddComponent<SpriteRenderer>();
        ghostRenderer.sprite = animatedRenderer.sprite;
        ghostRenderer.color = animatedRenderer.color;
        ghostRenderer.flipX = animatedRenderer.flipX;
        ghostRenderer.flipY = animatedRenderer.flipY;
        ghostRenderer.sortingLayerID = animatedRenderer.sortingLayerID;
        ghostRenderer.sortingOrder = animatedRenderer.sortingOrder;
        ghostRenderer.sharedMaterial = animatedRenderer.sharedMaterial;
    }

    void HoldAtDrop()
    {
        if (body != null)
        {
            body.interpolation = RigidbodyInterpolation2D.None;
            body.linearVelocity = Vector2.zero;
            body.gravityScale = 0f;
            body.position = spawnPosition;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        transform.position = spawnPosition;
        if (animatedRenderer != null)
        {
            animatedRenderer.transform.localPosition = Vector3.zero;
            if (idleSprite != null)
                animatedRenderer.sprite = idleSprite;
        }

        frameIndex = 0;
        wasMoving = false;
        wasAirborne = true;
        leftGround = false;
        heavyLand = false;
        GameSfx.SetFalling(false);
        groundedTime = 0f;
        quickDropping = false;
        landingUntil = 0f;
        jumpBufferUntil = 0f;
        coyoteUntil = 0f;
        jumpUsed = false;
        jumpHeld = false;
        waitForJumpRelease = true;
        Physics2D.SyncTransforms();
    }

    void ReleaseFall()
    {
        restartGlide = false;
        finished = false;
        jumpHeld = false;
        jumpBufferUntil = 0f;
        waitForJumpRelease = true;
        if (body != null)
        {
            body.gravityScale = fallGravityScale;
            body.linearVelocity = Vector2.zero;
        }
    }

    public void Respawn()
    {
        if (body == null)
            return;

        DeathSound.Play();
        GameMusic.Sink();
        leftGround = false;
        heavyLand = false;
        GameSfx.SetFalling(false);
        body.position = spawnPosition;
        transform.position = spawnPosition;
        body.linearVelocity = Vector2.zero;
        body.gravityScale = fallGravityScale;
        turnCarry = 0f;
        speedTrail?.Clear();
        speedWind?.Clear();
        jumpBufferUntil = 0f;
        coyoteUntil = 0f;
        jumpUsed = false;
        quickDropping = false;
        landingUntil = 0f;
    }

    KillZone FindKillZone()
    {
        var zones = FindObjectsByType<KillZone>(FindObjectsInactive.Include);
        for (int i = 0; i < zones.Length; i++)
        {
            if (zones[i].gameObject.scene == gameObject.scene)
                return zones[i];
        }

        return null;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null)
            return;

        if (GameFinished.Ending)
        {
            Shader.SetGlobalFloat("_SpeedStretch", 0f);
            Shader.SetGlobalFloat("_SpeedSign", 0f);
            return;
        }

        if (restartGlide)
        {
            Shader.SetGlobalFloat("_SpeedStretch", 0f);
            Shader.SetGlobalFloat("_SpeedSign", 0f);
            glideT += Time.unscaledDeltaTime / glideDuration;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(glideT));
            var pos = Vector3.Lerp(glideFrom, glideTo, t);
            cam.transform.position = new Vector3(pos.x, pos.y, glideFrom.z);
            SnapCamera(cam);
            CullGhost(cam);
            if (glideT >= 1f)
            {
                ReleaseFall();
                cam.transform.position = new Vector3(transform.position.x, transform.position.y, glideFrom.z);
                SnapCamera(cam);
            }
            return;
        }

        CullGhost(cam);
        var cameraPosition = cam.transform.position;
        float signed = body != null ? body.linearVelocity.x : 0f;
        float look = 0f;
        if (useMomentum)
        {
            float goal = LookAhead(signed, cam);
            cameraLook = Mathf.SmoothDamp(cameraLook, goal, ref cameraLookVelocity, 0.45f);
            look = cameraLook;
            if (cam.orthographic)
            {
                float zoom = ZoomForSpeed(Mathf.Abs(signed));
                cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, zoom, ref cameraZoomVelocity, 0.55f);
            }
        }

        Shader.SetGlobalFloat("_SpeedStretch", useMomentum ? Mathf.Abs(signed) : 0f);
        Shader.SetGlobalFloat("_SpeedSign", useMomentum && Mathf.Abs(signed) > 0.05f ? Mathf.Sign(signed) : 0f);

        cam.transform.position = new Vector3(transform.position.x + look, transform.position.y, cameraPosition.z);
        SnapCamera(cam);
    }

    static void SnapCamera(Camera cam)
    {
        if (!cam.orthographic || Screen.height < 1)
            return;

        float step = cam.orthographicSize * 2f / Screen.height;
        var position = cam.transform.position;
        position.x = Mathf.Round(position.x / step) * step;
        position.y = Mathf.Round(position.y / step) * step;
        cam.transform.position = position;
    }

    void OnDestroy()
    {
        Shader.SetGlobalFloat("_SpeedStretch", 0f);
        Shader.SetGlobalFloat("_SpeedSign", 0f);
    }

    float LookAhead(float signedSpeed, Camera cam)
    {
        float speed = Mathf.Abs(signedSpeed);
        if (speed < 0.08f)
            return 0f;

        float t = Mathf.Clamp01(speed / 4f);
        float curve = t * t * (3f - 2f * t);
        float halfWidth = cam.orthographic ? cam.orthographicSize * Mathf.Max(cam.aspect, 1f) : 1.4f;
        return Mathf.Sign(signedSpeed) * curve * halfWidth * 0.34f;
    }

    float ZoomForSpeed(float speed)
    {
        float t = Mathf.Clamp01(speed / 4f);
        float curve = t * t * (3f - 2f * t);
        return Mathf.Lerp(playCameraSize, playCameraSize + 1.7f, curve);
    }

    void CullGhost(Camera cam)
    {
        if (restartGhost == null)
            return;

        var ghostRenderer = restartGhost.GetComponent<SpriteRenderer>();
        if (ghostRenderer == null || !OnScreen(cam, ghostRenderer))
        {
            Destroy(restartGhost);
            restartGhost = null;
            ghostFading = false;
            return;
        }

        bool playerVisible = animatedRenderer != null && animatedRenderer.enabled && OnScreen(cam, animatedRenderer);
        if (playerVisible)
            ghostFading = true;

        if (!ghostFading)
            return;

        var color = ghostRenderer.color;
        color.a = Mathf.MoveTowards(color.a, 0f, Time.unscaledDeltaTime / 0.28f);
        ghostRenderer.color = color;
        if (color.a > 0f)
            return;

        Destroy(restartGhost);
        restartGhost = null;
        ghostFading = false;
    }

    static bool OnScreen(Camera cam, SpriteRenderer renderer)
    {
        var bounds = renderer.bounds;
        var min = cam.WorldToViewportPoint(new Vector3(bounds.min.x, bounds.min.y, 0f));
        var max = cam.WorldToViewportPoint(new Vector3(bounds.max.x, bounds.max.y, 0f));
        return max.x >= 0f && min.x <= 1f && max.y >= 0f && min.y <= 1f;
    }

    float ReadHorizontal()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return 0f;

        float value = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            value -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            value += 1f;
        return Mathf.Clamp(value, -1f, 1f);
    }

    void EnsureBody()
    {
        body = GetComponent<Rigidbody2D>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody2D>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = riseGravityScale;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        box = GetComponent<BoxCollider2D>();
        if (box == null)
        {
            box = gameObject.AddComponent<BoxCollider2D>();
            var sprite = animatedRenderer != null ? animatedRenderer.sprite : null;
            float width = sprite != null ? sprite.bounds.size.x * 0.55f : 0.04f;
            float height = sprite != null ? sprite.bounds.size.y * 0.8f : 0.06f;
            box.size = new Vector2(width, height);
            box.offset = new Vector2(0f, -height * 0.05f);
        }

        box.edgeRadius = 0.005f;
        if (slideMaterial == null)
        {
            slideMaterial = new PhysicsMaterial2D("PlayerSlide");
            slideMaterial.friction = 0f;
            slideMaterial.bounciness = 0f;
        }

        box.sharedMaterial = slideMaterial;
    }

    void ApplyRunSpeed(ref Vector2 velocity, bool grounded)
    {
        if (!useMomentum)
        {
            velocity.x = moveInput * moveSpeed;
            return;
        }

        float dt = Time.fixedDeltaTime;
        float current = velocity.x;
        bool pushing = Mathf.Abs(moveInput) > 0.01f;
        if (!pushing)
        {
            turnCarry = 0f;
            if (grounded)
                current = Mathf.MoveTowards(current, 0f, momentumBrake * dt);
        }
        else
        {
            bool opposing = current * moveInput < -0.02f;
            if (opposing)
                turnCarry = Mathf.Max(turnCarry, Mathf.Abs(current));

            bool carrying = turnCarry > 0.2f && (opposing || Mathf.Abs(current) < turnCarry - 0.02f);
            float rate = carrying
                ? (grounded ? momentumReverse : momentumReverse * 0.65f)
                : (grounded ? momentumAcceleration : momentumAcceleration * 0.3f);
            current += moveInput * rate * dt;
            if (!opposing && carrying && Mathf.Abs(current) >= turnCarry - 0.02f)
                turnCarry = 0f;
        }

        velocity.x = current;
    }

    void TryStepOverSeam()
    {
        if (box == null || Mathf.Abs(moveInput) < 0.01f || !IsGrounded())
            return;

        float direction = Mathf.Sign(moveInput);
        var bounds = box.bounds;
        var forward = new Vector2(direction, 0f);
        float distance = 0.015f;
        var lowOrigin = new Vector2(bounds.center.x + direction * (bounds.extents.x + 0.002f), bounds.min.y + 0.006f);
        var lowHit = Physics2D.Raycast(lowOrigin, forward, distance);
        if (lowHit.collider == null || lowHit.normal.y > 0.4f)
            return;

        var highHit = Physics2D.Raycast(lowOrigin + Vector2.up * MaxStepHeight, forward, distance);
        if (highHit.collider != null)
            return;

        body.position += Vector2.up * MaxStepHeight;
    }

    void EnsureTilemapColliders()
    {
        var maps = FindObjectsByType<Tilemap>();
        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            if (map.gameObject.scene != gameObject.scene || ParallaxLayer.IsBackground(map))
                continue;

            var groundBody = map.GetComponent<Rigidbody2D>();
            if (groundBody == null)
                groundBody = map.gameObject.AddComponent<Rigidbody2D>();
            groundBody.bodyType = RigidbodyType2D.Static;

            var tileCollider = map.GetComponent<TilemapCollider2D>();
            if (tileCollider == null)
                tileCollider = map.gameObject.AddComponent<TilemapCollider2D>();

            var composite = map.GetComponent<CompositeCollider2D>();
            if (composite == null)
                composite = map.gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            composite.offsetDistance = SeamWeld;
            composite.vertexDistance = 0.008f;
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            tileCollider.extrusionFactor = SeamWeld;
            tileCollider.ProcessTilemapChanges();
        }

        Doorway.MakePassable(gameObject.scene);
    }

    bool IsGrounded()
    {
        if (box == null)
            return false;

        int count = box.Cast(Vector2.down, groundFilter, groundHits, GroundCheckDistance);
        for (int i = 0; i < count; i++)
        {
            if (groundHits[i].collider != null)
                return true;
        }

        return false;
    }

    void SeparateVisualFromBody()
    {
        if (animatedRenderer == null || animatedRenderer.transform != transform)
            return;

        var visualObject = new GameObject("Visual");
        visualObject.transform.SetParent(transform, false);
        var visual = visualObject.AddComponent<SpriteRenderer>();
        visual.sprite = animatedRenderer.sprite;
        visual.color = animatedRenderer.color;
        visual.sortingOrder = animatedRenderer.sortingOrder;
        visual.sortingLayerID = animatedRenderer.sortingLayerID;
        visual.sharedMaterial = animatedRenderer.sharedMaterial;
        visual.flipX = animatedRenderer.flipX;
        animatedRenderer.enabled = false;
        animatedRenderer = visual;
        renderers = new[] { visual };
    }

    void PlaceAt(Vector3 position, bool snapToGround)
    {
        if (snapToGround)
            position = SnapToGround(position);

        if (body != null)
        {
            body.interpolation = RigidbodyInterpolation2D.None;
            body.linearVelocity = Vector2.zero;
            body.position = position;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        transform.position = position;
        jumpBufferUntil = 0f;
        coyoteUntil = 0f;
        jumpUsed = false;
        jumpHeld = false;
        waitForJumpRelease = true;
        settleFrames = 4;
    }

    Vector3 SnapToGround(Vector3 position)
    {
        if (box == null)
            return position;

        var origin = (Vector2)position + Vector2.up * 0.08f;
        var hits = Physics2D.RaycastAll(origin, Vector2.down, 0.35f);
        float groundY = 0f;
        float nearest = float.PositiveInfinity;
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            var hit = hits[i];
            if (hit.collider == null || hit.collider.isTrigger)
                continue;
            if (hit.collider.attachedRigidbody == body)
                continue;
            if (hit.distance >= nearest)
                continue;

            nearest = hit.distance;
            groundY = hit.point.y;
            found = true;
        }

        if (!found)
            return position;

        float feetOffset = box.offset.y - box.size.y * 0.5f - box.edgeRadius;
        position.y = groundY + 0.004f - feetOffset;
        return position;
    }

    public Sprite FinaleIdle => idleSprite;

    public Sprite[] FinaleSteps => walkSprites;

    public void HideForFinale()
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = false;
        }
    }

    float FeetLift()
    {
        if (box == null)
            return 0.035f;

        return box.size.y * 0.5f - box.offset.y;
    }

    float LandingDrop()
    {
        if (idleSprite == null || landingSprite == null)
            return 0.01f;

        return landingSprite.bounds.min.y - idleSprite.bounds.min.y;
    }

    void Animate(bool moving)
    {
        if (animatedRenderer == null)
            return;

        if (!moving || walkSprites == null || walkSprites.Length == 0)
        {
            frameTimer = 0f;
            frameIndex = 0;
            stepFrame = 0;
            wasMoving = false;
            if (idleSprite != null)
                animatedRenderer.sprite = idleSprite;
            return;
        }

        if (!wasMoving)
        {
            wasMoving = true;
            frameTimer = 0f;
            frameIndex = FindRunFrameIndex();
            ApplyWalkFrame();
            return;
        }

        frameTimer += Time.deltaTime;
        float pace = frameTime;
        if (useMomentum)
            pace = frameTime / Mathf.Lerp(1f, 2.4f, MomentumAmount);
        if (frameTimer < pace)
            return;

        frameTimer = 0f;
        frameIndex = NextRunFrameIndex(frameIndex);
        ApplyWalkFrame();
    }

    int FindRunFrameIndex()
    {
        int fallback = -1;
        for (int i = 0; i < walkSprites.Length; i++)
        {
            if (!IsRunFrame(walkSprites[i]))
                continue;
            if (IsLeadRunFrame(walkSprites[i]))
                return i;
            if (fallback < 0)
                fallback = i;
        }

        return fallback >= 0 ? fallback : 0;
    }

    int NextRunFrameIndex(int current)
    {
        for (int step = 1; step <= walkSprites.Length; step++)
        {
            int index = (current + step) % walkSprites.Length;
            if (IsRunFrame(walkSprites[index]))
                return index;
        }

        return current;
    }

    bool IsRunFrame(Sprite sprite)
    {
        return sprite != null && sprite != idleSprite;
    }

    static bool IsLeadRunFrame(Sprite sprite)
    {
        var name = sprite.name;
        return name.Contains("0092") || name.Contains("_92");
    }

    void ApplyWalkFrame()
    {
        var next = walkSprites[frameIndex];
        if (next != null)
            animatedRenderer.sprite = next;
        stepFrame++;
        if ((stepFrame & 1) == 1)
        {
            GameSfx.Step(MomentumAmount);
            float direction = body != null && Mathf.Abs(body.linearVelocity.x) > 0.02f
                ? Mathf.Sign(body.linearVelocity.x)
                : (facingLeft ? -1f : 1f);
            walkDust?.Step(Mathf.Max(HorizontalSpeed, 0.4f), direction);
        }
    }
}
