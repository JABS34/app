using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Raises the forest when a run begins, following the plan of <see cref="ForestPlan"/>: ground, plants,
/// structures and everything that can be worked. Afterwards it keeps everybody inside the map and
/// knows the shortest way to the survivor.
/// </summary>
[DefaultExecutionOrder(-90)]
public sealed class SurvivalWorld : MonoBehaviour
{
    public const float YardRadius = ForestPlan.YardRadius;
    public static readonly Vector3 YardCenter = new Vector3(ForestPlan.YardX, 0f, ForestPlan.YardZ);
    private static readonly Vector3 Fire = new Vector3(ForestPlan.FireX, 0f, ForestPlan.FireZ);
    private const float FireComfort = 4.2f;
    private const float WarningBand = 3f;
    // Zombies and animals farther than this move without knowing about houses.
    private const float WayRange = 46f;
    private const float WayInterval = 0.3f;
    private const float BodyMargin = 0.45f;

    private static readonly Dictionary<string, Work> Works = new Dictionary<string, Work>
    {
        { "Tree_Fruit", new Work(ItemId.Food, "Recolectar", 2, 1, 2, 120f, 0.38f, false) },
        { "Tree_Bare", new Work(ItemId.Wood, "Talar", 3, 2, 4, 90f, 0.34f, true) },
        { "Tree_Birch", new Work(ItemId.Wood, "Talar", 3, 2, 4, 90f, 0.3f, true) },
        { "Tree_Willow", new Work(ItemId.Wood, "Talar", 5, 4, 6, 110f, 0.5f, true) },
        { "Tree_", new Work(ItemId.Wood, "Talar", 4, 3, 5, 90f, 0.4f, true) },
        { "Rock_", new Work(ItemId.Stone, "Picar", 4, 2, 4, 90f, 0.62f, false) },
        { "Bush_Berry", new Work(ItemId.Food, "Recolectar", 1, 1, 1, 150f, 0f, false) },
        { "Bush_", new Work(ItemId.Fiber, "Cortar", 2, 2, 3, 90f, 0f, false) },
        { "Wreck_", new Work(ItemId.Scrap, "Desguazar", 5, 3, 5, 120f, 0f, false) }
    };

    private ForestPlan plan;
    private SceneryView view;
    private float nextWarning;
    private float nextWay;

    public static SurvivalWorld Current { get; private set; }

    public WayMap Ways { get; private set; }
    /// <summary>Trails, shade and leaves seen from above. It paints the ground and the small map.</summary>
    public Texture2D Map { get; private set; }
    public ForestPlaces Places { get; private set; }

    public static bool IsInside(Vector3 point) => ForestPlan.IsInside(point.x, point.z);

    public static Vector3 Clamp(Vector3 point) =>
        new Vector3(Mathf.Clamp(point.x, -ForestPlan.Border, ForestPlan.Border), point.y, Mathf.Clamp(point.z, -ForestPlan.Border, ForestPlan.Border));

    /// <summary>True where the campfire warms, which is where wounds heal between hordes.</summary>
    public static bool IsByTheFire(Vector3 point)
    {
        point.y = 0f;
        return (point - Fire).sqrMagnitude < FireComfort * FireComfort;
    }

