using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Swaps the two palette tiles on every jump. The inactive color fades
/// and loses its collider. A tile is either solid or not.
/// If the body is inside a tile as it turns solid, the tile still solidifies
/// and the body is popped a short way up so the solver does not fling it.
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
    Rigidbody2D player;
    BoxCollider2D playerBox;
    public static DualPhaseController Current { get; private set; }
    const float PopSpeed = 0.85f;
    const float PopSkin = 0.02f;
    int swappedFrame = -1;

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
        PlayerWalk.Jumped += OnJump;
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
        PlayerWalk.Jumped -= OnJump;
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
        if (set == null || cells.Count == 0)
            return;

        ApplyColors();
        ApplyColliders();
    }

    void OnJump()
    {
        Swap();
    }

    public void Swap()
    {
        if (!AlternatingEnabled || set == null || cells.Count == 0)
            return;
        if (swappedFrame == Time.frameCount)
            return;

        swappedFrame = Time.frameCount;
        aActive = !aActive;
        target = aActive ? 0f : 1f;
        fading = true;
        ApplyColliders();
        PopOutOfSolid();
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
            bool solid = cell.IsA ? aActive : !aActive;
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

    void PopOutOfSolid()
    {
        if (!CachePlayer())
            return;

        var box = playerBox.bounds;
        Vector2 center = box.center;
        float liftTo = float.NegativeInfinity;
        float pushX = 0f;

        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            bool solid = cell.IsA ? aActive : !aActive;
            if (!solid)
                continue;

            var bounds = CellWorldBounds(cell);
            if (!bounds.Intersects(box))
                continue;

            float overlapX = Mathf.Min(box.max.x, bounds.max.x) - Mathf.Max(box.min.x, bounds.min.x);
            float overlapY = Mathf.Min(box.max.y, bounds.max.y) - Mathf.Max(box.min.y, bounds.min.y);
            if (overlapX <= 0.012f || overlapY <= 0.012f)
                continue;

            bool inColumn = center.x > bounds.min.x && center.x < bounds.max.x;
            if (inColumn)
            {
                liftTo = Mathf.Max(liftTo, bounds.max.y);
                continue;
            }

            float dir = center.x >= bounds.center.x ? 1f : -1f;
            float need = dir * (overlapX + 0.004f);
            if (Mathf.Abs(need) > Mathf.Abs(pushX))
                pushX = need;
        }

        if (liftTo > float.NegativeInfinity)
        {
            float lift = liftTo + PopSkin - box.min.y;
            if (lift > 0f)
                player.position += Vector2.up * lift;

            var velocity = player.linearVelocity;
            velocity.y = Mathf.Max(velocity.y, PopSpeed);
            player.linearVelocity = velocity;
            Physics2D.SyncTransforms();
            return;
        }

        if (Mathf.Abs(pushX) <= 0.0001f)
            return;

        player.position += new Vector2(pushX, 0f);
        var slide = player.linearVelocity;
        if (pushX * slide.x < 0f)
            slide.x = 0f;
        player.linearVelocity = slide;
        Physics2D.SyncTransforms();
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
