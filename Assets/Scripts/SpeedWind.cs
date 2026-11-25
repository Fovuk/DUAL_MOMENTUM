using UnityEngine;

/// <summary>
/// Wind dashes and foot dust that get longer and thicker as horizontal speed rises.
/// </summary>
public class SpeedWind : MonoBehaviour
{
    const int Streaks = 32;
    const int Dust = 14;

    PlayerWalk player;
    SpriteRenderer[] streaks;
    SpriteRenderer[] dust;
    Vector2[] streakVelocity;
    Vector2[] dustVelocity;
    float[] streakAge;
    float[] streakLife;
    float[] dustAge;
    float[] dustLife;
    float spawnTimer;
    float dustTimer;
    static Sprite dashSprite;
    static Sprite dustSprite;

    public static SpeedWind Attach(PlayerWalk owner)
    {
        var wind = owner.gameObject.AddComponent<SpeedWind>();
        wind.player = owner;
        wind.streaks = new SpriteRenderer[Streaks];
        wind.dust = new SpriteRenderer[Dust];
        wind.streakVelocity = new Vector2[Streaks];
        wind.dustVelocity = new Vector2[Dust];
        wind.streakAge = new float[Streaks];
        wind.streakLife = new float[Streaks];
        wind.dustAge = new float[Dust];
        wind.dustLife = new float[Dust];

        for (int i = 0; i < Streaks; i++)
        {
            wind.streaks[i] = MakeRenderer("Wind", DashSprite(), 12);
            wind.streakAge[i] = 1f;
            wind.streakLife[i] = 1f;
        }

        for (int i = 0; i < Dust; i++)
        {
            wind.dust[i] = MakeRenderer("Dust", DustSprite(), 8);
            wind.dustAge[i] = 1f;
            wind.dustLife[i] = 1f;
        }

        return wind;
    }

