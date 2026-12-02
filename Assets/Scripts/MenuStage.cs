using UnityEngine;

/// <summary>
/// A short slice of the game that keeps playing behind the main menu.
/// The character walks slowly from side to side and jumps the gap.
/// One ground enemy patrols. Nothing here takes input.
/// </summary>
public class MenuStage : MonoBehaviour
{
    const float Cell = 0.1f;
    const float GroundCenter = -0.62f;
    const float ActorY = -0.53f;
    const float RunSpeed = 0.34f;
    const float JumpSpeed = 1.55f;
    const float RiseGravity = 9.81f * 0.35f;
    const float FallGravity = 9.81f * 0.9f;
    const float Apex = 0.45f;
    const float QuickDropSpeed = 3.2f;
    const float QuickDropGravity = 9.81f * 2.6f;

    [SerializeField] Sprite grass;
    [SerializeField] Sprite stone;
    [SerializeField] Sprite pink;
    [SerializeField] Sprite orange;
    [SerializeField] Sprite cloud;
    [SerializeField] Sprite idle;
    [SerializeField] Sprite runA;
    [SerializeField] Sprite runB;
    [SerializeField] Sprite landing;
    [SerializeField] GroundEnemy enemyPrefab;

    Transform stage;
    SpriteRenderer runner;
    Transform runnerTransform;
    Transform enemy;
    Transform[] clouds;
    Vector3[] cloudHomes;
    float frameTimer;
    int frame;
    float jumpVy;
    float jumpVx;
    bool slam;
    bool dropping;
    int direction = 1;
    float cursor = -1.45f;
    float landUntil;
    enum Beat { Run, Jump, Fall, Turn }
    Beat beat = Beat.Run;
    float turnUntil;

    public void Play()
    {
        var cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 1.2f;
            cam.transform.position = new Vector3(0f, 0.08f, -10f);
            cam.backgroundColor = new Color(1f, 0.7960785f, 0.6745098f, 0f);
        }

        if (grass == null || stone == null)
            return;

