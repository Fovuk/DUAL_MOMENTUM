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

    const float GroundCheckDistance = 0.02f;
    const float JumpBufferTime = 0.1f;
    const float WalkStartDelay = 0.08f;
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
    float moveInput;
    float groundedTime;
    bool jumpHeld;
    bool wasAirborne;
    Vector3 spawnPosition;
    KillZone killZone;
    bool facingLeft;
    bool wasMoving;
    bool finished;

    void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        if (animatedRenderer == null)
            animatedRenderer = GetComponent<SpriteRenderer>();

        if (Physics2D.defaultContactOffset > 0.002f)
            Physics2D.defaultContactOffset = 0.001f;

        EnsureBody();
        groundFilter = new ContactFilter2D();
        groundFilter.useTriggers = false;
        groundFilter.useLayerMask = false;
    }

    void Start()
    {
        spawnPosition = transform.position;
        EnsureTilemapColliders();
        KillZone.PlaceBelowLevel(gameObject.scene);
        killZone = FindKillZone();

        if (!frameCameraOnPlay)
            return;

        var cam = Camera.main;
        if (cam != null && cam.orthographic && cam.orthographicSize > 2f)
            cam.orthographicSize = playCameraSize;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            RestartLevel();
            return;
        }

        if (finished)
            return;

        moveInput = ReadHorizontal();
        jumpHeld = keyboard != null && keyboard.wKey.isPressed;
        if (jumpHeld && keyboard.wKey.wasPressedThisFrame)
            jumpBufferUntil = Time.time + JumpBufferTime;

        if (moveInput < 0f)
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

        bool walking = Mathf.Abs(moveInput) > 0.01f && grounded && !wasAirborne;
        Animate(walking);
    }

    void FixedUpdate()
    {
        if (body == null)
            return;

        if (finished)
        {
            body.linearVelocity = Vector2.zero;
            body.gravityScale = 0f;
            return;
        }

        bool grounded = IsGrounded();
        if (grounded && !jumpUsed)
            coyoteUntil = Time.time + coyoteTime;
        if (!grounded)
            jumpUsed = false;

        if (jumpHeld && !jumpUsed)
            jumpBufferUntil = Time.time + JumpBufferTime;

        var velocity = body.linearVelocity;
        velocity.x = moveInput * moveSpeed;
        if (Time.time <= jumpBufferUntil && Time.time <= coyoteUntil)
        {
            velocity.y = jumpSpeed;
            jumpBufferUntil = 0f;
            coyoteUntil = 0f;
            jumpUsed = true;
            Jumped?.Invoke();
        }

        // Slow climb, then a quicker drop once the jump is near its peak.
        body.gravityScale = velocity.y > 0.45f ? riseGravityScale : fallGravityScale;
        body.linearVelocity = velocity;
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

    public void FinishLevel()
    {
        if (finished)
            return;

        finished = true;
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
            SceneManager.LoadScene(next);
            return;
        }

        if (gameObject.scene.name == "Level_03")
            GameFinished.Show();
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

    public void RestartLevel()
    {
        var scene = gameObject.scene;
        if (scene.buildIndex >= 0)
            SceneManager.LoadScene(scene.buildIndex);
        else
            SceneManager.LoadScene(scene.name);
    }

    public void Respawn()
    {
        if (body == null)
            return;

        body.position = spawnPosition;
        transform.position = spawnPosition;
        body.linearVelocity = Vector2.zero;
        jumpBufferUntil = 0f;
        coyoteUntil = 0f;
        jumpUsed = false;
    }

    KillZone FindKillZone()
    {
        var zones = FindObjectsByType<KillZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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

        var cameraPosition = cam.transform.position;
        cam.transform.position = new Vector3(transform.position.x, transform.position.y, cameraPosition.z);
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
        var maps = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            if (map.gameObject.scene != gameObject.scene)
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

    void Animate(bool moving)
    {
        if (animatedRenderer == null)
            return;

        if (!moving || walkSprites == null || walkSprites.Length == 0)
        {
            frameTimer = 0f;
            frameIndex = 0;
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
        if (frameTimer < frameTime)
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
    }
}
