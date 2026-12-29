using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Raises the structures and the camp, gives them walls, light, smoke and something to find inside,
/// and remembers which ones the survivor has already visited. Walls and lamps stand from the beginning;
/// what is seen comes when its turn does.
/// </summary>
public sealed class ForestPlaces : MonoBehaviour
{
    private const float FoundMargin = 4f;
    private const float FoundInterval = 0.4f;
    // Posts are too thin to hide anything, so the camera does not avoid them.
    private const float ThinPost = 0.7f;
    private const float BodyMargin = 0.45f;
    private const float SailSpeed = 14f, SailReach = 9f;
    // The swing goes on alone and stops when somebody comes to see who is on it.
    private const float SwingAngle = 17f, SwingPace = 1.75f, SwingHush = 7f, SwingHeard = 20f;

    private readonly List<Vector3> perches = new List<Vector3>();
    private readonly List<Vector3> chimneys = new List<Vector3>();
    private readonly List<SearchSpot> searches = new List<SearchSpot>();
    private readonly Dictionary<(string Place, string Mark), (Vector3 Position, float Turn)> marks = new Dictionary<(string Place, string Mark), (Vector3 Position, float Turn)>();
    private readonly List<Transform> scarecrows = new List<Transform>();
    private ForestRooms rooms;
    private readonly HashSet<Landmark> found = new HashSet<Landmark>();
    private SurvivalWorld world;
    private PlaceBook book;
    private ForestLamps lamps;
    private WayMap ways;
    private SceneryView view;
    private Transform sails;
    private Transform flame;
    private Transform swing;
    private float nextCheck, swingLevel, swingPhase;

    public IReadOnlyList<Vector3> Perches => perches;
    public IReadOnlyList<Vector3> Chimneys => chimneys;
    public IReadOnlyList<SearchSpot> Searches => searches;
    /// <summary>Those that are already in their place.</summary>
    public IReadOnlyList<Transform> Scarecrows => scarecrows;
    public int FoundCount => found.Count;

    /// <summary>Where that thing of a place is, and which way whoever stands there looks.</summary>
    public bool TryFind(string place, string mark, out Vector3 position, out float turn)
    {
        bool known = marks.TryGetValue((place, mark), out (Vector3 Position, float Turn) spot);
        position = spot.Position;
        turn = spot.Turn;
        return known;
    }
    public bool IsFound(Landmark place) => found.Contains(place);

    /// <summary>Raised the first time the survivor reaches a structure.</summary>
    public event Action<Landmark> PlaceFound;

    public void Build(SurvivalWorld forest, PlaceBook facts, ForestLamps lights, SceneryView scenery)
    {
        world = forest;
        book = facts;
        lamps = lights;
        ways = forest.Ways;
        view = scenery;
        rooms = new ForestRooms();
        foreach (Landmark place in ForestPlan.Landmarks) Raise(place.Spot, place);
        foreach (Spot item in ForestPlan.Furniture) Raise(item, null);
        if (!Zone.Current.HasCamp) return;
        Vector3 fire = new Vector3(ForestPlan.FireX, 0f, ForestPlan.FireZ);
        world.Later(fire.x, fire.z, () =>
        {
            if (!BerneoxModels.TrySpawn("Prop_Flame", transform, out GameObject model)) return;
            flame = model.transform;
            flame.localPosition = fire + Vector3.up * 0.12f;
        });
        lamps.AddFire(fire + Vector3.up * 0.9f);
        ways.BlockBox(-7.5f, -19f, 2.2f, 1.4f, 0f, BodyMargin);
    }

    /// <summary>Bare trees have a branch where birds like to sit.</summary>
    public void AddPerches(Spot spot)
    {
        PlaceFacts facts = book.Find(spot.Model);
        if (facts == null) return;
        foreach (PlaceMark mark in facts.marks)
            if (mark.name == "perch") perches.Add(ToWorld(spot, mark.Position));
    }

