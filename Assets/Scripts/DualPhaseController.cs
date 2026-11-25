using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Swaps the two palette tiles on every jump. The inactive color fades,
/// loses its collider, and stays that way. A tile is either solid or not.
/// Being inside a tile does not undo the swap: the body freezes there
/// until the next W, then drops from rest.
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
    readonly HashSet<int> openForPlayer = new HashSet<int>();
    bool frozen;
    bool slipping;
    Vector2 holdPosition;
    Rigidbody2D player;
    BoxCollider2D playerBox;
    public static DualPhaseController Current { get; private set; }
    public bool Frozen => frozen;
    public Vector2 HoldPosition => holdPosition;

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

    void FixedUpdate()
    {
        if (player == null)
            CachePlayer();

        if (frozen && player != null)
        {
            player.position = holdPosition;
            player.linearVelocity = Vector2.zero;
            player.gravityScale = 0f;
            return;
        }

        if (!slipping || openForPlayer.Count == 0)
            return;

        if (StillInOpenCells())
            return;

        openForPlayer.Clear();
        slipping = false;
        ApplyColliders();
    }

    public void ClearHold()
    {
        bool open = openForPlayer.Count > 0;
        frozen = false;
        slipping = false;
        openForPlayer.Clear();
        if (open)
            ApplyColliders();
    }

    public void ResetPhase()
    {
        aActive = true;
        shown = 0f;
        target = 0f;
        fading = false;
        ClearHold();
        if (set == null || cells.Count == 0)
            return;

        ApplyColors();
        ApplyColliders();
    }

    public void ReleaseDrop()
    {
        if (!frozen)
            return;

        frozen = false;
        slipping = openForPlayer.Count > 0;
        CachePlayer();
        if (player == null)
            return;

        player.linearVelocity = Vector2.zero;
        player.gravityScale = 0.9f;
    }

    void OnJump()
    {
        Swap();
    }

    public void Swap()
    {
        if (!AlternatingEnabled || frozen || set == null || cells.Count == 0)
            return;

        aActive = !aActive;
        target = aActive ? 0f : 1f;
        fading = true;
        ApplyColliders();
        TryFreezeInside();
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
            bool solid = (cell.IsA ? aActive : !aActive) && !openForPlayer.Contains(i);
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

    void TryFreezeInside()
    {
        if (!CachePlayer())
            return;

        Vector2 center = playerBox.bounds.center;
        int seed = -1;
        for (int i = 0; i < cells.Count; i++)
        {
            if (!PointInCell(CellWorldBounds(cells[i]), center))
                continue;
            seed = i;
            break;
        }

        if (seed < 0)
            return;

        var probe = playerBox.bounds;
        openForPlayer.Clear();
        for (int i = 0; i < cells.Count; i++)
        {
            if (CellWorldBounds(cells[i]).Intersects(probe))
                openForPlayer.Add(i);
        }

        if (openForPlayer.Count == 0)
            return;

        frozen = true;
        slipping = false;
        holdPosition = player.position;
        player.linearVelocity = Vector2.zero;
        player.gravityScale = 0f;
        ApplyColliders();
    }

    bool StillInOpenCells()
    {
        if (!CachePlayer())
            return true;

        var probe = playerBox.bounds;
        probe.Expand(0.06f);
        foreach (int index in openForPlayer)
        {
            if ((uint)index >= (uint)cells.Count)
                continue;
            if (CellWorldBounds(cells[index]).Intersects(probe))
                return true;
        }

        return false;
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

    static bool PointInCell(Bounds cell, Vector2 point)
    {
        const float inset = 0.004f;
        return point.x > cell.min.x + inset && point.x < cell.max.x - inset
            && point.y > cell.min.y + inset && point.y < cell.max.y - inset;
    }
}
