using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Prepares the forest when a run begins: turns the scenery into things that can be worked,
/// keeps everybody inside the playable area and leaves the building yard clear.
/// </summary>
[DefaultExecutionOrder(-90)]
public sealed class SurvivalWorld : MonoBehaviour
{
    public const float YardRadius = 7.5f;
    private const float Border = 62f;
    private const float WarningBand = 3f;
    public static readonly Vector3 YardCenter = new Vector3(0f, 0f, -27f);

    private static readonly Scenery[] Catalog =
    {
        new Scenery(ItemId.Wood, "Talar", 4, 3, 5, 90f, 0.36f, true, new[] { "Tree_Pine_A", "Tree_Pine_B", "Tree_Pine_C" },
            "PineTree_Apocalyptic", "Field Evergreen Variation"),
        new Scenery(ItemId.Wood, "Talar", 4, 3, 5, 90f, 0.42f, true, new[] { "Tree_Leafy_A", "Tree_Leafy_B" }, "Resource_Tree"),
        new Scenery(ItemId.Wood, "Talar", 3, 2, 4, 90f, 0.34f, true, new[] { "Tree_Bare_A", "Tree_Bare_B" },
            "DeadTree_Silhouette", "Leafless Orchard Tree"),
        new Scenery(ItemId.Food, "Recolectar", 2, 1, 2, 120f, 0.38f, false, new[] { "Tree_Fruit" }, "Fruit Orchard Tree"),
        new Scenery(ItemId.Stone, "Picar", 4, 2, 4, 90f, 0.55f, false, new[] { "Rock_A", "Rock_B", "Rock_C" }, "Textured Field Stone"),
        new Scenery(ItemId.Fiber, "Cortar", 2, 2, 3, 90f, 0f, false, new[] { "Bush_Dry_A", "Bush_Dry_B" }, "Dead Undergrowth"),
        new Scenery(ItemId.Scrap, "Desguazar", 5, 3, 5, 120f, 0f, false, new[] { "Wreck_Car" }, "Burned Vehicle Wreck")
    };

    private const string OrchardTrunk = "Orchard trunk with collision";
    private const float Sunk = 0.12f;

    private static readonly HashSet<string> LooseStones = new HashSet<string>
        { "Forest rubble", "Mossy pond bank rock", "Build yard border stone", "Fire ring stone" };
    private static readonly HashSet<string> LooseDebris = new HashSet<string>
        { "Roadside brick and debris", "Broken roadside curb", "Snapped dead branch", "Checkpoint warning panel" };

    // The first view of a run must show the yard, not the back of a tree.
    private static readonly Vector3 StartView = new Vector3(-3f, 0f, -12.5f);
    private const float StartViewRadius = 6f;

    private readonly List<Transform> swaying = new List<Transform>();
    private SceneryView view;
    private float nextWarning;

    public static bool IsInside(Vector3 point) => Mathf.Abs(point.x) <= Border && Mathf.Abs(point.z) <= Border;

    public static Vector3 Clamp(Vector3 point) =>
        new Vector3(Mathf.Clamp(point.x, -Border, Border), point.y, Mathf.Clamp(point.z, -Border, Border));

