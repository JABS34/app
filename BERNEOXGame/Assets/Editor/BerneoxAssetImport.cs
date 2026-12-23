using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import rules for the art under Resources/BERNEOX, so that the files exported from Blender
/// need no manual settings. The sources and export steps are in the art folder of the repository.
/// </summary>
public sealed class BerneoxAssetImport : AssetPostprocessor
{
    private const string Root = "Assets/Resources/BERNEOX/";
    private const string IconRoot = "Assets/Art/Icon/";

    // Share of the screen height at which a tree changes to its simple version and then disappears in the fog.
    private const float SimpleTreeHeight = 0.18f;
    private const float HiddenTreeHeight = 0.055f;

    public override uint GetVersion() => 6;

    private bool IsRigged
    {
        get
        {
            string name = Path.GetFileName(assetPath);
            return name.StartsWith("Survivor") || name.StartsWith("Zombie_") || name.StartsWith("Animal_");
        }
    }

    /// <summary>Plants and trees are joined into larger meshes when a run begins, so the game must read them.</summary>
    private bool IsJoined
    {
        get
        {
            string name = Path.GetFileName(assetPath);
            return name.StartsWith("Plant_") || name.StartsWith("Tree_Pine") || name.StartsWith("Bush_");
        }
    }

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importTangents = ModelImporterTangents.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importBlendShapes = false;
        importer.isReadable = IsJoined;
        importer.animationType = IsRigged ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
        importer.importAnimation = IsRigged;
        if (IsRigged) importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
    }

    private void OnPostprocessModel(GameObject model)
    {
        if (!assetPath.StartsWith(Root) || !model.TryGetComponent(out LODGroup group)) return;
        LOD[] levels = group.GetLODs();
        if (levels.Length != 2) return;
        levels[0].screenRelativeTransitionHeight = SimpleTreeHeight;
        levels[1].screenRelativeTransitionHeight = HiddenTreeHeight;
        group.SetLODs(levels);
    }

    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Root)) return;
        AudioImporter importer = (AudioImporter)assetImporter;
        string name = Path.GetFileName(assetPath);
        bool loop = name.StartsWith("Music_") || name.StartsWith("Ambience_");
        importer.loadInBackground = loop;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        // Loops are read little by little; effects stay ready in memory so they answer at once.
        settings.loadType = loop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        settings.quality = 0.55f;
        importer.defaultSampleSettings = settings;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath.StartsWith(IconRoot))
        {
            // Unity scales these for each launcher when it builds, so they stay as they were drawn.
            TextureImporter drawing = (TextureImporter)assetImporter;
            drawing.npotScale = TextureImporterNPOTScale.None;
            drawing.mipmapEnabled = false;
            drawing.alphaIsTransparency = true;
            drawing.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        if (!assetPath.StartsWith(Root)) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        bool logo = assetPath.StartsWith(Root + "Logo/"), icon = logo || assetPath.StartsWith(Root + "Icons/");
        importer.wrapMode = (assetPath.Contains("ForestFloor") || assetPath.Contains("Ground_Grain")) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        // The grain holds amounts and not colours, so it must arrive as it was painted.
        if (assetPath.EndsWith("_Grain.png")) importer.sRGBTexture = false;
        if (assetPath.EndsWith("_Normal.png")) importer.textureType = TextureImporterType.NormalMap;
        // The logo is drawn at about its own size, so smaller copies of it would only take memory.
        importer.mipmapEnabled = !logo;
        if (logo) importer.npotScale = TextureImporterNPOTScale.None;
        bool picture = Path.GetFileName(assetPath).StartsWith("pic_");
        importer.maxTextureSize = picture ? 512 : icon && !logo ? 256 : assetPath.Contains("Props_") ? 2048 : 1024;
        if (icon)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
        }
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Android",
            overridden = true,
            maxTextureSize = importer.maxTextureSize,
            format = picture ? TextureImporterFormat.ASTC_5x5 : icon ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6
        });
    }
}
