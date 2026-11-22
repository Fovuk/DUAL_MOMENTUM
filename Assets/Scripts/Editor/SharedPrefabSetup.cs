using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Turns the repeated level objects into prefabs so one edit updates every scene.
/// </summary>
[InitializeOnLoad]
static class SharedPrefabSetup
{
    const string SessionKey = "DUAL_MOMENTUM.SharedPrefabsReady.SpawnDoor";
    const string PrefabFolder = "Assets/Prefabs";

    static readonly string[] DoorTileNames =
    {
        "tilemap_packed_103",
        "tilemap_packed_104",
        "tilemap_packed_118",
        "tilemap_packed_119",
    };

    static SharedPrefabSetup()
    {
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Tools/Apply Shared Prefabs")]
    static void RunFromMenu()
    {
        SessionState.EraseBool(SessionKey);
        Run();
    }

    static void Run()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += Run;
            return;
        }

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/SpawnDoor.prefab") == null)
        {
            EditorApplication.delayCall += Run;
            return;
        }

        var opened = new List<Scene>();
        try
        {
            foreach (var path in ScenePaths())
            {
                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded)
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    opened.Add(scene);
                }

                if (ConvertScene(scene))
                    EditorSceneManager.SaveScene(scene);
            }
        }
        finally
        {
            foreach (var scene in opened)
            {
                if (scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        SessionState.SetBool(SessionKey, true);
    }

    static List<string> ScenePaths()
    {
        var paths = new List<string>();
        var guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        for (int i = 0; i < guids.Length; i++)
            paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
        return paths;
    }

    static bool ConvertScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.name == "Main_Menu")
            return false;

        bool changed = false;
        changed |= Connect(scene, "RedCharacter", PrefabFolder + "/Player.prefab");
        changed |= Connect(scene, "KillZone", PrefabFolder + "/KillZone.prefab");
        changed |= Connect(scene, "Main Camera", PrefabFolder + "/MainCamera.prefab");
        changed |= Connect(scene, "Global Light 2D", PrefabFolder + "/GlobalLight2D.prefab");
        changed |= ReplaceDoorTiles(scene);
        changed |= ReplaceSpawnTiles(scene);
        return changed;
    }

    static bool Connect(Scene scene, string objectName, string prefabPath)
    {
        var go = FindRoot(scene, objectName);
        if (go == null)
            return false;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, prefabPath, InteractionMode.AutomatedAction);
            return true;
        }

        if (PrefabUtility.GetPrefabInstanceStatus(go) == PrefabInstanceStatus.Connected
            && PrefabUtility.GetCorrespondingObjectFromSource(go) == prefab)
            return false;

        var parent = go.transform.parent;
        int sibling = go.transform.GetSiblingIndex();
        var position = go.transform.position;
        var rotation = go.transform.rotation;
        var scale = go.transform.localScale;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = objectName;
        instance.transform.SetParent(parent, false);
        instance.transform.SetSiblingIndex(sibling);
        instance.transform.SetPositionAndRotation(position, rotation);
        instance.transform.localScale = scale;
        Object.DestroyImmediate(go);
        return true;
    }

    static bool ReplaceDoorTiles(Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/Door.prefab");
        if (prefab == null)
            return false;

        bool changed = false;
        var maps = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var map in maps)
        {
            if (map.gameObject.scene != scene)
                continue;

            var cells = new List<Vector3Int>();
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var tile = map.GetTile(cell);
                if (tile != null && IsDoorTile(tile.name))
                    cells.Add(cell);
            }

            if (cells.Count == 0)
                continue;

            var groups = Group(cells);
            foreach (var group in groups)
            {
                var position = BottomCenter(map, group);
                if (!HasDoorNear(scene, position))
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.name = "Door";
                    instance.transform.position = position;
                }

                foreach (var cell in group)
                    map.SetTile(cell, null);
            }

            changed = true;
        }

        return changed;
    }

    static bool ReplaceSpawnTiles(Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/SpawnDoor.prefab");
        if (prefab == null)
            return false;

        bool changed = false;
        var maps = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var map in maps)
        {
            if (map.gameObject.scene != scene)
                continue;

            var cells = new List<Vector3Int>();
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var tile = map.GetTile(cell);
                if (tile != null && SpawnDoor.IsSpawnTile(tile.name))
                    cells.Add(cell);
            }

            if (cells.Count == 0)
                continue;

            var groups = Group(cells);
            foreach (var group in groups)
            {
                var position = BottomCenter(map, group);
                if (!HasSpawnNear(scene, position))
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.name = "SpawnDoor";
                    instance.transform.position = position;
                }

                foreach (var cell in group)
                    map.SetTile(cell, null);
            }

            changed = true;
        }

        return changed;
    }

    static bool HasSpawnNear(Scene scene, Vector3 position)
    {
        var doors = Object.FindObjectsByType<SpawnDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i].gameObject.scene != scene)
                continue;
            if ((doors[i].transform.position - position).sqrMagnitude < 0.01f)
                return true;
        }

        return false;
    }

    static bool HasDoorNear(Scene scene, Vector3 position)
    {
        var exits = Object.FindObjectsByType<LevelExit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < exits.Length; i++)
        {
            if (exits[i].gameObject.scene != scene)
                continue;
            if ((exits[i].transform.position - position).sqrMagnitude < 0.01f)
                return true;
        }

        return false;
    }

    static Vector3 BottomCenter(Tilemap map, List<Vector3Int> cells)
    {
        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity;
        var size = map.cellSize;
        for (int i = 0; i < cells.Count; i++)
        {
            var origin = map.CellToWorld(cells[i]);
            minX = Mathf.Min(minX, origin.x);
            maxX = Mathf.Max(maxX, origin.x + size.x);
            minY = Mathf.Min(minY, origin.y);
        }

        return new Vector3((minX + maxX) * 0.5f, minY, 0f);
    }

    static List<List<Vector3Int>> Group(List<Vector3Int> cells)
    {
        var remaining = new List<Vector3Int>(cells);
        var groups = new List<List<Vector3Int>>();
        while (remaining.Count > 0)
        {
            var group = new List<Vector3Int>();
            var stack = new Stack<Vector3Int>();
            stack.Push(remaining[0]);
            remaining.RemoveAt(0);
            while (stack.Count > 0)
            {
                var cell = stack.Pop();
                group.Add(cell);
                for (int i = remaining.Count - 1; i >= 0; i--)
                {
                    var other = remaining[i];
                    if (Mathf.Abs(other.x - cell.x) + Mathf.Abs(other.y - cell.y) != 1)
                        continue;
                    stack.Push(other);
                    remaining.RemoveAt(i);
                }
            }

            groups.Add(group);
        }

        return groups;
    }

    static bool IsDoorTile(string tileName)
    {
        for (int i = 0; i < DoorTileNames.Length; i++)
        {
            if (DoorTileNames[i] == tileName)
                return true;
        }

        return false;
    }

    static GameObject FindRoot(Scene scene, string objectName)
    {
        var roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
                return roots[i];
        }

        return null;
    }
}
