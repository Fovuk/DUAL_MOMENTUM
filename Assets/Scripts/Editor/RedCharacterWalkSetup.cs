using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Finds the red character tile already painted on a tilemap and turns it into a walking sprite.
/// </summary>
[InitializeOnLoad]
static class RedCharacterWalkSetup
{
    const string PrefKey = "DUAL_MOMENTUM.RedCharacterWalkSetupDone";
    const string CharacterName = "RedCharacter";
    const string SpriteFolder = "Assets/kenney_pico-8-platformer/Transparent/Tiles";

    static int attempts;
    static bool scheduled;

    static RedCharacterWalkSetup()
    {
        Schedule();
    }

    [MenuItem("Tools/Add Walk To Red Character")]
    static void RunFromMenu()
    {
        var existing = GameObject.Find(CharacterName);
        if (existing != null)
        {
            Selection.activeGameObject = existing;
            Debug.Log("RedCharacter zaten sahnede. Play'e basıp A/D veya ok tuşlarıyla yürütün.");
            return;
        }

        EditorPrefs.DeleteKey(PrefKey);
        attempts = 0;
        Setup(allowFallback: true);
    }

    static void Schedule()
    {
        if (scheduled || EditorPrefs.GetBool(PrefKey, false))
            return;

        scheduled = true;
        EditorApplication.delayCall += OnDelayCall;
    }

    static void OnDelayCall()
    {
        scheduled = false;
        Setup(allowFallback: false);
    }

    static void Setup(bool allowFallback)
    {
        if (EditorPrefs.GetBool(PrefKey, false))
            return;

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
            return;
        }

        if (GameObject.Find(CharacterName) != null)
        {
            EditorPrefs.SetBool(PrefKey, true);
            return;
        }

        if (TryAttachToExistingRenderer() || TryReplaceTile())
        {
            EditorPrefs.SetBool(PrefKey, true);
            return;
        }

        attempts++;
        if (!allowFallback && attempts < 25)
        {
            Schedule();
            return;
        }

