using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Raises the forest when a run begins, following the plan of <see cref="ForestPlan"/>. First the skeleton,
/// which costs little and is what the rules need: walls, trunks, ways, lamps and everything that can be
/// worked. Then what is seen, a few milliseconds in each frame, from what the survivor has ahead to what is
/// behind, and the run begins as soon as nothing is missing in front of the camera. Afterwards it keeps
/// everybody inside the map and knows the shortest way to the survivor.
/// </summary>
[DefaultExecutionOrder(-90)]
public sealed class SurvivalWorld : MonoBehaviour
{
    public static float YardRadius => ForestPlan.YardRadius;
    public static Vector3 YardCenter => new Vector3(ForestPlan.YardX, 0f, ForestPlan.YardZ);
    private static Vector3 Fire => new Vector3(ForestPlan.FireX, 0f, ForestPlan.FireZ);
    private const float FireComfort = 4.2f;
    private const float WarningBand = 3f;
    // Zombies and animals farther than this move without knowing about houses.
    private const float WayRange = 46f;
    private const float WayInterval = 0.3f;
    private const float BodyMargin = 0.45f;

    // ---- Turns: the lowest goes first, and they are metres from the survivor.
    /// <summary>The turn of what is always seen.</summary>
    public const float First = 0f;
    /// <summary>The turn of what is only got ready for later.</summary>
    public const float Last = 1000f;
    // Up to here everything has to be in its place before anybody looks. What is behind counts as farther.
    private const float FrontReach = 92f;
    private const float Behind = 2.2f;
    private const float LastOfFront = FrontReach - 1f;
    private const double CoveredSeconds = 0.022, OpenSeconds = 0.003;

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
    private PlaceBook book;
    private SceneryView view;
    private readonly StepQueue turns = new StepQueue();
    private Vector3 start, ahead;
    private Task<Color32[]> chart;
    private float nextWarning;
    private float nextWay;

    public static SurvivalWorld Current { get; private set; }

    public WayMap Ways { get; private set; }
    public ForestPlaces Places { get; private set; }
    /// <summary>False while something is still missing in front of the camera. The time does not run until then.</summary>
    public bool IsReady { get; private set; }

    public static bool IsInside(Vector3 point) => ForestPlan.IsInside(point.x, point.z);

    public static Vector3 Clamp(Vector3 point) =>
        new Vector3(Mathf.Clamp(point.x, -ForestPlan.Border, ForestPlan.Border), point.y, Mathf.Clamp(point.z, -ForestPlan.Border, ForestPlan.Border));

    /// <summary>True where the campfire warms, which is where wounds heal between hordes.</summary>
    public static bool IsByTheFire(Vector3 point)
    {
        if (!Zone.Current.HasCamp) return false;
        point.y = 0f;
        return (point - Fire).sqrMagnitude < FireComfort * FireComfort;
    }

    private void Awake()
    {
        Current = this;
        Time.timeScale = 0f;
        PlaceStart();
        // Both threads that draw need the heights already there.
        _ = Zone.Current.Ground;
        plan = new ForestPlan();
        Ways = new WayMap(ForestPlan.Border);
        book = PlaceBook.Load();
        // The two large drawings are only numbers: other cores work on them meanwhile.
        chart = Task.Run(() => ForestChart.Paint(plan, book));
        Task<Color32[]> map = Task.Run(() => ForestGround.PaintMap(plan, book));
        if (GameObject.Find("Ground_Prototype") is GameObject floor) floor.SetActive(false);
        BuildBorder();
        view = gameObject.AddComponent<SceneryView>();
        Material paint = ForestGround.Build(this, view);
        if (paint != null) Later(LastOfFront, () => ForestGround.ShowMap(paint, map.Result));
        ForestVegetation.Build(this, plan, view);
        Transform nodes = new GameObject("Resources").transform;
        nodes.SetParent(transform, false);
        foreach (Spot spot in plan.Trees) AddNode(nodes, spot);
        foreach (Spot spot in plan.Rocks) AddNode(nodes, spot);
        foreach (Spot spot in plan.Bushes) AddNode(nodes, spot);
        foreach (Spot spot in ForestPlan.Cars) AddNode(nodes, spot);
        if (ForestPlan.PondRadius > 0f) Ways.BlockCircle(ForestPlan.PondX, ForestPlan.PondZ, ForestPlan.PondRadius + BodyMargin);

        ForestLamps lamps = gameObject.AddComponent<ForestLamps>();
        gameObject.AddComponent<SurvivalParticles>();
        gameObject.AddComponent<LooseLimbs>();
        gameObject.AddComponent<ForestSky>();
        ForestDread dread = gameObject.AddComponent<ForestDread>();
        Places = gameObject.AddComponent<ForestPlaces>();
        Places.Build(this, book, lamps, view);
        foreach (ZipRoute route in ZipRoute.All)
        {
            ZipLine cable = new GameObject("Zip Line").AddComponent<ZipLine>();
            cable.transform.SetParent(transform, false);
            cable.Configure(route, this, view);
        }
        foreach (Spot tree in plan.Trees) Places.AddPerches(tree);
        dread.Build(plan.Trees, Places);
        gameObject.AddComponent<ForestWatcher>().Build(this, dread, plan.Trees);
        gameObject.AddComponent<ForestAnimals>();
        SceneCurtain.HoldWhile(() => this != null && !IsReady);
    }

