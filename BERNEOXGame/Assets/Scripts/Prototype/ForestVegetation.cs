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

    public static void Build(Transform parent, ForestPlan plan)
    {
        Transform plants = new GameObject("Undergrowth").transform;
        plants.SetParent(parent, false);
        Join(plants, plan.Plants, PieceSize, false, SceneryView.DetailLayer);

        Transform edge = new GameObject("Border forest").transform;
        edge.SetParent(parent, false);
        var far = new List<Spot>();
        foreach (Spot tree in plan.BorderTrees)
        {
            if (Mathf.Max(Mathf.Abs(tree.X), Mathf.Abs(tree.Z)) - ForestPlan.Border > SimpleFrom) { far.Add(tree); continue; }
            if (BerneoxModels.TrySpawn(tree.Model, edge, out GameObject pine)) Place(pine.transform, tree);
        }
        Join(edge, far, FarPieceSize, true, 0);
    }

    public static void Place(Transform item, Spot spot)
    {
        item.SetPositionAndRotation(new Vector3(spot.X, ForestGround.HeightAt(spot.X, spot.Z), spot.Z), Quaternion.Euler(0f, spot.Turn, 0f));
        item.localScale = Vector3.one * spot.Scale;
    }

    private static void Join(Transform parent, IReadOnlyList<Spot> spots, float size, bool simple, int layer)
    {
        var pieces = new Dictionary<Vector2Int, List<CombineInstance>>();
        foreach (Spot spot in spots)
        {
            Mesh shape = BerneoxModels.GetMesh(spot.Model, simple);
            if (shape == null) continue;
            var cell = new Vector2Int(Mathf.FloorToInt(spot.X / size), Mathf.FloorToInt(spot.Z / size));
            if (!pieces.TryGetValue(cell, out List<CombineInstance> piece)) pieces[cell] = piece = new List<CombineInstance>();
            piece.Add(new CombineInstance
            {
                mesh = shape,
                transform = Matrix4x4.TRS(new Vector3(spot.X, ForestGround.HeightAt(spot.X, spot.Z), spot.Z), Quaternion.Euler(0f, spot.Turn, 0f), Vector3.one * spot.Scale)
            });
        }
        Material paint = BerneoxModels.GetMaterial("Leaves");
        foreach (List<CombineInstance> piece in pieces.Values)
        {
            var part = new List<CombineInstance>();
            int vertices = 0;
            foreach (CombineInstance item in piece)
            {
                if (vertices + item.mesh.vertexCount > VertexLimit) { CreatePiece(parent, part, paint, layer); part.Clear(); vertices = 0; }
                part.Add(item);
                vertices += item.mesh.vertexCount;
            }
            if (part.Count > 0) CreatePiece(parent, part, paint, layer);
        }
    }

    private static void CreatePiece(Transform parent, List<CombineInstance> parts, Material paint, int layer)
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
    }
}
