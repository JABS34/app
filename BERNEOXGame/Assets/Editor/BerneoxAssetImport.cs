using System;
using System.Collections.Generic;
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
    // The same for a zombie, some nine metres away. It never disappears: it has to be seen coming.
    private const float SimpleBodyHeight = 0.16f;

    public override uint GetVersion() => 9;

    // The .meta files of this art only carry their identifier. For what they leave out, Unity 6000.6 does not take the
    // values of a new file but older ones: pictures as cubes, sounds that are not read beforehand. So whatever
    // matters is written here, even when it looks like the usual value.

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
        importer.useFileScale = true;
        importer.indexFormat = ModelImporterIndexFormat.Auto;
        importer.importNormals = ModelImporterNormals.Import;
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
        if (!assetPath.StartsWith(Root)) return;
        SkinnedMeshRenderer[] skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        // Nothing here blurs with the movement, so nobody needs to know where each vertex was before.
        foreach (SkinnedMeshRenderer skin in skins) skin.skinnedMotionVectors = false;
        LODGroup group = model.GetComponent<LODGroup>();
        if (Path.GetFileName(assetPath).StartsWith("Zombie_"))
        {
            // Two skins over the same bones: only the one that is seen is bent and drawn.
            SkinnedMeshRenderer fine = Array.Find(skins, s => s.name.EndsWith("_LOD0")), simple = Array.Find(skins, s => s.name.EndsWith("_LOD1"));
            if (fine == null || simple == null)
            {
                Debug.LogWarning(assetPath + " no trae sus dos pieles, _LOD0 y _LOD1.");
                return;
            }
            if (group == null) group = model.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(SimpleBodyHeight, new Renderer[] { fine }), new LOD(0f, new Renderer[] { simple }) });
            group.RecalculateBounds();
            return;
        }
        if (group == null) return;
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
        settings.preloadAudioData = !loop;
        importer.defaultSampleSettings = settings;
    }

    /// <summary>Pictures that the game would not find, because they did not arrive as a flat picture or as a drawing of the interface.</summary>
    public static List<string> BadPictures()
    {
        var bad = new List<string>();
        foreach (string id in AssetDatabase.FindAssets("t:Texture", new[] { Root.TrimEnd('/'), IconRoot.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id);
            if (!path.EndsWith(".png")) continue;
            bool drawing = path.StartsWith(Root + "Logo/") || path.StartsWith(Root + "Icons/");
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null || drawing && AssetDatabase.LoadAssetAtPath<Sprite>(path) == null) bad.Add(path);
        }
        return bad;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath.StartsWith(IconRoot))
        {
            // Unity scales these for each launcher when it builds, so they stay as they were drawn.
            TextureImporter drawing = (TextureImporter)assetImporter;
            drawing.textureShape = TextureImporterShape.Texture2D;
            drawing.npotScale = TextureImporterNPOTScale.None;
            drawing.mipmapEnabled = false;
            drawing.alphaIsTransparency = true;
            drawing.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        if (!assetPath.StartsWith(Root)) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.Texture2D;
        bool logo = assetPath.StartsWith(Root + "Logo/"), icon = logo || assetPath.StartsWith(Root + "Icons/");
        importer.wrapMode = (assetPath.Contains("ForestFloor") || assetPath.Contains("Ground_Grain")) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        // The grain and the relief hold amounts and not colours, so they must arrive as they were painted.
        if (assetPath.EndsWith("_Grain.png") || assetPath.EndsWith("_Surface.png")) importer.sRGBTexture = false;
        if (assetPath.EndsWith("_Normal.png")) importer.textureType = TextureImporterType.NormalMap;
        // The logo is drawn at about its own size, so smaller copies of it would only take memory.
        importer.mipmapEnabled = !logo;
        if (logo) importer.npotScale = TextureImporterNPOTScale.None;
        // The joystick and the frame of the map take a good part of the screen; the rest are drawn small.
        bool picture = Path.GetFileName(assetPath).StartsWith("pic_"), large = picture || Path.GetFileName(assetPath).StartsWith("hud_");
        importer.maxTextureSize = large ? 512 : icon && !logo ? 256 : assetPath.Contains("Props_") ? 2048 : 1024;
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
