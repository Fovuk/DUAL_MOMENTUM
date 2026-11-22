using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Swaps the two palette tiles on every jump. The faded color turns gray,
/// becomes see-through, and loses its collider. Works on every tilemap in the scene.
/// </summary>
public class DualPhaseController : MonoBehaviour
{
    struct PhaseCell
    {
        public Tilemap Map;
        public Vector3Int Cell;
        public bool IsA;
    }

    DualPhaseSet set;
    readonly List<PhaseCell> cells = new List<PhaseCell>();
    readonly List<TilemapCollider2D> colliders = new List<TilemapCollider2D>();
    bool aActive = true;
    float shown;
    float target;
    bool fading;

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
        if (set == null || cells.Count == 0)
            return;

        aActive = !aActive;
        target = aActive ? 0f : 1f;
        fading = true;
        ApplyColliders();
    }

    void Collect()
    {
        cells.Clear();
        colliders.Clear();

        var maps = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            var map = maps[i];
            var collider = map.GetComponent<TilemapCollider2D>();
            if (collider != null)
                colliders.Add(collider);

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
        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            bool solid = cell.IsA ? aActive : !aActive;
            var type = solid ? SolidCollider(cell) : Tile.ColliderType.None;
            cell.Map.SetColliderType(cell.Cell, type);
        }

        for (int i = 0; i < colliders.Count; i++)
        {
            if (colliders[i] != null)
                colliders[i].ProcessTilemapChanges();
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
}
