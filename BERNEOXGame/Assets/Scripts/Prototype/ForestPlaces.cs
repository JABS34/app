using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Raises the structures and the camp, gives them walls, light, smoke and something to find inside,
/// and remembers which ones the survivor has already visited.
/// </summary>
public sealed class ForestPlaces : MonoBehaviour
{
    private const float FoundMargin = 4f;
    private const float FoundInterval = 0.4f;
    // Posts are too thin to hide anything, so the camera does not avoid them.
    private const float ThinPost = 0.7f;
    private const float BodyMargin = 0.45f;
    private const float SailSpeed = 14f;

    private readonly List<Vector3> perches = new List<Vector3>();
    private readonly List<Vector3> chimneys = new List<Vector3>();
    private readonly List<SearchSpot> searches = new List<SearchSpot>();
    private readonly HashSet<Landmark> found = new HashSet<Landmark>();
    private PlaceBook book;
    private ForestLamps lamps;
    private WayMap ways;
    private SceneryView view;
    private Transform sails;
    private Transform flame;
    private float nextCheck;

    public IReadOnlyList<Vector3> Perches => perches;
    public IReadOnlyList<Vector3> Chimneys => chimneys;
    public IReadOnlyList<SearchSpot> Searches => searches;
    public int FoundCount => found.Count;
    public bool IsFound(Landmark place) => found.Contains(place);

    /// <summary>Raised the first time the survivor reaches a structure.</summary>
    public event Action<Landmark> PlaceFound;

    public void Build(PlaceBook facts, ForestLamps lights, WayMap map, SceneryView scenery)
    {
        book = facts;
        lamps = lights;
        ways = map;
        view = scenery;
        foreach (Landmark place in ForestPlan.Landmarks) Raise(place.Spot, place);
        foreach (Spot item in ForestPlan.Furniture) Raise(item, null);
        Vector3 fire = new Vector3(ForestPlan.FireX, 0f, ForestPlan.FireZ);
        if (BerneoxModels.TrySpawn("Prop_Flame", transform, out GameObject flameModel))
        {
            flame = flameModel.transform;
            flame.localPosition = fire + Vector3.up * 0.12f;
        }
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
            if (sails != null) sails.Rotate(0f, 0f, SailSpeed * Time.deltaTime, Space.Self);
            if (flame != null)
            {
                float lick = Mathf.PerlinNoise(time * 5f, 0.3f);
                flame.localScale = new Vector3(0.9f + lick * 0.2f, 0.78f + lick * 0.5f, 0.9f + lick * 0.2f);
                flame.localRotation = Quaternion.Euler(0f, time * 40f % 360f, 0f);
            }
        }
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || time < nextCheck) return;
        nextCheck = time + FoundInterval;
        Vector3 position = session.Player.transform.position;
        Landmark place = ForestPlan.PlaceAt(position.x, position.z, FoundMargin);
        if (place == null || !found.Add(place)) return;
        PlaceFound?.Invoke(place);
    }

    private void OnHordeCleared(int round)
    {
        foreach (SearchSpot spot in searches) spot.Refill();
    }

    private void Raise(Spot spot, Landmark place)
    {
        if (!BerneoxModels.TrySpawn(spot.Model, transform, out GameObject model))
        {
            Debug.LogWarning("Falta el modelo " + spot.Model + ": no se coloca en el bosque.");
            return;
        }
        model.transform.SetPositionAndRotation(new Vector3(spot.X, 0f, spot.Z), Quaternion.Euler(0f, spot.Turn, 0f));
        model.transform.localScale = Vector3.one * spot.Scale;
        if (spot.Model.StartsWith("Tree_", StringComparison.Ordinal)) view.AddTree(model.transform);
        else if (place == null) foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true)) SceneryView.MarkIfSmall(part);
        PlaceFacts facts = book.Find(spot.Model);
        if (facts == null) return;
        foreach (PlaceSolid solid in facts.solids) AddWall(model.transform, spot, solid);
        foreach (PlaceLamp lamp in facts.lamps) lamps.Add(ToWorld(spot, lamp.Position), lamp.tone, lamp.radius, lamp.power);
        foreach (PlaceMark mark in facts.marks) AddMark(model.transform, spot, place, mark);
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
        switch (mark.name)
        {
            case "smoke": chimneys.Add(position); break;
            case "perch": perches.Add(position); break;
            case "sails":
                if (!BerneoxModels.TrySpawn("Place_Windmill_Sails", model, out GameObject blades)) break;
                sails = blades.transform;
                sails.localPosition = mark.Position;
                break;
            case "search":
                if (place == null) break;
                SearchSpot search = new GameObject("Search " + place.Name).AddComponent<SearchSpot>();
                search.transform.SetParent(transform, false);
                search.transform.position = position;
                search.Configure(place);
                searches.Add(search);
                break;
        }
    }

    private static Vector3 ToWorld(Spot spot, Vector3 local) =>
        new Vector3(spot.X, 0f, spot.Z) + Quaternion.Euler(0f, spot.Turn, 0f) * local * spot.Scale;
}
