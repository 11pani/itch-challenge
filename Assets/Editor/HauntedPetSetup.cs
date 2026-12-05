using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Haunted Pet > 1. Set Up Scene   (makes Assets/Scenes/HauntedPet.unity)
//       Haunted Pet > 2. Build WebGL    (builds to Builds/WebGL, ready to zip for itch.io)
public static class HauntedPetSetup
{
    const string ScenePath = "Assets/Scenes/HauntedPet.unity";

    [MenuItem("Haunted Pet/1. Set Up Scene")]
    public static void SetupScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Game");
        go.AddComponent<HauntedPetGame>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        ApplySettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Haunted Pet: scene ready. Press Play!");
    }

    [MenuItem("Haunted Pet/2. Build WebGL")]
    public static void BuildWebGL()
    {
        if (!System.IO.File.Exists(ScenePath)) SetupScene();
        ApplySettings();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });
        Debug.Log("Haunted Pet WebGL build: " + report.summary.result);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorUtility.RevealInFinder("Builds/WebGL/index.html");
    }

    static void ApplySettings()
    {
        PlayerSettings.productName = "Haunted Pet";
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 600;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // works on itch.io without server setup
        PlayerSettings.runInBackground = true;
    }
}
