using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// A paint grid with no collision. Whatever is placed on it can be walked through,
/// and it draws behind the character.
/// </summary>
[DefaultExecutionOrder(300)]
public class PassableGrid : MonoBehaviour
{
    const int DrawOrder = 1;
    const float Alpha = 1f;

    void Awake()
    {
        Apply();
    }

    void Start()
    {
        Apply();
    }

    void Apply()
    {
        var tileCollider = GetComponent<TilemapCollider2D>();
        if (tileCollider != null)
            tileCollider.enabled = false;

        var composite = GetComponent<CompositeCollider2D>();
        if (composite != null)
            composite.enabled = false;

        var body = GetComponent<Rigidbody2D>();
        if (body != null)
            body.simulated = false;

        var renderer = GetComponent<TilemapRenderer>();
        if (renderer != null)
            renderer.sortingOrder = DrawOrder;

        var map = GetComponent<Tilemap>();
        if (map == null)
            return;

        var color = map.color;
        color.a = Alpha;
        map.color = color;
    }
}
