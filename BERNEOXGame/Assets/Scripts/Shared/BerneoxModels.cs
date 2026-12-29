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
    private static readonly Dictionary<(Color Color, bool Whole), Material> Dyes = new Dictionary<(Color Color, bool Whole), Material>();
    private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
    private static readonly Dictionary<string, List<(AnimationClip, string)>> Clips = new Dictionary<string, List<(AnimationClip, string)>>();
    private static readonly Dictionary<(string Model, string Part), Mesh> Parts = new Dictionary<(string Model, string Part), Mesh>();

    // What each painted material becomes on a device, or in an editor, that cannot run its shader.
    private static readonly Dictionary<string, string> PlainMaterials = new Dictionary<string, string>
    {
        { "Props", "Props_Basic" }, { "Body", "Props_Basic" }, { "Dyed", "Props_Basic" }, { "Leaves", "Leaves_Basic" }, { "Road", "Road_Basic" }, { "Ground", "ForestFloor" },
        { "Land", "HubMatte" }, { "Water", "HubMatte" }, { "Sky", null }, { "Spark", null }
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => Forget();

    /// <summary>Lets go of everything it kept at hand. What is on the screen stays; the rest is read again when needed.</summary>
    public static void Forget()
    {
        Models.Clear();
        Materials.Clear();
        Dyes.Clear();
        Meshes.Clear();
        Parts.Clear();
        Clips.Clear();
    }

    public static bool Has(string name) => Load(name) != null;

    /// <summary>
    /// Creates a model as a child with the shared atlas, or reports that it does not exist. Leaves are
    /// drawn from both sides, and bodies have a soft edge light that separates them from the forest.
    /// </summary>
    public static bool TrySpawn(string name, Transform parent, out GameObject model, string material = null)
    {
        model = null;
        GameObject source = Load(name);
        if (source == null) return false;
        model = Object.Instantiate(source, parent, false);
        model.name = name;
        Material shared = GetMaterial(material ?? MaterialFor(name));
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
        foreach ((AnimationClip clip, string title) in GetClips(name)) player.AddClip(clip, title);
        return true;
    }

    /// <summary>The clips of a character with their short names.</summary>
    public static List<(AnimationClip Clip, string Title)> GetClips(string name)
    {
        if (Clips.TryGetValue(name, out List<(AnimationClip Clip, string Title)> clips)) return clips;
        Clips[name] = clips = new List<(AnimationClip Clip, string Title)>();
        foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(ModelFolder + name))
        {
            // Blender exports "Armature|Walk"; the editor also lists hidden "__preview__" copies.
            string title = clip.name;
            if (!title.StartsWith("__preview__", System.StringComparison.Ordinal)) clips.Add((clip, title.Substring(title.LastIndexOf('|') + 1)));
        }
        return clips;
    }

    /// <summary>Shape of a model, to join many copies into one. The simple version is the one trees use far away.</summary>
    public static Mesh GetMesh(string name, bool simple = false)
    {
        string key = simple ? name + "_LOD1" : name;
        if (Meshes.TryGetValue(key, out Mesh mesh)) return mesh;
        GameObject source = Load(name);
        if (source != null)
            foreach (MeshFilter part in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh == null) mesh = part.sharedMesh;
                if (part.name.EndsWith(simple ? "_LOD1" : "_LOD0", System.StringComparison.Ordinal)) mesh = part.sharedMesh;
            }
        Meshes[key] = mesh;
        return mesh;
    }

    /// <summary>Shape of a limb that can come off a zombie, or null when that body stays in one piece.</summary>
    public static Mesh GetPart(string model, string part)
    {
        if (!Parts.TryGetValue((model, part), out Mesh mesh))
        {
            GameObject source = Load("Parts_" + model);
            if (source != null)
                foreach (MeshFilter piece in source.GetComponentsInChildren<MeshFilter>(true))
                    if (piece.name.EndsWith("_" + part, System.StringComparison.Ordinal)) mesh = piece.sharedMesh;
            Parts[(model, part)] = mesh;
        }
        return mesh;
    }

    /// <summary>
    /// A material from Resources. When its shader cannot run here the plain version is returned,
    /// which may be none for effects that the game can do without.
    /// </summary>
    public static Material GetMaterial(string name)
    {
        if (Materials.TryGetValue(name, out Material material)) return material;
        material = Resources.Load<Material>(MaterialFolder + name);
        if (material == null) Debug.LogWarning("Falta el material " + name + " en Resources/" + MaterialFolder);
        else if (PlainMaterials.TryGetValue(name, out string plain) && !CanDraw(material.shader))
        {
            Debug.LogWarning("El shader del material " + name + " no funciona aquí; se usa la versión sencilla.");
            material = plain == null ? null : GetMaterial(plain);
        }
        Materials[name] = material;
        return material;
    }

    /// <summary>Another colour for a model that is already in the scene, with the same light and the same folds.</summary>
    /// <param name="whole">Everything, as with a flame, or only what is violet, which is the jacket of the survivor.</param>
    public static void Dye(Component body, Color color, bool whole)
    {
        Material shared = GetMaterial("Dyed");
        // The plain version of the shader does not know how: the model stays as it was.
        if (shared == null || !shared.HasProperty("_Dye")) return;
        color.a = whole ? 1f : 0f;
        // One for each colour: trying them all on again and again does not leave any behind.
        if (!Dyes.TryGetValue((color, whole), out Material dyed) || dyed == null)
        {
            dyed = Dyes[(color, whole)] = new Material(shared);
            dyed.SetColor("_Dye", color);
            if (whole) dyed.SetFloat("_Rim", 0f);
        }
        foreach (Renderer view in body.GetComponentsInChildren<Renderer>(true)) view.sharedMaterial = dyed;
    }

    /// <summary>Back to the colours of its atlas.</summary>
    public static void Undye(Component body, string model)
    {
        Material own = GetMaterial(MaterialFor(model));
        if (own != null) foreach (Renderer view in body.GetComponentsInChildren<Renderer>(true)) view.sharedMaterial = own;
    }

    private static string MaterialFor(string model)
    {
        if (model.StartsWith("Road_", System.StringComparison.Ordinal)) return "Road";
        if (model.StartsWith("Tree_", System.StringComparison.Ordinal) || model.StartsWith("Plant_", System.StringComparison.Ordinal)
            || model.StartsWith("Bush_", System.StringComparison.Ordinal)) return "Leaves";
        return model.StartsWith("Survivor", System.StringComparison.Ordinal) || model.StartsWith("Zombie_", System.StringComparison.Ordinal)
            || model.StartsWith("Animal_", System.StringComparison.Ordinal) ? "Body" : "Props";
    }

    private static bool CanDraw(Shader shader)
    {
        if (shader == null || !shader.isSupported) return false;
#if UNITY_EDITOR
        if (UnityEditor.ShaderUtil.ShaderHasError(shader)) return false;
#endif
        return true;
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
