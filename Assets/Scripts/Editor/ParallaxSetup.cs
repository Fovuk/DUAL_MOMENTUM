using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Adds two empty parallax tilemaps under each level grid so they can be painted.
/// </summary>
[InitializeOnLoad]
static class ParallaxSetup
{
    const string SessionKey = "DUAL_MOMENTUM.ParallaxLayersReady";
    const string MaterialPath = "Assets/Resources/ParallaxFade.mat";

    static ParallaxSetup()
    {
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Tools/Add Parallax Tilemaps")]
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

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            EditorApplication.delayCall += Run;
            return;
        }

        var opened = new System.Collections.Generic.List<Scene>();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("Main_Menu.unity"))
                    continue;

                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded)
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    opened.Add(scene);
                }

                if (AddLayers(scene, material))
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

    static bool AddLayers(Scene scene, Material material)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return false;

        bool changed = false;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Grid>() == null)
                continue;

            changed |= Ensure(root.transform, "Parallax Near", 0.62f, 0.72f, -8, material);
            changed |= Ensure(root.transform, "Parallax Far", 0.28f, 0.34f, -16, material);
        }

        return changed;
    }

    static bool Ensure(Transform grid, string name, float factor, float alpha, int sortingOrder, Material material)
    {
        for (int i = 0; i < grid.childCount; i++)
        {
            if (grid.GetChild(i).name == name)
                return false;
        }

        var go = new GameObject(name);
        go.transform.SetParent(grid, false);
        go.transform.SetAsFirstSibling();
        var map = go.AddComponent<Tilemap>();
        map.color = Color.white;
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = sortingOrder;
        renderer.mode = TilemapRenderer.Mode.Chunk;

        var layer = go.AddComponent<ParallaxLayer>();
        var serialized = new SerializedObject(layer);
        serialized.FindProperty("parallaxFactor").floatValue = factor;
        serialized.FindProperty("alpha").floatValue = alpha;
        serialized.FindProperty("sortingOrder").intValue = sortingOrder;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }
}