    private void Awake()
    {
        Current = this;
        plan = new ForestPlan();
        Ways = new WayMap(ForestPlan.Border);
        PlaceBook book = PlaceBook.Load();
        if (GameObject.Find("Ground_Prototype") is GameObject floor && floor.TryGetComponent(out MeshRenderer old)) old.enabled = false;
        BuildBorder();
        ForestGround.Build(transform, plan, book, out Texture2D map);
        Map = map;
        ForestVegetation.Build(transform, plan);
        view = gameObject.AddComponent<SceneryView>();
        Transform nodes = new GameObject("Resources").transform;
        nodes.SetParent(transform, false);
        foreach (Spot spot in plan.Trees) AddNode(nodes, spot);
        foreach (Spot spot in plan.Rocks) AddNode(nodes, spot);
        foreach (Spot spot in plan.Bushes) AddNode(nodes, spot);
        foreach (Spot spot in ForestPlan.Cars) AddNode(nodes, spot);
        Ways.BlockCircle(ForestPlan.PondX, ForestPlan.PondZ, ForestPlan.PondRadius + BodyMargin);

        ForestLamps lamps = gameObject.AddComponent<ForestLamps>();
        gameObject.AddComponent<SurvivalParticles>();
        gameObject.AddComponent<LooseLimbs>();
        gameObject.AddComponent<ForestSky>();
        gameObject.AddComponent<ForestDread>().Build(plan.Trees);
        Places = gameObject.AddComponent<ForestPlaces>();
        Places.Build(book, lamps, Ways, view);
        foreach (Spot tree in plan.Trees) Places.AddPerches(tree);
        gameObject.AddComponent<ForestAnimals>();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null) return;
        Vector3 position = session.Player.transform.position;
        if (Time.time >= nextWay)
        {
            nextWay = Time.time + WayInterval;
            Ways.Aim(position.x, position.z, WayRange);
        }
        if (Time.time < nextWarning) return;
        if (position.y < -3f)
        {
            // A fall through the ground must never end the run.
            session.Movement.Teleport(new Vector3(YardCenter.x, 1.2f, YardCenter.z));
            return;
        }
        if (Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.z)) < ForestPlan.Border - WarningBand) return;
        nextWarning = Time.time + 6f;
        session.ShowMessage("El bosque es demasiado denso. Vuelve hacia los senderos.");
    }

    private void BuildBorder()
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward;
            GameObject wall = new GameObject("Border");
            wall.transform.SetParent(transform, false);
            wall.transform.SetPositionAndRotation(outward * (ForestPlan.Border + 1f) + Vector3.up * 5f, Quaternion.LookRotation(outward));
            wall.AddComponent<BoxCollider>().size = new Vector3(ForestPlan.Border * 2f + 4f, 12f, 1f);
        }
    }

    private void AddNode(Transform parent, Spot spot)
    {
        Work work = FindWork(spot.Model);
        Transform node = new GameObject("Node_" + work.Item).transform;
        node.SetParent(parent, false);
        Transform visuals = new GameObject("Visuals").transform;
        visuals.SetParent(node, false);
        if (!BerneoxModels.TrySpawn(spot.Model, visuals, out _))
        {
            Debug.LogWarning("Falta el modelo " + spot.Model + ": no se coloca en el bosque.");
            Destroy(node.gameObject);
            return;
        }
        ForestVegetation.Place(node, spot);
        Transform stump = null;
        if (work.Topples && BerneoxModels.TrySpawn("Tree_Stump", node, out GameObject stumpModel)) stump = stumpModel.transform;
        if (spot.Model.StartsWith("Tree_", StringComparison.Ordinal)) view.AddTree(node);
        AddCollider(node, spot, work);
        node.gameObject.AddComponent<ResourceNode>().Configure(work.Item, work.Verb, work.Effort, work.MinimumYield, work.MaximumYield,
            work.RespawnSeconds, work.Item == ItemId.Scrap ? 3.6f : 2.4f, visuals, stump, work.Topples);
    }

    private void AddCollider(Transform node, Spot spot, Work work)
    {
        if (work.Item == ItemId.Scrap)
        {
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.7f, 0f);
            box.size = new Vector3(1.9f, 1.4f, 4.1f);
            Ways.BlockBox(spot.X, spot.Z, box.size.x, box.size.z, spot.Turn, BodyMargin);
            return;
        }
        if (work.TrunkRadius <= 0f) return;
        CapsuleCollider trunk = node.gameObject.AddComponent<CapsuleCollider>();
        trunk.radius = work.TrunkRadius;
        trunk.height = work.Item == ItemId.Stone ? 1.3f : 4f;
        trunk.center = Vector3.up * trunk.height * 0.5f;
        Ways.BlockCircle(spot.X, spot.Z, work.TrunkRadius * spot.Scale + BodyMargin);
    }

    private static Work FindWork(string model)
    {
        foreach (KeyValuePair<string, Work> entry in Works)
            if (model.StartsWith(entry.Key, StringComparison.Ordinal)) return entry.Value;
        throw new ArgumentException("El bosque no sabe qué se obtiene de " + model);
    }

    /// <summary>What a kind of scenery gives and how it is worked.</summary>
    private sealed class Work
    {
        public readonly ItemId Item;
        public readonly string Verb;
        public readonly int Effort;
        public readonly int MinimumYield;
        public readonly int MaximumYield;
        public readonly float RespawnSeconds;
        public readonly float TrunkRadius;
        public readonly bool Topples;

        public Work(ItemId item, string verb, int effort, int minimumYield, int maximumYield, float respawnSeconds, float trunkRadius, bool topples)
        {
            Item = item;
            Verb = verb;
            Effort = effort;
            MinimumYield = minimumYield;
            MaximumYield = maximumYield;
            RespawnSeconds = respawnSeconds;
            TrunkRadius = trunkRadius;
            Topples = topples;
        }
    }
}
