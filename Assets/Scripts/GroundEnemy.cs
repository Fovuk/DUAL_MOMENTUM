using UnityEngine;

/// <summary>
/// Black ground enemy. Walks between the A and B markers and sends the player
/// back to the upper spawn on contact.
/// </summary>
public class GroundEnemy : MonoBehaviour
{
    [SerializeField] Transform pointA;
    [SerializeField] Transform pointB;
    [SerializeField] float speed = 0.28f;
    [SerializeField] float frameTime = 0.14f;
    [SerializeField] Sprite[] frames;
    [SerializeField] SpriteRenderer spriteRenderer;

    Vector3 pointAPosition;
    Vector3 pointBPosition;
    bool towardB = true;
    int frame;
    float frameTimer;
    Rigidbody2D body;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        body = GetComponent<Rigidbody2D>();
        pointAPosition = pointA != null ? pointA.position : transform.position + Vector3.left * 0.45f;
        pointBPosition = pointB != null ? pointB.position : transform.position + Vector3.right * 0.45f;
    }

    void FixedUpdate()
    {
        Vector3 target = towardB ? pointBPosition : pointAPosition;
        Vector2 next = Vector2.MoveTowards(body != null ? (Vector2)body.position : (Vector2)transform.position, target, speed * Time.fixedDeltaTime);
        if (body != null)
            body.MovePosition(next);
        else
            transform.position = next;

        float direction = target.x - next.x;
        if (Mathf.Abs(direction) < 0.001f)
            towardB = !towardB;
        else if (spriteRenderer != null)
            spriteRenderer.flipX = direction < 0f;
    }

    void Update()
    {
        Animate();
    }

    void Animate()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        frameTimer += Time.deltaTime;
        if (frameTimer < frameTime)
            return;

        frameTimer = 0f;
        frame = (frame + 1) % frames.Length;
        if (frames[frame] != null)
            spriteRenderer.sprite = frames[frame];
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerWalk>();
        if (player == null)
            return;

        player.Respawn();
    }

    void OnDrawGizmos()
    {
        if (pointA == null || pointB == null)
            return;

        Gizmos.color = new Color(0.1f, 0.1f, 0.12f, 0.9f);
        Gizmos.DrawLine(pointA.position, pointB.position);
        Gizmos.DrawWireSphere(pointA.position, 0.03f);
        Gizmos.DrawWireSphere(pointB.position, 0.03f);
    }
}
