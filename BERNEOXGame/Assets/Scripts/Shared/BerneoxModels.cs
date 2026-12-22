using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads the art exported from Blender. Every caller keeps a simple fallback, so the game
/// stays playable if a model or material is missing from the project.
/// </summary>
public static class BerneoxModels
{
    private const string ModelFolder = "BERNEOX/Models/";
    private const string MaterialFolder = "BERNEOX/Materials/";

    private static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        Models.Clear();
        Materials.Clear();
    }

    public static bool Has(string name) => Load(name) != null;

    /// <summary>Creates a model as a child with the shared atlas material, or reports that it does not exist.</summary>
    public static bool TrySpawn(string name, Transform parent, out GameObject model, string material = "Props")
    {
        model = null;
        GameObject source = Load(name);
        if (source == null) return false;
        model = Object.Instantiate(source, parent, false);
        model.name = name;
        Material shared = GetMaterial(material);
        if (shared != null)
            foreach (Renderer item in model.GetComponentsInChildren<Renderer>(true)) item.sharedMaterial = shared;
        return true;
    }

    /// <summary>
    /// Creates a rigged character under a pivot. Clips also write on the root of the model, so callers
    /// must place, turn and scale the pivot instead.
    /// </summary>
    public static bool TrySpawnCharacter(string name, Transform parent, out Transform pivot, out Animation player)
    {
        pivot = null;
        player = null;
        if (!Has(name)) return false;
        pivot = new GameObject(name + " Pivot").transform;
        pivot.SetParent(parent, false);
        TrySpawn(name, pivot, out GameObject model);
        if (!model.TryGetComponent(out player)) player = model.AddComponent<Animation>();
        player.playAutomatically = false;
        foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(ModelFolder + name))
        {
            // Blender exports "Armature|Walk"; the editor also lists hidden "__preview__" copies.
            if (clip.name.StartsWith("__preview__", System.StringComparison.Ordinal)) continue;
            player.AddClip(clip, clip.name.Substring(clip.name.LastIndexOf('|') + 1));
        }
        return true;
    }

    public static Material GetMaterial(string name)
    {
        if (Materials.TryGetValue(name, out Material material)) return material;
        material = Resources.Load<Material>(MaterialFolder + name);
        if (material == null) Debug.LogWarning("Falta el material " + name + " en Resources/" + MaterialFolder);
        Materials[name] = material;
        return material;
    }

    /// <summary>A box without collider, used by the fallbacks and by world-space markers.</summary>
    public static Transform CreateBox(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        Object.Destroy(box.GetComponent<Collider>());
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        if (material != null) box.GetComponent<Renderer>().sharedMaterial = material;
        return box.transform;
    }

    private static GameObject Load(string name)
    {
        if (Models.TryGetValue(name, out GameObject source)) return source;
        source = Resources.Load<GameObject>(ModelFolder + name);
        Models[name] = source;
        return source;
    }
}
