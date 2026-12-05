using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Haunted Pet > Bake Device Into Scene
// Turns the code-built camera, egg device and background into REAL objects saved in the scene.
// Meshes, materials and textures that only existed in memory are saved under Assets/Generated/.
// After baking you can move / scale / recolor things in the Scene view and the game uses them.
public static class HauntedPetBake
{
    const string GenDir = "Assets/Generated";

    [MenuItem("Haunted Pet/Bake Device Into Scene")]
    public static void BakeMenu()
    {
        if (Object.FindFirstObjectByType<DeviceRefs>() != null &&
            !EditorUtility.DisplayDialog("Haunted Pet", "The device is already baked into this scene.\nBake again? Your changes to the old one will be lost.", "Bake again", "Cancel"))
            return;
        Bake(true);
    }

    public static void Bake(bool replaceOld)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var game = Object.FindFirstObjectByType<HauntedPetGame>();
        if (game == null) { Debug.LogError("Haunted Pet: no HauntedPetGame in the open scene. Run Haunted Pet > 1. Set Up Scene first."); return; }

        // remove an old bake (and the edit-mode preview)
        if (replaceOld)
            foreach (var old in Object.FindObjectsByType<DeviceRefs>(FindObjectsSortMode.None))
            {
                if (old.cam != null) Object.DestroyImmediate(old.cam.gameObject);
                if (old.background != null) Object.DestroyImmediate(old.background.gameObject);
                Object.DestroyImmediate(old.gameObject);
            }
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go != null && go.name == "PREVIEW (edit mode only)" && go.transform.parent == null && !EditorUtility.IsPersistent(go))
                Object.DestroyImmediate(go);

        // build everything once, then take it out of the temporary parent
        var temp = new GameObject("tmp");
        game.BuildEditPreview(temp.transform);
        var parts = new List<Transform>();
        foreach (Transform t in temp.transform) parts.Add(t);
        foreach (var t in parts) t.SetParent(null, true);
        Object.DestroyImmediate(temp);

        Transform camT = parts.Find(t => t.GetComponent<Camera>() != null);
        Transform device = parts.Find(t => t.name == "Device");
        Transform bg = parts.Find(t => t.name == "Background");

        // save meshes / materials / textures that only live in memory
        foreach (var dir in new[] { GenDir, GenDir + "/Meshes", GenDir + "/Materials", GenDir + "/Textures" })
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(dir).Replace('\\', '/'), System.IO.Path.GetFileName(dir));
        var screenR = device.Find("Body/Screen").GetComponent<Renderer>();
        var savedMats = new Dictionary<Material, Material>();
        foreach (var t in parts)
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer) { SaveMats(r, savedMats, screenR); continue; }
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && !EditorUtility.IsPersistent(mf.sharedMesh))
                {
                    var m = mf.sharedMesh;
                    AssetDatabase.CreateAsset(m, Unique(GenDir + "/Meshes/" + Safe(r.name) + ".asset"));
                }
                SaveMats(r, savedMats, screenR);
            }

        // the references the game needs
        var refs = device.gameObject.AddComponent<DeviceRefs>();
        refs.cam = camT.GetComponent<Camera>();
        refs.background = bg.GetComponent<Renderer>();
        refs.body = device.Find("Body");
        refs.wingL = device.Find("WingL");
        refs.wingR = device.Find("WingR");
        refs.screen = screenR;
        for (int i = 0; i < 3; i++) refs.buttons[i] = device.Find("Body/Button" + i);
        refs.shell = device.Find("Body/Shell").GetComponent<Renderer>();

        AssetDatabase.SaveAssets();
        var scene = game.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = device.gameObject;
        HauntedPetPreview.Rebuild(); // paints the title on the baked screen
        Debug.Log("Haunted Pet: device baked into the scene. Move / scale / recolor it freely; the game will use it.");
    }

    static void SaveMats(Renderer r, Dictionary<Material, Material> saved, Renderer screenR)
    {
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            var m = mats[i];
            if (m == null || EditorUtility.IsPersistent(m)) continue;
            if (!saved.TryGetValue(m, out var asset))
            {
                var tex = m.HasProperty("_MainTex") ? m.mainTexture as Texture2D : null;
                if (r == screenR) m.mainTexture = null; // the game draws this one every frame
                else if (tex != null && !EditorUtility.IsPersistent(tex))
                    AssetDatabase.CreateAsset(tex, Unique(GenDir + "/Textures/" + Safe(r.name) + ".asset"));
                AssetDatabase.CreateAsset(m, Unique(GenDir + "/Materials/" + Safe(r.name) + ".mat"));
                saved[m] = asset = m;
            }
            mats[i] = asset;
        }
        r.sharedMaterials = mats;
    }

    static string Safe(string s) { foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Replace(' ', '_'); }
    static string Unique(string path) => AssetDatabase.GenerateUniqueAssetPath(path);
}
