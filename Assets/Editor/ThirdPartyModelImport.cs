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

    // Kenney sparkle textures are 512px; the click sparkles are tiny, so keep them small in the build.
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/ThirdParty/KenneyParticlePack/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = 128;
        ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
}
