using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Door tiles stay visible but do not collide, so the character can walk into the opening.
/// </summary>
public static class Doorway
{
    const float SideInset = 0.02f;
    const float BottomInset = 0.025f;

    static readonly string[] TileNames =
    {
        "tilemap_packed_103",
        "tilemap_packed_104",
        "tilemap_packed_118",
        "tilemap_packed_119",
    };

    struct Opening
    {
        public float xMin;
        public float yMin;
        public float xMax;
        public float yMax;
    }

    static readonly List<Opening> openings = new List<Opening>();
    static readonly List<Vector3Int> cells = new List<Vector3Int>();

    public static void MakePassable(Scene scene)
    {
        openings.Clear();
        var maps = Object.FindObjectsByType<Tilemap>();
        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            if (map.gameObject.scene != scene || ParallaxLayer.IsBackground(map))
                continue;

            cells.Clear();
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var tile = map.GetTile(cell);
                if (tile == null)
                    continue;

                bool exit = IsDoor(tile.name);
                bool entrance = SpawnDoor.IsSpawnTile(tile.name);
                if (!exit && !entrance)
                    continue;

                map.SetColliderType(cell, Tile.ColliderType.None);
                if (exit)
                    cells.Add(cell);
            }

            var tileCollider = map.GetComponent<TilemapCollider2D>();
            if (tileCollider != null)
                tileCollider.ProcessTilemapChanges();

            BuildOpenings(map);
        }
    }

    public static bool Contains(Vector2 point)
    {
        for (int i = 0; i < openings.Count; i++)
        {
            var opening = openings[i];
            if (point.x >= opening.xMin && point.x <= opening.xMax
                && point.y >= opening.yMin && point.y <= opening.yMax)
                return true;
        }

        return false;
    }

    static void BuildOpenings(Tilemap map)
    {
        var visited = new bool[cells.Count];
        var stack = new Stack<int>();
        var size = map.cellSize;

        for (int i = 0; i < cells.Count; i++)
        {
            if (visited[i])
                continue;

            float xMin = float.PositiveInfinity;
            float yMin = float.PositiveInfinity;
            float xMax = float.NegativeInfinity;
            float yMax = float.NegativeInfinity;
            stack.Clear();
            stack.Push(i);
            visited[i] = true;

            while (stack.Count > 0)
            {
                int index = stack.Pop();
                var cell = cells[index];
                var origin = map.CellToWorld(cell);
                xMin = Mathf.Min(xMin, origin.x);
                yMin = Mathf.Min(yMin, origin.y);
                xMax = Mathf.Max(xMax, origin.x + size.x);
                yMax = Mathf.Max(yMax, origin.y + size.y);

                for (int j = 0; j < cells.Count; j++)
                {
                    if (visited[j])
                        continue;

                    var other = cells[j];
                    int dx = Mathf.Abs(other.x - cell.x);
                    int dy = Mathf.Abs(other.y - cell.y);
                    if (dx + dy != 1)
                        continue;

                    visited[j] = true;
                    stack.Push(j);
                }
            }

            float center = (xMin + xMax) * 0.5f;
            float height = yMax - yMin;
            float insetTop = Mathf.Min(SideInset, height * 0.2f);
            float insetBottom = Mathf.Min(BottomInset, height * 0.3f);
            const float CenterReach = 0.025f;
            openings.Add(new Opening
            {
                xMin = center - CenterReach,
                yMin = yMin + insetBottom,
                xMax = center + CenterReach,
                yMax = yMax - insetTop,
            });
        }
    }

    static bool IsDoor(string tileName)
    {
        for (int i = 0; i < TileNames.Length; i++)
        {
            if (TileNames[i] == tileName)
                return true;
        }

        return false;
    }
}
