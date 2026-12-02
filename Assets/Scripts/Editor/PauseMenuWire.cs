using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports the Lucid control icons as whole sprites and assigns them on the camera prefab.
/// </summary>
[InitializeOnLoad]
static class PauseMenuWire
{
    const string SessionKey = "DUAL_MOMENTUM.PauseIconsWired.Music";
    const string PrefabPath = "Assets/Prefabs/MainCamera.prefab";
    const string IconFolder = "Assets/Lucid-V1.2/Lucid V1.2/PNG/Flat/64";

    static PauseMenuWire()
    {
        EditorApplication.delayCall += Wire;
    }

    static void Wire()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Wire;
            return;
        }

        var pause = LoadIcon("Pause.png");
        var play = LoadIcon("Play.png");
        var backward = LoadIcon("Backward.png");
        var forward = LoadIcon("Forward.png");
        var home = LoadIcon("Home.png");
        var speakerQuiet = LoadIcon("Speaker-1.png");
        var speakerLoud = LoadIcon("Speaker-0.png");
        var speakerMuted = LoadIcon("Speaker-Crossed.png");
        if (pause == null || play == null || backward == null || forward == null || home == null)
            return;

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var menu = root.GetComponent<PauseMenu>();
        if (menu == null)
            menu = root.AddComponent<PauseMenu>();

        var serialized = new SerializedObject(menu);
        serialized.FindProperty("pauseSprite").objectReferenceValue = pause;
        serialized.FindProperty("playSprite").objectReferenceValue = play;
        serialized.FindProperty("backwardSprite").objectReferenceValue = backward;
        serialized.FindProperty("forwardSprite").objectReferenceValue = forward;
        serialized.FindProperty("homeSprite").objectReferenceValue = home;
        if (speakerQuiet != null)
            serialized.FindProperty("speakerQuietSprite").objectReferenceValue = speakerQuiet;
        if (speakerLoud != null)
            serialized.FindProperty("speakerLoudSprite").objectReferenceValue = speakerLoud;
        if (speakerMuted != null)
            serialized.FindProperty("speakerMutedSprite").objectReferenceValue = speakerMuted;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        SessionState.SetBool(SessionKey, true);
    }

    static Sprite LoadIcon(string fileName)
    {
        var path = IconFolder + "/" + fileName;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