        CreateFallback();
        EditorPrefs.SetBool(PrefKey, true);
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        EditorApplication.playModeStateChanged -= OnPlayMode;
        Schedule();
    }

    static bool TryAttachToExistingRenderer()
    {
        foreach (var scene in EditableScenes())
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.GetComponentInParent<PlayerWalk>() != null)
                        continue;
                    if (renderer.sprite == null || !TryParseTileIndex(renderer.sprite.name, out int index))
                        continue;
                    if (!IsWalker(index))
                        continue;

                    var go = renderer.gameObject;
                    Undo.RegisterCompleteObjectUndo(go, "Add walk to red character");
                    go.name = CharacterName;
                    var walkRenderer = go.GetComponent<SpriteRenderer>();
                    walkRenderer.sortingOrder = 10;
                    AddWalk(go, walkRenderer);
                    EditorSceneManager.MarkSceneDirty(scene);
                    Debug.Log("Kırmızı karaktere sağa-sola yürüme eklendi. Play modunda A/D veya ok tuşlarını kullan.");
                    return true;
                }
            }
        }

        return false;
    }

    static bool TryReplaceTile()
    {
        Hit? walker = null;
        Hit? head = null;

        foreach (var scene in EditableScenes())
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
                {
                    foreach (var cell in map.cellBounds.allPositionsWithin)
                    {
                        var sprite = map.GetSprite(cell);
                        if (sprite == null || !TryParseTileIndex(sprite.name, out int index))
                            continue;

                        var hit = new Hit { Map = map, Cell = cell, Index = index };
                        if (walker == null && IsWalker(index))
                            walker = hit;
                        else if (head == null && index == 94)
                            head = hit;
                    }
                }
            }
        }

        if (walker != null)
        {
            ReplaceWalker(walker.Value);
            return true;
        }

        if (head != null)
        {
            ReplaceTall(head.Value);
            return true;
        }

        return false;
    }

    static void ReplaceWalker(Hit hit)
    {
        var scene = hit.Map.gameObject.scene;
        var position = hit.Map.GetCellCenterWorld(hit.Cell);
        Undo.RegisterCompleteObjectUndo(hit.Map, "Remove red character tile");
        hit.Map.SetTile(hit.Cell, null);

        var go = CreateSpriteObject(CharacterName, scene, position, LoadTileSprite(90));
        AddWalk(go, go.GetComponent<SpriteRenderer>());
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        Debug.Log("Tilemap'teki kırmızı karakter artık sağa sola yürüyor. Play modunda A/D veya ok tuşlarını kullan.");
    }

    static void ReplaceTall(Hit head)
    {
        var map = head.Map;
        var scene = map.gameObject.scene;
        var below = head.Cell + Vector3Int.down;
        var belowSprite = map.GetSprite(below);
        bool hasBody = belowSprite != null && TryParseTileIndex(belowSprite.name, out int bodyIndex) && bodyIndex == 109;

        Vector3 position = map.GetCellCenterWorld(head.Cell);
        if (hasBody)
            position = (position + map.GetCellCenterWorld(below)) * 0.5f;

        Undo.RegisterCompleteObjectUndo(map, "Remove red character tile");
        map.SetTile(head.Cell, null);
        if (hasBody)
            map.SetTile(below, null);

        var go = new GameObject(CharacterName);
        Undo.RegisterCreatedObjectUndo(go, "Add walking red character");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = position;

        float half = map.cellSize.y * 0.5f;
        CreateChildSprite(go.transform, "Head", new Vector3(0f, hasBody ? half : 0f, 0f), LoadTileSprite(94));
        if (hasBody)
            CreateChildSprite(go.transform, "Body", new Vector3(0f, -half, 0f), LoadTileSprite(109));

        go.AddComponent<PlayerWalk>();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        Debug.Log("Tilemap'teki kırmızı karakter artık sağa sola yürüyor. Play modunda A/D veya ok tuşlarını kullan.");
    }

    static void CreateFallback()
    {
        Tilemap map = null;
        foreach (var scene in EditableScenes())
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                map = root.GetComponentInChildren<Tilemap>(true);
                if (map != null)
                    break;
            }

            if (map != null)
                break;
        }

        var targetScene = map != null ? map.gameObject.scene : SceneManager.GetActiveScene();
        var position = map != null ? map.transform.position : Vector3.zero;
        var go = CreateSpriteObject(CharacterName, targetScene, position, LoadTileSprite(90));
        AddWalk(go, go.GetComponent<SpriteRenderer>());
        EditorSceneManager.MarkSceneDirty(targetScene);
        Selection.activeGameObject = go;
        Debug.Log("Kırmızı karakter sahneye eklendi ve sağa sola yürüyebiliyor. Play modunda A/D veya ok tuşlarını kullan.");
    }

    static void AddWalk(GameObject go, SpriteRenderer renderer)
    {
        var walk = go.GetComponent<PlayerWalk>();
        if (walk == null)
            walk = Undo.AddComponent<PlayerWalk>(go);

        var idle = LoadTileSprite(90);
        var stepA = LoadTileSprite(91);
        var stepB = LoadTileSprite(92);

        var serialized = new SerializedObject(walk);
        serialized.FindProperty("animatedRenderer").objectReferenceValue = renderer;
        serialized.FindProperty("idleSprite").objectReferenceValue = idle;
        var frames = serialized.FindProperty("walkSprites");
        frames.arraySize = 3;
        frames.GetArrayElementAtIndex(0).objectReferenceValue = idle;
        frames.GetArrayElementAtIndex(1).objectReferenceValue = stepA;
        frames.GetArrayElementAtIndex(2).objectReferenceValue = stepB;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (renderer != null && idle != null)
            renderer.sprite = idle;
    }

    static GameObject CreateSpriteObject(string name, Scene scene, Vector3 position, Sprite sprite)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add walking red character");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = position;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 10;
        return go;
    }

    static SpriteRenderer CreateChildSprite(Transform parent, string name, Vector3 localPosition, Sprite sprite)
    {
        var child = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(child, "Add walking red character");
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 10;
        return renderer;
    }

    static Sprite LoadTileSprite(int index)
    {
        var path = $"{SpriteFolder}/tile_{index:0000}.png";
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
                return sprite;
        }

        Debug.LogWarning($"Kırmızı karakter sprite'ı bulunamadı: {path}");
        return null;
    }

    static IEnumerable<Scene> EditableScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.IsValid() || !scene.isLoaded)
                continue;
            if (string.IsNullOrEmpty(scene.path) || !scene.path.EndsWith(".unity"))
                continue;
            yield return scene;
        }
    }

    static bool TryParseTileIndex(string spriteName, out int index)
    {
        index = -1;
        if (string.IsNullOrEmpty(spriteName))
            return false;

        const string mapPrefix = "tilemap_";
        const string tilePrefix = "tile_";
        string digits;
        if (spriteName.StartsWith(mapPrefix))
            digits = spriteName.Substring(mapPrefix.Length);
        else if (spriteName.StartsWith(tilePrefix))
            digits = spriteName.Substring(tilePrefix.Length);
        else
            return false;

        int end = 0;
        while (end < digits.Length && char.IsDigit(digits[end]))
            end++;
        if (end == 0)
            return false;

        return int.TryParse(digits.Substring(0, end), out index);
    }

    static bool IsWalker(int index)
    {
        return index >= 90 && index <= 93;
    }

    struct Hit
    {
        public Tilemap Map;
        public Vector3Int Cell;
        public int Index;
    }
}
