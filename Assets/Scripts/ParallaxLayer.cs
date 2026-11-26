using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// A paintable tilemap that scrolls slower than the level.
/// Smaller factors sit further back. Their color fades toward the
/// peach background, like fog, instead of turning see-through.
/// </summary>
[DefaultExecutionOrder(200)]
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] float parallaxFactor = 0.5f;
    [SerializeField] float alpha = 0.5f;
    [SerializeField] int sortingOrder = -10;

    Vector3 origin;
    Vector3 cameraOrigin;
    bool cameraReady;
    TilemapRenderer tileRenderer;

    public static bool IsBackground(Component component)
    {
        return component != null
            && (component.GetComponent<ParallaxLayer>() != null
                || component.GetComponent<PassableGrid>() != null);
    }

    void Awake()
    {
        origin = transform.position;
        tileRenderer = GetComponent<TilemapRenderer>();
        ApplyDepthFade();
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null)
            return;

        if (!cameraReady)
        {
            cameraOrigin = cam.transform.position;
            cameraReady = true;
        }

        Vector3 delta = cam.transform.position - cameraOrigin;
        float follow = 1f - Mathf.Clamp01(parallaxFactor);
        var position = origin + new Vector3(delta.x * follow, delta.y * follow, 0f);
        transform.position = position;
    }

    void ApplyDepthFade()
    {
        if (tileRenderer != null)
        {
            tileRenderer.sortingOrder = sortingOrder;
            var material = Resources.Load<Material>("ParallaxFade");
            if (material != null)
                tileRenderer.sharedMaterial = material;

            var block = new MaterialPropertyBlock();
            tileRenderer.GetPropertyBlock(block);
            block.SetFloat("_Fade", Mathf.Clamp01(alpha));
            tileRenderer.SetPropertyBlock(block);
        }
    }
}
