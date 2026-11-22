using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

/// <summary>
/// Moves the red character left and right and swaps its walk frames.
/// </summary>
public class PlayerWalk : MonoBehaviour
{
    [SerializeField] float moveSpeed = 0.4f;
    [SerializeField] float jumpSpeed = 2.6f;
    [SerializeField] float gravityScale = 1f;
    [SerializeField] float frameTime = 0.12f;
    [SerializeField] bool frameCameraOnPlay = true;
    [SerializeField] float playCameraSize = 0.8f;
    [SerializeField] SpriteRenderer animatedRenderer;
    [SerializeField] Sprite idleSprite;
    [SerializeField] Sprite[] walkSprites;

    const float GroundCheckDistance = 0.02f;
    const float JumpBufferTime = 0.1f;

    SpriteRenderer[] renderers;
    Rigidbody2D body;
    BoxCollider2D box;
    ContactFilter2D groundFilter;
    readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
    float frameTimer;
    float jumpBufferUntil;
    int frameIndex;
    float moveInput;
    bool facingLeft;
    bool wasMoving;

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
        EnsureTilemapColliders();

        if (!frameCameraOnPlay)
            return;

        var cam = Camera.main;
        if (cam != null && cam.orthographic && cam.orthographicSize > 2f)
            cam.orthographicSize = playCameraSize;
    }

    void Update()
    {
        moveInput = ReadHorizontal();
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.wKey.wasPressedThisFrame)
            jumpBufferUntil = Time.time + JumpBufferTime;

        if (moveInput < 0f)
            facingLeft = true;
        else if (moveInput > 0f)
            facingLeft = false;

        for (int i = 0; i < renderers.Length; i++)
            renderers[i].flipX = facingLeft;

        Animate(Mathf.Abs(moveInput) > 0.01f && IsGrounded());
    }

    void FixedUpdate()
    {
        if (body == null)
            return;

        var velocity = body.linearVelocity;
        velocity.x = moveInput * moveSpeed;
        if (Time.time <= jumpBufferUntil && IsGrounded())
        {
            velocity.y = jumpSpeed;
            jumpBufferUntil = 0f;
        }

        body.linearVelocity = velocity;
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
        body.gravityScale = gravityScale;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        box = GetComponent<BoxCollider2D>();
        if (box != null)
            return;

        box = gameObject.AddComponent<BoxCollider2D>();
        var sprite = animatedRenderer != null ? animatedRenderer.sprite : null;
        float width = sprite != null ? sprite.bounds.size.x * 0.55f : 0.04f;
        float height = sprite != null ? sprite.bounds.size.y * 0.8f : 0.06f;
        box.size = new Vector2(width, height);
        box.offset = new Vector2(0f, -height * 0.05f);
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
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
        }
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
