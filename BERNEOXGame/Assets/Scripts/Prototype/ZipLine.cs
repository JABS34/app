using Berneox.Survival;
using UnityEngine;

/// <summary>
/// A cable between a mast and a post: the ladder that is climbed, the cable itself and the bar that
/// goes down it with whoever hangs from it, and comes back alone afterwards.
/// </summary>
public sealed class ZipLine : SurvivalInteractable
{
    private const int Pieces = 14, Sides = 4;
    private const float Thickness = 0.022f;
    // Metres per second at which the bar goes back up to the mast.
    private const float ReturnSpeed = 7f;

    private ZipRoute route;
    private Transform bar;
    private PrototypePlayerController rider;
    private float share;

    public ZipRoute Route => route;
    /// <summary>The bar is at the mast, ready for somebody.</summary>
    public bool IsReady => share <= 0f && rider == null;

    public override string Verb => "Subir";
    public override string Icon => "zip";
    public override string Label => IsReady ? "Tirolesa" : "La barra vuelve…";
    public override float LabelHeight => 1.7f;
    public override float InteractionRange => 2f;
    // The body has its own way up the ladder.
    public override string GestureWith(ItemId? tool) => "None";
    public override Vector3 InteractionPoint => new Vector3(route.FootX, 0f, route.FootZ);

    public override bool IsAvailable(SurvivalSession session) => !session.Movement.IsRiding && !session.Movement.IsGrabbed;

    public override void Interact(SurvivalSession session)
    {
        if (!IsReady)
        {
            BerneoxSound.Play(Sfx.Denied, 0.5f);
            return;
        }
        if (session.Movement.TryRide(route)) rider = session.Movement;
    }

    public void Configure(ZipRoute along, SurvivalWorld world, SceneryView view)
    {
        route = along;
        transform.position = new Vector3(route.FromX, 0f, route.FromZ);
        world.Later(route.FromX, route.FromZ, () => Dress(view));
    }

    private void Dress(SceneryView view)
    {
        GameObject cable = new GameObject("Cable");
        cable.transform.SetParent(transform, false);
        Mesh mesh = Stretch();
        cable.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer skin = cable.AddComponent<MeshRenderer>();
        skin.sharedMaterial = BerneoxModels.GetMaterial("Wood");
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        view.Add(skin);
        if (!BerneoxModels.TrySpawn("Zip_Handle", transform, out GameObject handle)) return;
        bar = handle.transform;
        bar.localRotation = Quaternion.Euler(0f, route.Turn, 0f);
        foreach (Renderer part in handle.GetComponentsInChildren<Renderer>(true)) SceneryView.MarkIfSmall(part);
        PutBar();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || bar == null) return;
        if (rider != null)
        {
            if (rider.Route == route) share = rider.RideShare;
            else rider = null;
        }
        else if (share > 0f) share = Mathf.Max(0f, share - ReturnSpeed / route.Length * Time.deltaTime);
        else return;
        PutBar();
    }

    private void PutBar() => bar.localPosition = Along(Mathf.Max(share, 0.35f / route.Length)) - transform.position;

    private Vector3 Along(float at) =>
        new Vector3(Mathf.Lerp(route.FromX, route.ToX, at), route.HeightAt(at), Mathf.Lerp(route.FromZ, route.ToZ, at));

    /// <summary>One mesh for the whole cable, with the little that it hangs in the middle.</summary>
    private Mesh Stretch()
    {
        var points = new Vector3[(Pieces + 1) * Sides];
        var tones = new Color[points.Length];
        var normals = new Vector3[points.Length];
        var triangles = new int[Pieces * Sides * 6];
        Quaternion heading = Quaternion.Euler(0f, route.Turn, 0f);
        for (int i = 0; i <= Pieces; i++)
        {
            Vector3 center = Along(i / (float)Pieces) - transform.position;
            for (int k = 0; k < Sides; k++)
            {
                float angle = (k + 0.5f) * Mathf.PI * 2f / Sides;
                Vector3 away = heading * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                points[i * Sides + k] = center + away * Thickness;
                normals[i * Sides + k] = away;
                // Green is the light that reaches it: nothing covers a cable.
                tones[i * Sides + k] = new Color(0f, 1f, 0f, 1f);
            }
        }
        int t = 0;
        for (int i = 0; i < Pieces; i++)
            for (int k = 0; k < Sides; k++)
            {
                int a = i * Sides + k, b = i * Sides + (k + 1) % Sides, c = a + Sides, d = b + Sides;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
            }
        var mesh = new Mesh { name = "Cable" };
        mesh.vertices = points;
        mesh.normals = normals;
        mesh.colors = tones;
        mesh.uv = new Vector2[points.Length];
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    private void OnDestroy()
    {
        Transform cable = transform.Find("Cable");
        if (cable != null) Destroy(cable.GetComponent<MeshFilter>().sharedMesh);
    }
}
