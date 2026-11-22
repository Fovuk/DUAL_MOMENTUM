using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the red character left and right and swaps its walk frames.
/// </summary>
public class PlayerWalk : MonoBehaviour
{
    [SerializeField] float moveSpeed = 0.4f;
    [SerializeField] float frameTime = 0.12f;
    [SerializeField] bool frameCameraOnPlay = true;
    [SerializeField] float playCameraSize = 0.8f;
    [SerializeField] SpriteRenderer animatedRenderer;
    [SerializeField] Sprite idleSprite;
    [SerializeField] Sprite[] walkSprites;

    SpriteRenderer[] renderers;
    float frameTimer;
    int frameIndex;
    bool facingLeft;

    void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        if (animatedRenderer == null)
            animatedRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (!frameCameraOnPlay)
            return;

        var cam = Camera.main;
        if (cam != null && cam.orthographic && cam.orthographicSize > 2f)
            cam.orthographicSize = playCameraSize;
    }

    void Update()
    {
        float input = ReadHorizontal();
        transform.position += new Vector3(input * moveSpeed * Time.deltaTime, 0f, 0f);

        if (input < 0f)
            facingLeft = true;
        else if (input > 0f)
            facingLeft = false;

        for (int i = 0; i < renderers.Length; i++)
            renderers[i].flipX = facingLeft;

        Animate(Mathf.Abs(input) > 0.01f);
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

    void Animate(bool moving)
    {
        if (animatedRenderer == null)
            return;

        if (!moving || walkSprites == null || walkSprites.Length == 0)
        {
            frameTimer = 0f;
            frameIndex = 0;
            if (idleSprite != null)
                animatedRenderer.sprite = idleSprite;
            return;
        }

        frameTimer += Time.deltaTime;
        if (frameTimer < frameTime)
            return;

        frameTimer = 0f;
        frameIndex = (frameIndex + 1) % walkSprites.Length;
        var next = walkSprites[frameIndex];
        if (next != null)
            animatedRenderer.sprite = next;
    }
}
