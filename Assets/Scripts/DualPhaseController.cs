using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Swaps the two palette tiles on every jump. The inactive color fades
/// and loses its collider. A tile is either solid or not.
/// The swap always commits. A tile the body is rising into from below
/// stays passable until the head has cleared it, then turns solid.
/// </summary>
[DefaultExecutionOrder(100)]
public class DualPhaseController : MonoBehaviour
{
    struct PhaseCell
    {
        public Tilemap Map;
        public Vector3Int Cell;
        public bool IsA;
        public bool HasState;
        public bool SolidApplied;
    }

    DualPhaseSet set;
    readonly List<PhaseCell> cells = new List<PhaseCell>();
    bool aActive = true;
    float shown;
    float target;
    bool fading;
    readonly HashSet<Tilemap> dirtyMaps = new HashSet<Tilemap>();
    readonly HashSet<int> heldOpen = new HashSet<int>();
    Rigidbody2D player;
    BoxCollider2D playerBox;
    public static DualPhaseController Current { get; private set; }
    const float PopSpeed = 0.45f;
    const float PopSkin = 0.02f;

    public static bool AlternatingEnabled =>
        SceneManager.GetActiveScene().name != "Level_02";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Spawn();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Application.isPlaying)
            return;

        Spawn();
    }

    static void Spawn()
    {
        if (FindAnyObjectByType<DualPhaseController>() != null)
            return;

        var phaseSet = Resources.Load<DualPhaseSet>("DualPhaseSet");
        if (phaseSet == null || phaseSet.tileA == null || phaseSet.tileB == null)
            return;

        var host = new GameObject(nameof(DualPhaseController));
        host.AddComponent<DualPhaseController>().Configure(phaseSet);
    }

    public void Configure(DualPhaseSet phaseSet)
    {
        set = phaseSet;
    }

    void OnEnable()
    {
        Current = this;
    }

    void Start()
    {
        if (set == null)
            set = Resources.Load<DualPhaseSet>("DualPhaseSet");
        if (set == null)
            return;

        Collect();
        ApplyColors();
        ApplyColliders();
    }

    void OnDisable()
    {
        if (Current == this)
            Current = null;
    }

    void Update()
    {
        if (!fading || set == null)
            return;

        float duration = Mathf.Max(0.01f, set.fadeDuration);
        shown = Mathf.MoveTowards(shown, target, Time.deltaTime / duration);
        ApplyColors();
        if (Mathf.Approximately(shown, target))
            fading = false;
    }

    public void ResetPhase()
    {
        aActive = true;
        shown = 0f;
        target = 0f;
        fading = false;
        heldOpen.Clear();
        if (set == null || cells.Count == 0)
            return;

        ApplyColors();
        ApplyColliders();
    }

    void FixedUpdate()
    {
        if (heldOpen.Count == 0)
            return;

        ReleaseCleared();
    }

    public bool Swap(bool rising)
    {
        if (!AlternatingEnabled || set == null || cells.Count == 0)
            return false;

        aActive = !aActive;
        target = aActive ? 0f : 1f;
        fading = true;
        heldOpen.Clear();
        HoldTilesAboveHead(rising || (player != null && player.linearVelocity.y > 0.02f));
        ApplyColliders();
        return PlaceOnTopIfInside();
    }

    void Collect()
    {
        cells.Clear();

        var maps = FindObjectsByType<Tilemap>();
        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            if (ParallaxLayer.IsBackground(map))
                continue;

            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var tile = map.GetTile(cell);
                if (tile == null)
                    continue;
                if (tile != set.tileA && tile != set.tileB)
                    continue;

                map.SetTileFlags(cell, TileFlags.None);
                cells.Add(new PhaseCell
                {
                    Map = map,
                    Cell = cell,
                    IsA = tile == set.tileA
                });
            }
        }
    }

    void ApplyColors()
    {
        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            float solid = cell.IsA ? 1f - shown : shown;
            cell.Map.SetColor(cell.Cell, Color.Lerp(set.fadedColor, Color.white, solid));
        }
    }

    void ApplyColliders()
    {
        dirtyMaps.Clear();

        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            bool solid = (cell.IsA ? aActive : !aActive) && !heldOpen.Contains(i);
            if (cell.HasState && cell.SolidApplied == solid)
                continue;

            cell.Map.SetColliderType(cell.Cell, solid ? SolidCollider(cell) : Tile.ColliderType.None);
            cell.HasState = true;
            cell.SolidApplied = solid;
            cells[i] = cell;
            dirtyMaps.Add(cell.Map);
        }

        if (dirtyMaps.Count == 0)
            return;

        foreach (var map in dirtyMaps)
        {
            var collider = map.GetComponent<TilemapCollider2D>();
            if (collider != null)
                collider.ProcessTilemapChanges();
        }
    }

    Tile.ColliderType SolidCollider(PhaseCell cell)
    {
        var tile = cell.Map.GetTile(cell.Cell);
        if (tile is Tile concrete)
            return concrete.colliderType == Tile.ColliderType.None
                ? Tile.ColliderType.Sprite
                : concrete.colliderType;
        return Tile.ColliderType.Sprite;
    }

    bool PlaceOnTopIfInside()
    {
        if (!CachePlayer())
            return false;

        bool placed = false;
        for (int pass = 0; pass < 6; pass++)
        {
            var box = playerBox.bounds;
            Vector2 center = box.center;
            float liftTo = float.NegativeInfinity;

            for (int i = 0; i < cells.Count; i++)
            {
                if (heldOpen.Contains(i))
                    continue;

                var cell = cells[i];
                bool solid = cell.IsA ? aActive : !aActive;
                if (!solid)
                    continue;

                var bounds = CellWorldBounds(cell);
                if (center.x <= bounds.min.x || center.x >= bounds.max.x)
                    continue;
                if (center.y <= bounds.min.y || center.y >= bounds.max.y)
                    continue;

                liftTo = Mathf.Max(liftTo, bounds.max.y);
            }

            if (liftTo == float.NegativeInfinity)
                break;

            float lift = liftTo + PopSkin - box.min.y;
            if (lift > 0f)
                player.position += Vector2.up * lift;
            Physics2D.SyncTransforms();
            placed = true;
        }

        if (!placed)
            return false;

        var velocity = player.linearVelocity;
        velocity.y = Mathf.Max(velocity.y, PopSpeed);
        player.linearVelocity = velocity;
        Physics2D.SyncTransforms();
        return true;
    }

    void HoldTilesAboveHead(bool rising)
    {
        if (!CachePlayer())
            return;

        if (player.linearVelocity.y > 0.02f)
            rising = true;
        if (!rising)
            return;

        var box = playerBox.bounds;
        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            bool phaseSolid = cell.IsA ? aActive : !aActive;
            if (!phaseSolid)
                continue;

            var bounds = CellWorldBounds(cell);
            bool overlapsX = box.max.x > bounds.min.x + 0.004f && box.min.x < bounds.max.x - 0.004f;
            if (!overlapsX)
                continue;

            bool fromBelow = box.center.y < bounds.center.y;
            bool touching = box.max.y > bounds.min.y && box.min.y < bounds.max.y;
            float gap = bounds.min.y - box.max.y;
            bool aboutToEnter = rising && gap >= -0.002f && gap < 0.14f;
            if (fromBelow && (touching || aboutToEnter))
                heldOpen.Add(i);
        }
    }

    void ReleaseCleared()
    {
        if (!CachePlayer())
            return;

        var box = playerBox.bounds;
        float rise = player.linearVelocity.y;
        bool changed = false;
        var finished = new List<int>();
        foreach (int index in heldOpen)
        {
            if ((uint)index >= (uint)cells.Count)
            {
                finished.Add(index);
                continue;
            }

            var bounds = CellWorldBounds(cells[index]);
            bool above = box.min.y >= bounds.max.y - 0.004f;
            bool below = box.max.y <= bounds.min.y + 0.004f;
            if (above || (below && rise <= 0.02f))
                finished.Add(index);
        }

        for (int i = 0; i < finished.Count; i++)
        {
            heldOpen.Remove(finished[i]);
            changed = true;
        }

        if (changed)
            ApplyColliders();
    }

    bool CachePlayer()
    {
        if (player != null && playerBox != null)
            return true;

        var walk = FindAnyObjectByType<PlayerWalk>();
        if (walk == null)
            return false;

        player = walk.GetComponent<Rigidbody2D>();
        playerBox = walk.GetComponent<BoxCollider2D>();
        return player != null && playerBox != null;
    }

    static Bounds CellWorldBounds(PhaseCell cell)
    {
        Vector3 center = cell.Map.GetCellCenterWorld(cell.Cell);
        Vector3 size = cell.Map.layoutGrid != null ? cell.Map.layoutGrid.cellSize : new Vector3(0.1f, 0.1f, 0.1f);
        if (size.x < 0.001f)
            size.x = 0.1f;
        if (size.y < 0.001f)
            size.y = 0.1f;
        size.z = 0.2f;
        return new Bounds(center, size);
    }
}
