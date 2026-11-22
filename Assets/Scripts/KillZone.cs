using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Trigger placed under the level. Falling into it sends the character back to the start.
/// </summary>
public class KillZone : MonoBehaviour
{
    const float GapBelowLevel = 0.32f;
    const float ZoneHeight = 6f;
    const float SidePadding = 4f;

    BoxCollider2D zone;

    public float Top
    {
        get
        {
            var col = ZoneCollider;
            return transform.position.y + col.offset.y + col.size.y * 0.5f * Mathf.Abs(transform.lossyScale.y);
        }
    }

    BoxCollider2D ZoneCollider
    {
        get
        {
            if (zone == null)
                zone = GetComponent<BoxCollider2D>();
            return zone;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerWalk>();
        if (player != null)
            player.Respawn();
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<BoxCollider2D>();
        if (col == null)
            return;

        Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(col.offset, col.size);
    }

    public static bool PlaceBelowLevel(Scene scene)
    {
        if (!scene.IsValid())
            return false;

        if (!TryGetLevelSpan(scene, out float bottom, out float left, out float right))
            return false;

        float width = Mathf.Max(1f, right - left) + SidePadding * 2f;
        float centerX = (left + right) * 0.5f;
        float centerY = bottom - GapBelowLevel - ZoneHeight * 0.5f;
        var target = new Vector3(centerX, centerY, 0f);
        var size = new Vector2(width, ZoneHeight);

        var zone = FindInScene(scene);
        bool created = false;
        if (zone == null)
        {
            var go = new GameObject("KillZone");
            SceneManager.MoveGameObjectToScene(go, scene);
            zone = go.AddComponent<KillZone>();
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            created = true;
        }

        var box = zone.ZoneCollider;
        bool moved = created
            || (zone.transform.position - target).sqrMagnitude > 0.000001f
            || (box.size - size).sqrMagnitude > 0.000001f
            || !box.isTrigger;

        zone.transform.position = target;
        box.isTrigger = true;
        box.size = size;
        box.offset = Vector2.zero;
        return moved;
    }

    static KillZone FindInScene(Scene scene)
    {
        var zones = Object.FindObjectsByType<KillZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < zones.Length; i++)
        {
            if (zones[i].gameObject.scene == scene)
                return zones[i];
        }

        return null;
    }

    static bool TryGetLevelSpan(Scene scene, out float bottom, out float left, out float right)
    {
        bottom = 0f;
        left = 0f;
        right = 0f;
        bool found = false;

        var maps = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            if (map.gameObject.scene != scene)
                continue;

            var cells = map.cellBounds;
            if (cells.size.x <= 0 || cells.size.y <= 0)
                continue;

            var min = map.CellToWorld(new Vector3Int(cells.xMin, cells.yMin, 0));
            var max = map.CellToWorld(new Vector3Int(cells.xMax, cells.yMin, 0));
            if (!found || min.y < bottom)
                bottom = min.y;
            if (!found || min.x < left)
                left = min.x;
            if (!found || max.x > right)
                right = max.x;
            found = true;
        }

        return found;
    }
}
