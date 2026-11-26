using UnityEngine;

/// <summary>
/// White pixel dust at the feet. Walking leaves a trail, landing kicks up a puff,
/// and a quick-drop landing kicks up more.
/// </summary>
public class WalkDust : MonoBehaviour
{
    const int PoolSize = 160;

    PlayerWalk player;
    BoxCollider2D box;
    SpriteRenderer[] motes;
    Vector2[] velocity;
    float[] age;
    float[] life;
    float[] alpha;
    static Sprite pixel;

    public static WalkDust Attach(PlayerWalk owner)
    {
        var dust = owner.gameObject.AddComponent<WalkDust>();
        dust.player = owner;
        dust.box = owner.GetComponent<BoxCollider2D>();
        dust.motes = new SpriteRenderer[PoolSize];
        dust.velocity = new Vector2[PoolSize];
        dust.age = new float[PoolSize];
        dust.life = new float[PoolSize];
        dust.alpha = new float[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            dust.motes[i] = MakeMote();
            dust.age[i] = 1f;
            dust.life[i] = 1f;
        }

        return dust;
    }

    static SpriteRenderer MakeMote()
    {
        var obj = new GameObject("WalkDust");
        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = PixelSprite();
        renderer.sortingOrder = 8;
        renderer.enabled = false;
        return renderer;
    }

    static Sprite PixelSprite()
    {
        if (pixel != null)
            return pixel;

        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        pixel = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 80f, 0, SpriteMeshType.FullRect);
        return pixel;
    }

    void OnDestroy()
    {
        if (motes == null)
            return;

        for (int i = 0; i < motes.Length; i++)
        {
            if (motes[i] != null)
                Destroy(motes[i].gameObject);
        }
    }

    public void Step(float speed, float direction)
    {
        int count = Mathf.RoundToInt(Mathf.Lerp(3f, 6f, Mathf.Clamp01(speed / 1.6f)));
        float behind = -Mathf.Sign(direction == 0f ? 1f : direction);
        Vector2 feet = Feet();
        float half = HalfWidth();
        for (int n = 0; n < count; n++)
        {
            Vector2 at = feet + new Vector2(
                behind * (half + Random.Range(0.012f, 0.045f)),
                Random.Range(0.004f, 0.016f));
            Vector2 push = new Vector2(behind * Random.Range(0.03f, 0.09f), Random.Range(0.02f, 0.07f));
            Emit(at, push);
        }
    }

    public void Land(bool quickDrop)
    {
        int count = quickDrop ? 14 : 7;
        Vector2 feet = Feet();
        float half = HalfWidth();
        for (int n = 0; n < count; n++)
        {
            float side = n % 2 == 0 ? -1f : 1f;
            Vector2 at = feet + new Vector2(side * (half + Random.Range(0.008f, 0.02f)), Random.Range(0.002f, 0.01f));
            Vector2 push = new Vector2(side * Random.Range(0.06f, 0.16f), Random.Range(0.03f, 0.1f));
            Emit(at, push);
        }
    }

    void Emit(Vector2 at, Vector2 push)
    {
        int slot = Oldest();
        float pixels = Random.value < 0.2f ? 2f : 1f;
        var mote = motes[slot];
        mote.transform.position = at;
        mote.transform.localScale = new Vector3(pixels, pixels, 1f);
        alpha[slot] = Random.Range(0.28f, 0.45f);
        mote.color = new Color(1f, 1f, 1f, alpha[slot]);
        mote.enabled = true;
        velocity[slot] = push;
        age[slot] = 0f;
        life[slot] = Random.Range(0.7f, 1.15f);
    }

    Vector2 Feet()
    {
        Vector2 origin = player != null ? player.transform.position : transform.position;
        if (box == null)
            return origin + Vector2.down * 0.03f;

        return origin + (Vector2)box.offset + Vector2.down * (box.size.y * 0.5f);
    }

    float HalfWidth()
    {
        if (box == null)
            return 0.03f;

        return box.size.x * 0.5f + box.edgeRadius;
    }

    int Oldest()
    {
        int slot = 0;
        float oldest = -1f;
        for (int i = 0; i < PoolSize; i++)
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

    void LateUpdate()
    {
        if (PauseMenu.IsPaused)
            return;

        float dt = Time.deltaTime;
        for (int i = 0; i < PoolSize; i++)
        {
            if (!motes[i].enabled)
                continue;

            age[i] += dt;
            float t = age[i] / life[i];
            if (t >= 1f)
            {
                motes[i].enabled = false;
                continue;
            }

            velocity[i] += new Vector2(Mathf.Sign(velocity[i].x) * 0.04f, -0.12f) * t * dt;
            velocity[i] += Random.insideUnitCircle * (0.35f * t) * dt;
            motes[i].transform.position += (Vector3)(velocity[i] * dt);
            float fade = t * t;
            motes[i].color = new Color(1f, 1f, 1f, alpha[i] * (1f - fade));
        }
    }
}
