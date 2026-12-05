using UnityEditor;

// The game reads the free models' vertices in code (to split and resize them),
// so their meshes must stay readable in builds too (WebGL included).
public class ThirdPartyModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/ThirdParty/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.isReadable = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.None; // we use our own materials
    }
}