    /// <summary>Where the survivor begins and what is ahead, which is what the camera shows first.</summary>
    private void PlaceStart()
    {
        SurvivalSession session = SurvivalSession.Current;
        Transform survivor = session != null && session.Player != null ? session.Player.transform : null;
        start = survivor != null ? survivor.position : YardCenter;
        ahead = survivor != null ? survivor.forward : Vector3.forward;
    }

    // ---- What is seen, by turns -------------------------------------------------------------------

    /// <summary>Leaves something for when its turn comes, by how soon it can be seen from where the run begins.</summary>
    public void Later(float x, float z, Action step)
    {
        Vector3 way = new Vector3(x - start.x, 0f, z - start.z);
        float distance = way.magnitude;
        // The camera is some metres behind the survivor and sees a little of both sides.
        Later(Vector3.Dot(way, ahead) < -8f ? distance * Behind : distance, step);
    }

    public void Later(float turn, Action step) => turns.Add(turn, step);

    /// <summary>Gives the drawing of the forest from above to whoever asks for it, once it is finished.</summary>
    public void DrawChart(Action<Texture2D> take) => Later(LastOfFront, () => take(ForestChart.ToPicture(chart.Result)));

    private void Raise()
    {
        if (turns.Left > 0) turns.Run(IsReady ? OpenSeconds : CoveredSeconds, Clock);
        if (IsReady) return;
        // Whoever restarts or comes from a pause finds the time stopped too.
        IsReady = turns.LeftBefore(FrontReach) == 0;
        Time.timeScale = IsReady ? 1f : 0f;
    }

    private static readonly Func<double> Clock = () => Time.realtimeSinceStartupAsDouble;

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (turns.Left > 0 || !IsReady) Raise();
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || !IsReady) return;
        Vector3 position = session.Player.transform.position;
        if (Time.time >= nextWay)
        {
            nextWay = Time.time + WayInterval;
            session.Shelter.Look(position);
            Ways.Aim(position.x, position.z, WayRange);
        }
        if (Time.time < nextWarning) return;
        if (position.y < ForestGround.HeightAt(position.x, position.z) - 1f)
        {
            // A fall through the ground must never end the run.
            session.Movement.Teleport(ForestGround.Floor(Clamp(position), 1.2f));
            return;
        }
        if (Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.z)) < ForestPlan.Border - WarningBand) return;
        nextWarning = Time.time + 6f;
        session.ShowMessage(Zone.Current.IsPaved ? "Por aquí no hay salida: la calle está cerrada." : "El bosque es demasiado denso. Vuelve hacia los senderos.");
    }

    private void BuildBorder()
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward;
            GameObject wall = new GameObject("Border");
            wall.transform.SetParent(transform, false);
            wall.transform.SetPositionAndRotation(outward * (ForestPlan.Border + 1f) + Vector3.up * 10f, Quaternion.LookRotation(outward));
            wall.AddComponent<BoxCollider>().size = new Vector3(ForestPlan.Border * 2f + 4f, 34f, 1f);
        }
    }

    private void AddNode(Transform parent, Spot spot)
    {
        Work kind = FindWork(spot.Model);
        Transform node = new GameObject("Node_" + kind.Item).transform;
        node.SetParent(parent, false);
        Transform visuals = new GameObject("Visuals").transform;
        visuals.SetParent(node, false);
        ForestVegetation.Place(node, spot);
        AddCollider(node, spot, kind);
        node.gameObject.AddComponent<ResourceNode>().Configure(kind.Item, kind.Verb, kind.Effort, kind.MinimumYield, kind.MaximumYield,
            kind.RespawnSeconds, kind.Item == ItemId.Scrap ? 3.6f : 2.4f, visuals, kind.Topples ? "Tree_Stump" : null, kind.Topples);
        Later(spot.X, spot.Z, () => Dress(node, visuals, spot));
    }

    private void Dress(Transform node, Transform visuals, Spot spot)
    {
        if (!BerneoxModels.TrySpawn(spot.Model, visuals, out GameObject model))
        {
            Debug.LogWarning("Falta el modelo " + spot.Model + ": no se coloca en el bosque.");
            Destroy(node.gameObject);
        }
        else if (spot.Model.StartsWith("Tree_", StringComparison.Ordinal)) view.AddTree(model.transform);
        else foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true)) view.Add(part);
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
