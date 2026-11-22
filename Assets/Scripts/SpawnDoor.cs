using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// The blue entrance. The player starts just outside it, and can walk through it.
/// </summary>
public class SpawnDoor : MonoBehaviour
{
    const float StandOutside = 0.14f;

    static readonly string[] TileNames =
    {
        "tilemap_packed_101",
        "tilemap_packed_102",
        "tilemap_packed_116",
        "tilemap_packed_117",
    };

    public static bool TryArrival(Scene scene, Vector3 checkpoint, float feetLift, out Vector3 arrival)
    {
        arrival = checkpoint;
        if (!TryBottomCenter(scene, out var bottom))
            return false;

        float direction = checkpoint.x - bottom.x;
        if (Mathf.Abs(direction) < 0.02f)
            direction = 1f;
        else
            direction = Mathf.Sign(direction);

        arrival = new Vector3(bottom.x + direction * StandOutside, bottom.y + feetLift, 0f);
        return true;
    }

    public static bool IsSpawnTile(string tileName)
    {
        for (int i = 0; i < TileNames.Length; i++)
        {
            if (TileNames[i] == tileName)
                return true;
        }

        return false;
    }

    static bool TryBottomCenter(Scene scene, out Vector3 bottom)
    {
        var doors = Object.FindObjectsByType<SpawnDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i].gameObject.scene != scene)
                continue;

            bottom = doors[i].transform.position;
            return true;
        }

        return TryTileBottom(scene, out bottom);
    }

    static bool TryTileBottom(Scene scene, out Vector3 bottom)
    {
        bottom = Vector3.zero;
        var maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        bool found = false;
        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity;

        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            if (map.gameObject.scene != scene)
                continue;

            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var tile = map.GetTile(cell);
                if (tile == null || !IsSpawnTile(tile.name))
                    continue;

                var origin = map.CellToWorld(cell);
                var size = map.cellSize;
                minX = Mathf.Min(minX, origin.x);
                maxX = Mathf.Max(maxX, origin.x + size.x);
                minY = Mathf.Min(minY, origin.y);
                found = true;
            }
        }

        if (!found)
            return false;

        bottom = new Vector3((minX + maxX) * 0.5f, minY, 0f);
        return true;
    }
}