        stage = new GameObject("MenuStage").transform;
        BuildGround();
        BuildPlatform(pink != null ? pink : grass, -1.35f, -0.22f, 6);
        BuildPlatform(orange != null ? orange : grass, 0.85f, -0.02f, 5);
        BuildClouds();
        BuildRunner();
        BuildEnemy();
    }

    void BuildGround()
    {
        for (float x = -2.4f; x <= 2.4f; x += Cell)
        {
            bool gap = x > -0.06f && x < 0.36f;
            if (gap)
                continue;

            Place(stone, x, GroundCenter - Cell, 0);
            Place(grass, x, GroundCenter, 0);
        }
    }

    void BuildPlatform(Sprite top, float x, float y, int width)
    {
        for (int i = 0; i < width; i++)
        {
            Place(stone, x + i * Cell, y - Cell, 1);
            Place(top, x + i * Cell, y, 1);
        }
    }

    void BuildClouds()
    {
        if (cloud == null)
            return;

        clouds = new Transform[2];
        cloudHomes = new Vector3[2];
        clouds[0] = Place(cloud, -0.55f, 0.92f, -3).transform;
        clouds[1] = Place(cloud, 1.25f, 1.08f, -3).transform;
        cloudHomes[0] = clouds[0].position;
        cloudHomes[1] = clouds[1].position;
    }

    void BuildRunner()
    {
        var actor = new GameObject("MenuRunner");
        actor.transform.SetParent(stage, false);
        actor.transform.position = new Vector3(cursor, ActorY, 0f);
        runnerTransform = actor.transform;
        runner = actor.AddComponent<SpriteRenderer>();
        runner.sprite = idle != null ? idle : runA;
        runner.sortingOrder = 10;
    }

    void BuildEnemy()
    {
        if (enemyPrefab == null)
            return;

        var spawned = Instantiate(enemyPrefab, new Vector3(1.35f, ActorY, 0f), Quaternion.identity, stage);
        enemy = spawned.transform;
        var body = spawned.GetComponent<Collider2D>();
        if (body != null)
            body.enabled = false;
    }

    SpriteRenderer Place(Sprite sprite, float x, float y, int order)
    {
        var tile = new GameObject("Tile");
        tile.transform.SetParent(stage, false);
        tile.transform.position = new Vector3(x, y, 0f);
        var renderer = tile.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    void LateUpdate()
    {
        var cam = GetComponent<Camera>();
        if (cam != null)
        {
            float sway = Mathf.Sin(Time.time * 0.35f) * 0.05f;
            cam.transform.position = new Vector3(sway, 0.08f, -10f);
        }

        if (clouds != null)
        {
            for (int i = 0; i < clouds.Length; i++)
            {
                float drift = Mathf.Sin(Time.time * 0.4f + i) * 0.03f;
                clouds[i].position = cloudHomes[i] + new Vector3(drift, 0f, 0f);
            }
        }

        if (runnerTransform == null)
            return;

        TickRunner();
    }

    void TickRunner()
    {
        if (beat == Beat.Turn)
        {
            runner.sprite = idle != null ? idle : runner.sprite;
            if (Time.time >= turnUntil)
                beat = Beat.Run;
            return;
        }

        if (beat == Beat.Fall)
        {
            float gravity = dropping ? QuickDropGravity : FallGravity;
            jumpVy -= gravity * Time.deltaTime;
            cursor += jumpVx * Time.deltaTime;
            float y = runnerTransform.position.y + jumpVy * Time.deltaTime;
            runnerTransform.position = new Vector3(cursor, y, 0f);
            runner.flipX = jumpVx < 0f;
            Animate(true);
            if (y < -1.35f)
            {
                DeathSound.Play();
                ComeBack();
            }
            return;
        }

        if (beat == Beat.Jump)
        {
            if (slam && cursor > 0.02f && cursor < 0.3f && jumpVy < Apex)
            {
                jumpVy = Mathf.Min(jumpVy, -QuickDropSpeed);
                slam = false;
                dropping = true;
                GameSfx.QuickDrop();
            }

            float gravity = dropping ? QuickDropGravity : (jumpVy > Apex ? RiseGravity : FallGravity);
            jumpVy -= gravity * Time.deltaTime;
            cursor += jumpVx * Time.deltaTime;
            float y = runnerTransform.position.y + jumpVy * Time.deltaTime;
            runnerTransform.position = new Vector3(cursor, y, 0f);
            runner.flipX = jumpVx < 0f;
            Animate(true);
            bool overHole = cursor > -0.06f && cursor < 0.36f;

            if (jumpVy < 0f && y <= ActorY)
            {
                if (overHole)
                {
                    beat = Beat.Fall;
                    return;
                }

                cursor = Mathf.Clamp(cursor, -1.45f, 1.15f);
                runnerTransform.position = new Vector3(cursor, ActorY, 0f);
                beat = Beat.Turn;
                turnUntil = Time.time + 0.16f;
                landUntil = turnUntil;
                if (landing != null)
                    runner.sprite = landing;
            }
            return;
        }

        float next = cursor + direction * RunSpeed * Time.deltaTime;
        bool crossRight = direction > 0 && cursor < -0.05f && next >= -0.05f;
        bool crossLeft = direction < 0 && cursor > 0.38f && next <= 0.38f;
        if (TouchesEnemy())
            return;

        if (crossRight || crossLeft)
        {
            float roll = Random.value;
            bool shortHop = roll < 0.2f;
            float speed = direction > 0
                ? (shortHop ? 0.55f : 0.74f)
                : (shortHop ? 0.62f : 0.8f);
            jumpVx = direction * speed;
            jumpVy = JumpSpeed;
            slam = !shortHop && roll < 0.28f;
            dropping = false;
            beat = Beat.Jump;
            return;
        }

        float end = direction > 0 ? 1.15f : -1.45f;
        if ((direction > 0 && next >= end) || (direction < 0 && next <= end))
        {
            cursor = end;
            direction = -direction;
            runner.flipX = direction < 0;
            beat = Beat.Turn;
            turnUntil = Time.time + 0.45f;
        }
        else
        {
            cursor = next;
        }

        runnerTransform.position = new Vector3(cursor, ActorY, 0f);
        runner.flipX = direction < 0;
        Animate(true);
    }

    bool TouchesEnemy()
    {
        if (enemy == null)
            return false;

        if (Mathf.Abs(cursor - enemy.position.x) > 0.1f)
            return false;

        DeathSound.Play();
        ComeBack();
        return true;
    }

    void ComeBack()
    {
        cursor = -1.45f;
        direction = 1;
        slam = false;
        dropping = false;
        runner.flipX = false;
        runnerTransform.position = new Vector3(cursor, ActorY, 0f);
        beat = Beat.Turn;
        turnUntil = Time.time + 0.55f;
        runner.sprite = idle != null ? idle : runner.sprite;
    }

    void Animate(bool running)
    {
        if (Time.time < landUntil && landing != null)
        {
            runner.sprite = landing;
            return;
        }

        if (!running || runA == null)
        {
            if (idle != null)
                runner.sprite = idle;
            return;
        }

        frameTimer += Time.deltaTime;
        if (frameTimer < 0.16f)
            return;

        frameTimer = 0f;
        frame = 1 - frame;
        runner.sprite = frame == 0 ? runA : (runB != null ? runB : runA);
    }
}
