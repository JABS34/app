using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The small 3D scene behind the catalog. It shows the selected game.</summary>
public sealed class HubStage : MonoBehaviour
{
    private static readonly Vector3 ShowcasePosition = new Vector3(0f, 0.72f, 0f);

    private readonly Dictionary<string, Transform> showcases = new Dictionary<string, Transform>();
    private Camera view;
    private Material ground;
    private Transform current;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Light key;
    private float time;

    public void Build()
    {
        view = Camera.main;
        if (view == null)
        {
            GameObject cameraObject = new GameObject("BERNEOX Hub Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            view = cameraObject.GetComponent<Camera>();
        }
        view.clearFlags = CameraClearFlags.SolidColor;
        view.orthographic = false;
        view.fieldOfView = 40f;
        view.nearClipPlane = 0.1f;
        view.farClipPlane = 60f;
        // Aimed below the ground line: the interface covers the lower half of the screen.
        view.transform.position = new Vector3(0f, 1.5f, -9f);
        view.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -1.5f, 9f));

        key = new GameObject("Hub Key Light", typeof(Light)).GetComponent<Light>();
        key.type = LightType.Directional;
        key.shadows = LightShadows.None;
        key.transform.rotation = Quaternion.Euler(34f, -28f, 0f);

        ground = MakeMaterial("Hub Ground", Hex("2B2145"));
        CreatePrimitive(PrimitiveType.Cylinder, "Ground", transform, new Vector3(0f, -0.1f, 3f), new Vector3(26f, 0.1f, 26f), ground);
        Material moon = MakeMaterial("Hub Moon", Hex("EFEAFA"), Hex("8F7FC0"));
        CreatePrimitive(PrimitiveType.Sphere, "Moon", transform, new Vector3(1.9f, 4.9f, 12f), Vector3.one * 1.7f, moon);
        Material foliage = MakeMaterial("Hub Fir", Hex("3A3560"));
        Material bark = MakeMaterial("Hub Bark", Hex("4A3A55"));
        CreateTree(new Vector3(-2.7f, 0f, 5.4f), 3.1f, 0, foliage, bark);
        CreateTree(new Vector3(3.1f, 0f, 6f), 3.4f, 1, foliage, bark);
        CreateTree(new Vector3(-0.6f, 0f, 9f), 3.2f, 2, foliage, bark);
        CreateTree(new Vector3(-4.6f, 0f, 9.6f), 3.6f, 1, foliage, bark);
        CreateTree(new Vector3(4.9f, 0f, 10.4f), 3.8f, 0, foliage, bark);

