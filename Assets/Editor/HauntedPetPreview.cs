using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Shows the egg device in the Scene and Game views WITHOUT pressing Play.
// The game builds everything from code, so in edit mode the scene is just one "Game" object.
// This script asks HauntedPetGame to build a copy under "PREVIEW (edit mode only)".
// That copy is never saved, never goes into a build, and is removed before Play starts,
// so Play mode works exactly as before.
[InitializeOnLoad]
public static class HauntedPetPreview
{
    const string RootName = "PREVIEW (edit mode only)";

    static HauntedPetPreview()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorSceneManager.sceneOpened += (s, m) => Rebuild();
        EditorApplication.delayCall += Rebuild; // after scripts reload
    }

    [MenuItem("Haunted Pet/Refresh Preview")]
    public static void Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Remove();
        var game = Object.FindFirstObjectByType<HauntedPetGame>();
        if (game == null) return;

        // Already baked into real scene objects: no preview copy, just show the title on its screen.
        var baked = Object.FindFirstObjectByType<DeviceRefs>();
        if (baked != null)
        {
            try { game.PaintBakedScreen(baked); }
            catch (System.Exception e) { Debug.LogWarning("Haunted Pet screen preview failed: " + e.Message); }
            SceneView.RepaintAll();
            return;
        }

        var root = new GameObject(RootName);
        try { game.BuildEditPreview(root.transform); }
        catch (System.Exception e) { Debug.LogWarning("Haunted Pet preview failed: " + e.Message); }

        // never save these objects into the scene or a build
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        SceneView.RepaintAll();
    }

    static void Remove()
    {
        // find every preview root (also ones left over from before a script reload)
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go != null && go.name == RootName && go.transform.parent == null && !EditorUtility.IsPersistent(go))
                Object.DestroyImmediate(go);
    }

    static void OnPlayMode(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.ExitingEditMode) Remove();
        else if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Rebuild;
    }
}
