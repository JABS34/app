using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Keeps the forest readable and cheap to draw: trees that would cover the survivor leave only their
/// shadow, and small scenery stops being drawn where the fog already hides it.
/// </summary>
public sealed class SceneryView : MonoBehaviour
{
    /// <summary>Things that stop being drawn a little before the haze hides them.</summary>
    public const int DetailLayer = 8;
    private const float DetailDistance = 42f;
    private const float DetailSize = 1.6f;
    // Trees in front of the survivor must stay visible while they are being cut.
    private const float ClearBeforePlayer = 2.6f;
    private const float ClearRadius = 2.6f;

    private readonly List<Tree> trees = new List<Tree>();
    private Transform view;

    private void Start()
    {
        Camera main = Camera.main;
        if (main == null) return;
        view = main.transform;
        float[] distances = new float[32];
        distances[DetailLayer] = DetailDistance;
        main.layerCullDistances = distances;
    }

    public void AddTree(Transform root) =>
        trees.Add(new Tree { Root = root, Parts = root.GetComponentsInChildren<Renderer>(true) });

    public static void MarkIfSmall(Renderer item)
    {
        if (item.bounds.size.magnitude < DetailSize) item.gameObject.layer = DetailLayer;
    }

    private void LateUpdate()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (view == null || session == null) return;
        Vector3 from = view.position;
        Vector3 path = session.Player.transform.position - from;
        path.y = 0f;
        float length = path.magnitude;
        path = length > 0.01f ? path / length : Vector3.forward;
        length = Mathf.Max(0f, length - ClearBeforePlayer);
        foreach (Tree tree in trees)
        {
            Vector3 offset = tree.Root.position - from;
            offset.y = 0f;
            Vector3 nearest = path * Mathf.Clamp(Vector3.Dot(offset, path), 0f, length);
            bool covers = (offset - nearest).sqrMagnitude < ClearRadius * ClearRadius;
            if (covers == tree.Hidden) continue;
            tree.Hidden = covers;
            foreach (Renderer part in tree.Parts)
                part.shadowCastingMode = covers ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }

    private sealed class Tree
    {
        public Transform Root;
        public Renderer[] Parts;
        public bool Hidden;
    }
}
