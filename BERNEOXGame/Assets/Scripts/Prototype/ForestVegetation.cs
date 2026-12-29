using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Undergrowth and the trees beyond the border. Thousands of small plants are joined into one mesh
/// per piece of forest, so that they cost a handful of draw calls.
/// </summary>
public static class ForestVegetation
{
    private const float PieceSize = 16f;
    private const float FarPieceSize = 25f;
    // Beyond this distance from the border the trees are only seen from afar.
    private const float SimpleFrom = 6f;
    private const int VertexLimit = 60000;

    /// <summary>Sorts everything that grows by squares of land and leaves each one for its turn.</summary>
    public static void Build(SurvivalWorld world, ForestPlan plan, SceneryView view)
    {
        Transform plants = new GameObject("Undergrowth").transform;
        plants.SetParent(world.transform, false);
        Join(world, view, plants, plan.Plants, PieceSize, false, SceneryView.DetailLayer, "Leaves");
        // The lines and kerbs of the streets.
        if (Zone.Current.Paint.Length > 0) Join(world, view, plants, Zone.Current.Paint, PieceSize, false, 0, "Props");

        Transform edge = new GameObject("Border forest").transform;
        edge.SetParent(world.transform, false);
        if (Zone.Current.Backdrop.Length > 0)
        {
            Join(world, view, edge, plan.BorderTrees, FarPieceSize, false, 0, "Props");
            return;
        }
        var far = new List<Spot>();
        foreach (Spot tree in plan.BorderTrees)
        {
            if (Mathf.Max(Mathf.Abs(tree.X), Mathf.Abs(tree.Z)) - ForestPlan.Border > SimpleFrom) { far.Add(tree); continue; }
            world.Later(tree.X, tree.Z, () =>
            {
                if (!BerneoxModels.TrySpawn(tree.Model, edge, out GameObject pine)) return;
                Place(pine.transform, tree);
                foreach (Renderer part in pine.GetComponentsInChildren<Renderer>(true)) view.Add(part);
            });
        }
        Join(world, view, edge, far, FarPieceSize, true, 0, "Leaves");
    }

    public static void Place(Transform item, Spot spot)
    {
        // What is long and low lies on its slope. The rest stands straight.
        Quaternion turn = Quaternion.Euler(0f, spot.Turn, 0f);
        item.SetPositionAndRotation(ForestGround.At(spot.X, spot.Z), Lies(spot.Model) ? ForestGround.Tilt(spot.X, spot.Z) * turn : turn);
        item.localScale = Vector3.one * spot.Scale;
    }

    private static bool Lies(string model)
    {
        foreach (string low in Low) if (model.StartsWith(low, System.StringComparison.Ordinal)) return true;
        return false;
    }

    private static readonly string[] Low = { "Wreck_", "Prop_Fence", "Prop_Hay", "Prop_Cart", "Log_", "Omen_Ring", "Omen_Grave" };

    private static void Join(SurvivalWorld world, SceneryView view, Transform parent, IReadOnlyList<Spot> spots, float size, bool simple, int layer, string paint)
    {
        var pieces = new Dictionary<Vector2Int, List<Spot>>();
        foreach (Spot spot in spots)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(spot.X / size), Mathf.FloorToInt(spot.Z / size));
            if (!pieces.TryGetValue(cell, out List<Spot> piece)) pieces[cell] = piece = new List<Spot>();
            piece.Add(spot);
        }
        foreach (KeyValuePair<Vector2Int, List<Spot>> piece in pieces)
            world.Later((piece.Key.x + 0.5f) * size, (piece.Key.y + 0.5f) * size, () => Join(view, parent, piece.Value, simple, layer, BerneoxModels.GetMaterial(paint)));
    }

    private static void Join(SceneryView view, Transform parent, List<Spot> piece, bool simple, int layer, Material paint)
    {
        var part = new List<CombineInstance>();
        int vertices = 0;
        foreach (Spot spot in piece)
        {
            Mesh shape = BerneoxModels.GetMesh(spot.Model, simple);
            if (shape == null) continue;
            if (vertices + shape.vertexCount > VertexLimit) { view.Add(CreatePiece(parent, part, paint, layer)); part.Clear(); vertices = 0; }
            part.Add(new CombineInstance
            {
                mesh = shape,
                transform = Matrix4x4.TRS(ForestGround.At(spot.X, spot.Z), Quaternion.Euler(0f, spot.Turn, 0f), Vector3.one * spot.Scale)
            });
            vertices += shape.vertexCount;
        }
        if (part.Count > 0) view.Add(CreatePiece(parent, part, paint, layer));
    }

    private static Renderer CreatePiece(Transform parent, List<CombineInstance> parts, Material paint, int layer)
    {
        Mesh joined = new Mesh { name = "Plants" };
        joined.CombineMeshes(parts.ToArray(), true, true);
        // The copy in main memory is not needed once the graphics card has it.
        joined.UploadMeshData(true);
        GameObject piece = new GameObject("Plants") { layer = layer };
        piece.transform.SetParent(parent, false);
        piece.AddComponent<MeshFilter>().sharedMesh = joined;
        MeshRenderer view = piece.AddComponent<MeshRenderer>();
        view.sharedMaterial = paint;
        view.shadowCastingMode = ShadowCastingMode.Off;
        return view;
    }
}