        showcases["zombie"] = CreateSurvivalScene(transform);
        showcases["reflex"] = CreateReflexModel(transform, ShowcasePosition);
        showcases["memory"] = CreateMemoryModel(transform, ShowcasePosition);
        showcases["trivia"] = CreateTriviaModel(transform, ShowcasePosition);
        showcases["choices"] = CreateChoiceModel(transform, ShowcasePosition);
    }

    public void ApplyTheme(Color background, bool dark)
    {
        view.backgroundColor = background;
        ground.color = Hex(dark ? "2B2145" : "B9A9DC");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = background;
        RenderSettings.fogStartDistance = 9f;
        RenderSettings.fogEndDistance = 24f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = dark ? Hex("4A4270") : Hex("9C90BE");
        key.color = dark ? Hex("CBBEFF") : Color.white;
        key.intensity = dark ? 1.25f : 1.1f;
    }

    public void Show(string game)
    {
        foreach (KeyValuePair<string, Transform> entry in showcases) entry.Value.gameObject.SetActive(entry.Key == game);
        if (!showcases.TryGetValue(game, out current)) return;
        restPosition = current.localPosition;
        restRotation = current.localRotation;
    }

    private void Update()
    {
        if (current == null) return;
        if (BerneoxPreferences.ReducedMotion)
        {
            current.localPosition = restPosition;
            current.localRotation = restRotation;
            return;
        }
        time += Time.unscaledDeltaTime;
        // The survivor stands on the ground and breathes with its own clip; the symbols float.
        if (current == showcases["zombie"]) return;
        current.localPosition = restPosition + Vector3.up * Mathf.Sin(time * 1.2f) * 0.05f;
        current.localRotation = restRotation * Quaternion.Euler(0f, Mathf.Sin(time * 0.5f) * 14f, 0f);
    }

    private void OnDisable() => RenderSettings.fog = false;

    private static Transform CreateSurvivalScene(Transform world)
    {
        Transform rig = new GameObject("Zombie Survival Showcase").transform;
        rig.SetParent(world, false);
        if (AddCharacter(rig, "Survivor", new Vector3(0f, 0f, -0.4f), 168f, 1f))
        {
            AddCharacter(rig, "Zombie_Walker", new Vector3(-1.35f, 0f, 2.6f), 160f, 1f);
            AddCharacter(rig, "Zombie_Brute", new Vector3(1.3f, 0f, 3.1f), 196f, 1.1f);
        }
        else
        {
            Material body = MakeMaterial("Zombie Body", Hex("6D8570"));
            Material detail = MakeMaterial("Zombie Head", Hex("9AAE92"));
            Material eyes = MakeMaterial("Zombie Eyes", Hex("D9F2CC"), Hex("9DCB82"));
            CreateZombie(rig, new Vector3(0f, 1f, 0f), body, detail, eyes);
        }
        Light lantern = new GameObject("Lantern", typeof(Light)).GetComponent<Light>();
        lantern.transform.SetParent(rig, false);
        lantern.transform.localPosition = new Vector3(0.7f, 1.3f, -1.6f);
        lantern.type = LightType.Point;
        lantern.color = BerneoxPalette.Lantern;
        lantern.intensity = 3.2f;
        lantern.range = 5f;
        return rig;
    }

    private static bool AddCharacter(Transform parent, string model, Vector3 position, float yaw, float scale)
    {
        if (!BerneoxModels.TrySpawnCharacter(model, parent, out Transform pivot, out Animation player)) return false;
        pivot.localPosition = position;
        pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        pivot.localScale = Vector3.one * scale;
        AnimationState idle = player["Idle"];
        if (idle == null) return true;
        idle.wrapMode = WrapMode.Loop;
        if (BerneoxPreferences.ReducedMotion) idle.speed = 0f;
        player.Play("Idle");
        return true;
    }

    private void CreateTree(Vector3 position, float height, int variant, Material foliage, Material bark)
    {
        Transform tree = new GameObject("Fir").transform;
        tree.SetParent(transform, false);
        tree.localPosition = position;
        if (BerneoxModels.TrySpawn("Tree_Pine_" + (char)('A' + variant), tree, out _)) return;
        CreatePrimitive(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0f, height * 0.12f, 0f), new Vector3(0.18f, height * 0.12f, 0.18f), bark);
        CreateCone(tree, "Boughs", new Vector3(0f, height * 0.6f, 0f), new Vector3(height * 0.52f, height * 0.85f, height * 0.52f), foliage);
    }

    private static Color Hex(string html) => BerneoxPalette.Hex(Convert.ToInt32(html, 16));

    private static Material MakeMaterial(string name, Color color, Color? emission = null)
    {
        // Copies of project materials: the build only keeps the shader variants that some asset uses.
        Material material = new Material(BerneoxModels.GetMaterial(emission.HasValue ? "HubGlow" : "HubMatte")) { name = name, color = color };
        if (emission.HasValue) material.SetColor("_EmissionColor", emission.Value);
        return material;
    }

    private static Transform CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return go.transform;
    }

    private static Transform CreateZombie(Transform world, Vector3 position, Material body, Material detail, Material eyes)
    {
        Transform rig = new GameObject("Stylized Zombie Silhouette").transform;
        rig.SetParent(world, false);
        rig.localPosition = position;
        CreatePrimitive(PrimitiveType.Capsule, "Zombie Torso", rig, new Vector3(0f, 0.05f, 0f), new Vector3(0.62f, 0.88f, 0.48f), body);
        CreatePrimitive(PrimitiveType.Sphere, "Zombie Head", rig, new Vector3(0f, 0.86f, 0f), new Vector3(0.48f, 0.45f, 0.42f), detail);
        CreatePrimitive(PrimitiveType.Capsule, "Zombie Left Arm", rig, new Vector3(-0.43f, 0.22f, 0f), new Vector3(0.17f, 0.48f, 0.17f), body).localRotation = Quaternion.Euler(0f, 0f, -34f);
        CreatePrimitive(PrimitiveType.Capsule, "Zombie Right Arm", rig, new Vector3(0.43f, 0.22f, 0f), new Vector3(0.17f, 0.5f, 0.17f), body).localRotation = Quaternion.Euler(0f, 0f, 37f);
        CreatePrimitive(PrimitiveType.Capsule, "Zombie Left Leg", rig, new Vector3(-0.19f, -0.63f, 0f), new Vector3(0.19f, 0.42f, 0.21f), detail);
        CreatePrimitive(PrimitiveType.Capsule, "Zombie Right Leg", rig, new Vector3(0.19f, -0.63f, 0f), new Vector3(0.19f, 0.42f, 0.21f), detail);
        CreatePrimitive(PrimitiveType.Sphere, "Zombie Eye Left", rig, new Vector3(-0.11f, 0.91f, -0.2f), Vector3.one * 0.055f, eyes);
        CreatePrimitive(PrimitiveType.Sphere, "Zombie Eye Right", rig, new Vector3(0.11f, 0.91f, -0.2f), Vector3.one * 0.055f, eyes);
        return rig;
    }

    private static Transform CreateReflexModel(Transform world, Vector3 position)
    {
        Transform rig = new GameObject("3D Game Preview - Reflex").transform;
        rig.SetParent(world, false);
        rig.localPosition = position;
        Material dark = MakeMaterial("Reflex Target Frame", Hex("3B3150"));
        Material signal = MakeMaterial("Reflex Signal", Hex("D9F2CC"), Hex("9DCB82"));
        Transform outer = CreatePrimitive(PrimitiveType.Cylinder, "Reflex Outer Target", rig, new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.16f, 1.2f), dark);
        outer.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Transform inner = CreatePrimitive(PrimitiveType.Cylinder, "Reflex Inner Target", rig, new Vector3(0f, 0.2f, -0.1f), new Vector3(0.76f, 0.18f, 0.76f), signal);
        inner.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreatePrimitive(PrimitiveType.Sphere, "Reflex Center", rig, new Vector3(0f, 0.2f, -0.23f), Vector3.one * 0.25f, dark);
        CreatePrimitive(PrimitiveType.Cube, "Reflex Stand", rig, new Vector3(0f, -0.48f, 0.15f), new Vector3(0.16f, 0.9f, 0.16f), dark);
        return rig;
    }

    private static Transform CreateMemoryModel(Transform world, Vector3 position)
    {
        Transform rig = new GameObject("3D Game Preview - Memory").transform;
        rig.SetParent(world, false);
        rig.localPosition = position;
        Material violet = MakeMaterial("Memory Tile Violet", Hex("9B7ADF"));
        Material mint = MakeMaterial("Memory Tile Mint", Hex("AFC89E"));
        Material rose = MakeMaterial("Memory Tile Rose", Hex("C688AE"));
        Transform a = CreatePrimitive(PrimitiveType.Cube, "Memory Tile A", rig, new Vector3(-0.55f, -0.1f, 0.1f), new Vector3(0.62f, 0.7f, 0.24f), violet);
        Transform b = CreatePrimitive(PrimitiveType.Cube, "Memory Tile B", rig, new Vector3(0.12f, 0.34f, 0.35f), new Vector3(0.62f, 0.7f, 0.24f), mint);
        Transform c = CreatePrimitive(PrimitiveType.Cube, "Memory Tile C", rig, new Vector3(0.68f, -0.1f, 0f), new Vector3(0.62f, 0.7f, 0.24f), rose);
        a.localRotation = Quaternion.Euler(0f, -13f, -9f);
        b.localRotation = Quaternion.Euler(0f, 5f, 8f);
        c.localRotation = Quaternion.Euler(0f, 14f, -7f);
        return rig;
    }

    private static Transform CreateTriviaModel(Transform world, Vector3 position)
    {
        Transform rig = new GameObject("3D Game Preview - Trivia").transform;
        rig.SetParent(world, false);
        rig.localPosition = position;
        Material paper = MakeMaterial("Trivia Question", Hex("D9F2CC"));
        Material violet = MakeMaterial("Trivia Base", Hex("7454B3"));
        CreatePrimitive(PrimitiveType.Sphere, "Question Curve A", rig, new Vector3(-0.18f, 0.55f, 0f), Vector3.one * 0.42f, paper);
        CreatePrimitive(PrimitiveType.Sphere, "Question Curve B", rig, new Vector3(0.18f, 0.53f, 0f), Vector3.one * 0.42f, paper);
        CreatePrimitive(PrimitiveType.Capsule, "Question Stem", rig, new Vector3(0.19f, 0.18f, 0f), new Vector3(0.17f, 0.38f, 0.17f), paper);
        CreatePrimitive(PrimitiveType.Sphere, "Question Dot", rig, new Vector3(0.19f, -0.28f, 0f), Vector3.one * 0.19f, paper);
        CreatePrimitive(PrimitiveType.Cube, "Trivia Plinth", rig, new Vector3(0f, -0.62f, 0.12f), new Vector3(1.35f, 0.16f, 0.62f), violet);
        return rig;
    }

    private static Transform CreateChoiceModel(Transform world, Vector3 position)
    {
        Transform rig = new GameObject("3D Game Preview - Choices").transform;
        rig.SetParent(world, false);
        rig.localPosition = position;
        Material violet = MakeMaterial("Choice Door Violet", Hex("9A73E5"));
        Material mint = MakeMaterial("Choice Door Mint", Hex("B8D4A3"));
        Material dark = MakeMaterial("Choice Door Frame", Hex("392C50"));
        CreateDoor(rig, "Left Choice", new Vector3(-0.7f, -0.1f, 0f), violet, dark);
        CreateDoor(rig, "Right Choice", new Vector3(0.7f, -0.1f, 0.2f), mint, dark);
        return rig;
    }

    private static void CreateDoor(Transform parent, string name, Vector3 position, Material panel, Material frame)
    {
        Transform door = CreatePrimitive(PrimitiveType.Cube, name + " Panel", parent, position + new Vector3(0f, 0.35f, 0f), new Vector3(0.72f, 1.4f, 0.16f), panel);
        door.localRotation = Quaternion.Euler(0f, name.StartsWith("Left", StringComparison.Ordinal) ? -8f : 8f, 0f);
        CreatePrimitive(PrimitiveType.Cube, name + " Lintel", parent, position + new Vector3(0f, 1.12f, 0f), new Vector3(0.96f, 0.14f, 0.24f), frame);
        CreatePrimitive(PrimitiveType.Cube, name + " Base", parent, position + new Vector3(0f, -0.4f, 0f), new Vector3(1.02f, 0.14f, 0.26f), frame);
    }

    private static void CreateCone(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        const int sides = 9;
        Vector3[] vertices = new Vector3[sides + 1];
        int[] triangles = new int[sides * 3];
        vertices[0] = new Vector3(0f, 0.5f, 0f);
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, -0.5f, Mathf.Sin(angle) * 0.5f);
            int triangle = i * 3;
            triangles[triangle] = 0;
            triangles[triangle + 1] = i + 1;
            triangles[triangle + 2] = (i + 1) % sides + 1;
        }
        Mesh mesh = new Mesh { name = name + " Mesh" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject cone = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        cone.transform.SetParent(parent, false);
        cone.transform.localPosition = position;
        cone.transform.localScale = scale;
        cone.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = cone.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