    private void Awake()
    {
        BuildBorder();
        PlantBorder();
        view = gameObject.AddComponent<SceneryView>();
        var visited = new HashSet<Transform>();
        foreach (MeshRenderer item in FindObjectsByType<MeshRenderer>())
        {
            if (item.name == OrchardTrunk && BerneoxModels.Has("Tree_Fruit"))
            {
                // The fruit tree model already has a trunk.
                item.gameObject.SetActive(false);
                continue;
            }
            Transform root = FindSceneryRoot(item.transform, out Scenery scenery);
            if (root != null)
            {
                if (visited.Add(root)) Prepare(root, scenery);
                continue;
            }
            if (item.name == "Ground_Prototype") Repaint(item, "ForestFloor");
            else if (item.name == "Animated dry grass") Repaint(item, "DryGrass");
            else if (LooseStones.Contains(item.name)) ReplaceStone(item);
            else if (LooseDebris.Contains(item.name)) Settle(item);
            if (item.GetComponentInParent<CharacterController>() == null) SceneryView.MarkIfSmall(item);
        }
        if (TryGetComponent(out PrototypeApocalypseMotion wind)) wind.Configure(swaying.ToArray(), null, null);
    }

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || Time.time < nextWarning) return;
        Vector3 position = session.Player.transform.position;
        if (position.y < -3f)
        {
            // A fall through the ground must never end the run.
            session.Movement.Teleport(new Vector3(YardCenter.x, 1.2f, YardCenter.z));
            return;
        }
        if (Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.z)) < Border - WarningBand) return;
        nextWarning = Time.time + 6f;
        session.ShowMessage("El bosque es demasiado denso. Vuelve hacia el claro.");
    }

    private void BuildBorder()
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward;
            GameObject wall = new GameObject("Border");
            wall.transform.SetParent(transform, false);
            wall.transform.SetPositionAndRotation(outward * (Border + 1f) + Vector3.up * 5f, Quaternion.LookRotation(outward));
            wall.AddComponent<BoxCollider>().size = new Vector3(Border * 2f + 4f, 12f, 1f);
        }
    }

    /// <summary>Two rows of pines, without interaction, that make the edge of the map look closed.</summary>
    private void PlantBorder()
    {
        if (!BerneoxModels.Has("Tree_Pine_A")) return;
        Transform forest = new GameObject("Border forest").transform;
        forest.SetParent(transform, false);
        for (int side = 0; side < 4; side++)
            for (int row = 0; row < 2; row++)
                for (float along = -Border - 3f; along < Border + 3f; along += 5.6f)
                {
                    int variant = Mathf.Abs(Mathf.RoundToInt(along * 3.7f)) + side * 5 + row * 7;
                    BerneoxModels.TrySpawn("Tree_Pine_" + "ABC"[variant % 3], forest, out GameObject pine);
                    Vector3 place = new Vector3(along + row * 2.8f + variant % 4 * 0.5f, 0f, Border + 2.2f + row * 4f + variant % 3 * 0.6f);
                    pine.transform.SetLocalPositionAndRotation(Quaternion.Euler(0f, 90f * side, 0f) * place, Quaternion.Euler(0f, variant * 47f % 360f, 0f));
                    pine.transform.localScale = Vector3.one * (1.1f + variant % 5 * 0.09f);
                }
    }

    private void Prepare(Transform original, Scenery scenery)
    {
        Vector3 position = original.position;
        position.y = 0f;
        Vector3 fromYard = position - YardCenter;
        bool coversStart = scenery.IsTall && (position - StartView).sqrMagnitude < StartViewRadius * StartViewRadius;
        if (coversStart || fromYard.sqrMagnitude < YardRadius * YardRadius || !IsInside(position))
        {
            // Outside the border the scenery stays as a backdrop; in the yard it would block building.
            if (IsInside(position)) original.gameObject.SetActive(false);
            return;
        }

        Transform node = new GameObject("Node_" + scenery.Item).transform;
        node.SetParent(transform, false);
        node.position = position;
        Transform visuals = new GameObject("Visuals").transform;
        visuals.SetParent(node, false);

        int variant = Mathf.Abs(Mathf.RoundToInt(position.x * 7.3f + position.z * 13.7f));
        string model = scenery.Models[variant % scenery.Models.Length];
        Transform stump = null;
        if (BerneoxModels.TrySpawn(model, visuals, out GameObject spawned))
        {
            node.rotation = Quaternion.Euler(0f, scenery.Item == ItemId.Scrap ? original.eulerAngles.y : variant * 47f % 360f, 0f);
            node.localScale = Vector3.one * scenery.ScaleFrom(original, variant);
            if (scenery.Topples)
            {
                swaying.Add(spawned.transform);
                if (BerneoxModels.TrySpawn("Tree_Stump", node, out GameObject stumpModel)) stump = stumpModel.transform;
            }
            original.gameObject.SetActive(false);
        }
        else original.SetParent(visuals, true);

        if (scenery.IsTall) view.AddTree(node);
        AddCollider(node, scenery);
        float reach = scenery.Item == ItemId.Scrap ? 3.6f : 2.4f;
        node.gameObject.AddComponent<ResourceNode>().Configure(scenery.Item, scenery.Verb, scenery.Effort,
            scenery.MinimumYield, scenery.MaximumYield, scenery.RespawnSeconds, reach, visuals, stump, scenery.Topples);
    }

    private static void Repaint(Renderer item, string material)
    {
        Material paint = BerneoxModels.GetMaterial(material);
        if (paint != null) item.sharedMaterial = paint;
    }

    /// <summary>Lowers something loose until it is slightly buried, whatever its tilt.</summary>
    private static void Settle(Renderer item)
    {
        Bounds bounds = item.bounds;
        item.transform.position += Vector3.down * (bounds.min.y + bounds.size.y * Sunk);
    }

    private void ReplaceStone(Renderer item)
    {
        Vector3 size = item.transform.lossyScale;
        Vector3 position = item.transform.position;
        int variant = Mathf.Abs(Mathf.RoundToInt(position.x * 5.1f + position.z * 9.7f));
        if (!BerneoxModels.TrySpawn("Rock_" + "ABC"[variant % 3], transform, out GameObject rock))
        {
            Settle(item);
            return;
        }
        rock.transform.SetPositionAndRotation(new Vector3(position.x, 0f, position.z), Quaternion.Euler(0f, variant * 61f % 360f, 0f));
        rock.transform.localScale = Vector3.one * Mathf.Clamp((size.x + size.y + size.z) / 3f, 0.25f, 0.9f);
        item.enabled = false;
    }

    private static void AddCollider(Transform node, Scenery scenery)
    {
        if (node.GetComponentInChildren<Collider>() != null) return;
        if (scenery.Item == ItemId.Scrap)
        {
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.7f, 0f);
            box.size = new Vector3(1.9f, 1.4f, 4.1f);
        }
        else if (scenery.TrunkRadius > 0f)
        {
            CapsuleCollider trunk = node.gameObject.AddComponent<CapsuleCollider>();
            trunk.radius = scenery.TrunkRadius;
            trunk.height = scenery.Item == ItemId.Stone ? 1.1f : 4f;
            trunk.center = Vector3.up * trunk.height * 0.5f;
        }
    }

    private static Transform FindSceneryRoot(Transform start, out Scenery scenery)
    {
        for (Transform current = start; current != null; current = current.parent)
            foreach (Scenery candidate in Catalog)
                foreach (string prefix in candidate.SceneNames)
                    if (current.name.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        scenery = candidate;
                        return current;
                    }
        scenery = null;
        return null;
    }

    /// <summary>What a kind of scenery gives, how it is worked and which models can replace it.</summary>
    private sealed class Scenery
    {
        public readonly ItemId Item;
        public readonly string Verb;
        public readonly int Effort;
        public readonly int MinimumYield;
        public readonly int MaximumYield;
        public readonly float RespawnSeconds;
        public readonly float TrunkRadius;
        public readonly bool Topples;
        public readonly string[] Models;
        public readonly string[] SceneNames;

        public Scenery(ItemId item, string verb, int effort, int minimumYield, int maximumYield, float respawnSeconds,
            float trunkRadius, bool topples, string[] models, params string[] sceneNames)
        {
            Item = item;
            Verb = verb;
            Effort = effort;
            MinimumYield = minimumYield;
            MaximumYield = maximumYield;
            RespawnSeconds = respawnSeconds;
            TrunkRadius = trunkRadius;
            Topples = topples;
            Models = models;
            SceneNames = sceneNames;
        }

        public bool IsTall => Topples || Item == ItemId.Food;

        public float ScaleFrom(Transform original, int variant)
        {
            if (Item == ItemId.Scrap) return 1f;
            if (Item == ItemId.Stone)
            {
                Vector3 size = original.lossyScale;
                return Mathf.Clamp((size.x + size.y + size.z) / 3f, 0.45f, 1.5f);
            }
            return Mathf.Clamp(original.lossyScale.y, 0.75f, 1.45f) * (0.92f + variant % 5 * 0.04f);
        }
    }
}