    private void Start()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session != null) session.Horde.HordeCleared += OnHordeCleared;
    }

    private void OnDestroy()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session != null && session.Horde != null) session.Horde.HordeCleared -= OnHordeCleared;
    }

    private void Update()
    {
        float time = Time.time;
        if (!BerneoxPreferences.ReducedMotion)
        {
            if (sails != null && SceneryView.Sees(sails.position, SailReach)) sails.Rotate(0f, 0f, SailSpeed * Time.deltaTime, Space.Self);
            if (flame != null && SceneryView.Sees(flame.position, 2f))
            {
                float lick = Mathf.PerlinNoise(time * 5f, 0.3f);
                flame.localScale = new Vector3(0.9f + lick * 0.2f, 0.78f + lick * 0.5f, 0.9f + lick * 0.2f);
                flame.localRotation = Quaternion.Euler(0f, time * 40f % 360f, 0f);
            }
        }
        SurvivalSession session = SurvivalSession.Current;
        if (session == null) return;
        Vector3 position = session.Player.transform.position;
        rooms.Follow(position);
        if (swing != null && !BerneoxPreferences.ReducedMotion) Rock(position);
        if (time < nextCheck) return;
        nextCheck = time + FoundInterval;
        Landmark place = ForestPlan.PlaceAt(position.x, position.z, FoundMargin);
        if (place == null || !found.Add(place)) return;
        PlaceFound?.Invoke(place);
    }

    private void Rock(Vector3 player)
    {
        Vector3 offset = swing.position - player;
        offset.y = 0f;
        float distance = offset.magnitude;
        swingLevel = Mathf.MoveTowards(swingLevel, distance < SwingHush ? 0f : 1f, Time.deltaTime * 0.3f);
        float before = swingPhase;
        swingPhase += Time.deltaTime * SwingPace;
        // The branch complains each time it takes the weight that is not there.
        if (distance < SwingHeard && swingLevel > 0.2f && Mathf.FloorToInt(before / Mathf.PI) != Mathf.FloorToInt(swingPhase / Mathf.PI))
            BerneoxSound.PlayAt(Sfx.Creak, swing.position, 0.4f * swingLevel, 0.06f);
        if (SceneryView.Sees(swing.position, 3f)) swing.localRotation = Quaternion.Euler(Mathf.Sin(swingPhase) * SwingAngle * swingLevel, 0f, 0f);
    }

    private void OnHordeCleared(int round)
    {
        foreach (SearchSpot spot in searches) spot.Refill();
    }

    private void Raise(Spot spot, Landmark place)
    {
        Transform body = new GameObject(spot.Model).transform;
        body.SetParent(transform, false);
        ForestVegetation.Place(body, spot);
        PlaceFacts facts = book.Find(spot.Model);
        ForestRooms.Room room = null;
        if (facts != null)
            foreach (PlaceMark mark in facts.marks)
                if (mark.name == "room") room = rooms.Add(place, body.position, spot.Turn, mark.Position);
        world.Later(spot.X, spot.Z, () =>
        {
            Dress(body, spot, place);
            if (room != null) ForestRooms.Cover(room, body, spot.Model, view);
        });
        if (facts == null) return;
        foreach (PlaceSolid solid in facts.solids) AddWall(body, spot, solid);
        foreach (PlaceLamp lamp in facts.lamps) lamps.Add(ToWorld(spot, lamp.Position), lamp.tone, lamp.radius, lamp.power);
        foreach (PlaceMark mark in facts.marks) AddMark(body, spot, place, mark);
    }

    private void Dress(Transform body, Spot spot, Landmark place)
    {
        if (!BerneoxModels.TrySpawn(spot.Model, body, out GameObject model))
        {
            Debug.LogWarning("Falta el modelo " + spot.Model + ": no se coloca en el bosque.");
            Destroy(body.gameObject);
            return;
        }
        if (spot.Model.StartsWith("Tree_", StringComparison.Ordinal)) { view.AddTree(model.transform); return; }
        if (spot.Model == "Prop_Scarecrow") scarecrows.Add(model.transform);
        foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
        {
            if (place == null) SceneryView.MarkIfSmall(part);
            view.Add(part);
        }
    }

    private void AddWall(Transform model, Spot spot, PlaceSolid solid)
    {
        GameObject wall = new GameObject("Wall");
        wall.transform.SetParent(model, false);
        wall.transform.localPosition = solid.Center;
        wall.transform.localRotation = Quaternion.Euler(0f, solid.turn, 0f);
        wall.AddComponent<BoxCollider>().size = solid.Size;
        if (Mathf.Max(solid.Size.x, solid.Size.z) * spot.Scale < ThinPost) wall.layer = ForestGround.WaterLayer;
        // What hangs above a head does not stand in the way.
        if ((solid.Center.y - solid.Size.y * 0.5f) * spot.Scale > 1.9f) return;
        Vector3 center = ToWorld(spot, solid.Center);
        ways.BlockBox(center.x, center.z, solid.Size.x * spot.Scale, solid.Size.z * spot.Scale, spot.Turn + solid.turn, BodyMargin);
    }

    private void AddMark(Transform model, Spot spot, Landmark place, PlaceMark mark)
    {
        Vector3 position = ToWorld(spot, mark.Position);
        if (place != null && place.Key != null) marks[(place.Key, mark.name)] = (position, spot.Turn + mark.turn);
        switch (mark.name)
        {
            case "smoke": chimneys.Add(position); break;
            case "perch": perches.Add(position); break;
            case "sails":
                world.Later(spot.X, spot.Z, () =>
                {
                    if (model == null || !BerneoxModels.TrySpawn("Place_Windmill_Sails", model, out GameObject blades)) return;
                    sails = blades.transform;
                    sails.localPosition = mark.Position;
                });
                break;
            case "swing":
                world.Later(spot.X, spot.Z, () =>
                {
                    if (model == null || !BerneoxModels.TrySpawn("Omen_Swing_Seat", model, out GameObject seat)) return;
                    swing = seat.transform;
                    swing.localPosition = mark.Position;
                });
                break;
            case "search":
                if (place == null) break;
                SearchSpot search = new GameObject("Search " + place.Name).AddComponent<SearchSpot>();
                search.transform.SetParent(transform, false);
                search.transform.position = position;
                search.Configure(place);
                searches.Add(search);
                break;
            default:
                if (place == null || !mark.name.StartsWith("use_", StringComparison.Ordinal) && !mark.name.StartsWith("item_", StringComparison.Ordinal)) break;
                UsableThing thing = new GameObject(mark.name).AddComponent<UsableThing>();
                thing.transform.SetParent(transform, false);
                thing.transform.position = position;
                thing.Configure(place, mark.name);
                break;
        }
    }

    private static Vector3 ToWorld(Spot spot, Vector3 local) =>
        ForestGround.At(spot.X, spot.Z) + Quaternion.Euler(0f, spot.Turn, 0f) * local * spot.Scale;
}