    static SpriteRenderer MakeRenderer(string name, Sprite sprite, int order)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(null, false);
        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.enabled = false;
        return renderer;
    }

    void OnDestroy()
    {
        DestroyPool(streaks);
        DestroyPool(dust);
    }

    static void DestroyPool(SpriteRenderer[] pool)
    {
        if (pool == null)
            return;

        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null)
                Destroy(pool[i].gameObject);
        }
    }

    public void Clear()
    {
        Hide(streaks, streakAge, streakLife);
        Hide(dust, dustAge, dustLife);
    }

    static void Hide(SpriteRenderer[] pool, float[] age, float[] life)
    {
        if (pool == null)
            return;

        for (int i = 0; i < pool.Length; i++)
        {
            age[i] = life[i];
            pool[i].enabled = false;
        }
    }

    void LateUpdate()
    {
        if (player == null || PauseMenu.IsPaused)
            return;

        float dt = Time.deltaTime;
        Tick(streaks, streakVelocity, streakAge, streakLife, dt, fadeScale: true);
        Tick(dust, dustVelocity, dustAge, dustLife, dt, fadeScale: false);

        var body = player.GetComponent<Rigidbody2D>();
        float vx = body != null ? body.linearVelocity.x : 0f;
        float speed = Mathf.Abs(vx);
        if (speed < 0.45f)
            return;

        var cam = Camera.main;
        if (cam == null || !cam.orthographic)
            return;

        float rush = Mathf.Clamp01((speed - 0.45f) / 2.4f);
        spawnTimer += dt;
        float interval = Mathf.Lerp(0.28f, 0.16f, rush);
        if (spawnTimer >= interval)
        {
            spawnTimer = 0f;
            SpawnStreak(cam, vx, speed, rush);
        }

        if (!OnGround())
            return;

        dustTimer += dt;
        if (dustTimer < Mathf.Lerp(0.09f, 0.028f, rush))
            return;

        dustTimer = 0f;
        SpawnDust(vx, speed, rush);
    }

    void SpawnStreak(Camera cam, float vx, float speed, float rush)
    {
        int slot = Oldest(streakAge, streakLife);
        float dir = Mathf.Sign(vx);
        float halfW = cam.orthographicSize * Mathf.Max(cam.aspect, 1f);
        float halfH = cam.orthographicSize;
        float x = cam.transform.position.x + Random.Range(-halfW, halfW);
        float y = cam.transform.position.y + Random.Range(-halfH, halfH);
        float length = 0.14f + speed * 0.1f;
        var renderer = streaks[slot];
        renderer.transform.position = new Vector3(x, y, 0f);
        renderer.transform.localScale = new Vector3(length / 0.06f, 2f, 1f);
        renderer.color = new Color(1f, 1f, 1f, 0.5f);
        renderer.enabled = true;
        streakVelocity[slot] = new Vector2(-dir * (0.55f + speed * 1.15f), Random.Range(-0.04f, 0.04f));
        streakAge[slot] = 0f;
        streakLife[slot] = Mathf.Lerp(0.42f, 0.28f, rush);
    }

    void SpawnDust(float vx, float speed, float rush)
    {
        int slot = Oldest(dustAge, dustLife);
        float dir = Mathf.Sign(vx);
        var renderer = dust[slot];
        renderer.transform.position = player.transform.position + new Vector3(-dir * 0.03f, -0.03f, 0f);
        float size = Random.Range(0.7f, 1.4f);
        renderer.transform.localScale = new Vector3(size, size, 1f);
        renderer.color = new Color(0.45f, 0.24f, 0.16f, Mathf.Lerp(0.35f, 0.7f, rush));
        renderer.enabled = true;
        dustVelocity[slot] = new Vector2(-dir * (0.15f + speed * 0.22f), Random.Range(0.02f, 0.12f));
        dustAge[slot] = 0f;
        dustLife[slot] = 0.22f;
    }

    static void Tick(SpriteRenderer[] pool, Vector2[] velocity, float[] age, float[] life, float dt, bool fadeScale)
    {
        for (int i = 0; i < pool.Length; i++)
        {
            if (!pool[i].enabled)
                continue;

            age[i] += dt;
            if (age[i] >= life[i])
            {
                pool[i].enabled = false;
                continue;
            }

            pool[i].transform.position += (Vector3)(velocity[i] * dt);
            float t = age[i] / life[i];
            var color = pool[i].color;
            color.a *= 1f - t * dt * 3.5f;
            if (color.a < 0.02f)
            {
                pool[i].enabled = false;
                continue;
            }

            pool[i].color = color;
            if (fadeScale)
            {
                var scale = pool[i].transform.localScale;
                scale.x = Mathf.Max(0.4f, scale.x * (1f - dt * 0.8f));
                pool[i].transform.localScale = scale;
            }
        }
    }

    static int Oldest(float[] age, float[] life)
    {
        int slot = 0;
        float oldest = -1f;
        for (int i = 0; i < age.Length; i++)
        {
            float done = life[i] <= 0.001f ? 1f : age[i] / life[i];
            if (done > oldest)
            {
                oldest = done;
                slot = i;
            }
        }

        return slot;
    }

    bool OnGround()
    {
        var origin = (Vector2)player.transform.position + Vector2.down * 0.03f;
        var hit = Physics2D.Raycast(origin, Vector2.down, 0.05f);
        return hit.collider != null && hit.collider.gameObject != player.gameObject && !hit.collider.isTrigger;
    }

    static Sprite DashSprite()
    {
        if (dashSprite != null)
            return dashSprite;

        var tex = new Texture2D(6, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(new[]
        {
            Color.white, Color.white, Color.white,
            Color.white, Color.white, Color.white,
        });
        tex.Apply();
        dashSprite = Sprite.Create(tex, new Rect(0f, 0f, 6f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return dashSprite;
    }

    static Sprite DustSprite()
    {
        if (dustSprite != null)
            return dustSprite;

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(new[]
        {
            Color.white, Color.white,
            Color.white, Color.white,
        });
        tex.Apply();
        dustSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f);
        return dustSprite;
    }
}
