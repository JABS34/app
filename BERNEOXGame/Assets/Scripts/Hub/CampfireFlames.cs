using UnityEngine;

/// <summary>
/// The fire of the start screen: tongues that rise and lean each at its own time, and small ones that come
/// off and go up. Nothing turns, because fire does not.
/// </summary>
public sealed class CampfireFlames : MonoBehaviour
{
    private struct Tongue
    {
        public Transform Body;
        public Vector3 Root;
        public float Size, Phase, Yaw;
        /// <summary>It comes off the others and goes out in the air.</summary>
        public bool Loose;
    }

    private const int Sides = 5, Loose = 4;
    private readonly Tongue[] tongues = new Tongue[1 + Sides + Loose];

    /// <summary>From 0, out, to 1. A little more for a flare.</summary>
    public float Level { get; set; } = 1f;
    /// <summary>A gust that lays the fire down, from 0 to 1, and where it blows to.</summary>
    public float Gust { get; set; }
    public Vector3 GustWay { get; set; } = Vector3.right;

    public static CampfireFlames Create(Transform parent, Vector3 position)
    {
        CampfireFlames fire = new GameObject("Flames").AddComponent<CampfireFlames>();
        fire.transform.SetParent(parent, false);
        fire.transform.localPosition = position;
        fire.Build();
        return fire;
    }

    /// <summary>Another colour for the fire, or the one of always.</summary>
    public void Dress(Color? color)
    {
        if (color.HasValue) BerneoxModels.Dye(this, color.Value, true);
        else BerneoxModels.Undye(this, "Hub_Flame_A");
    }

    private void Build()
    {
        for (int i = 0; i < tongues.Length; i++)
        {
            bool first = i == 0, loose = i > Sides;
            float turn = first ? 0f : loose ? (i - Sides) * 360f / Loose + 30f : i * 360f / Sides;
            string model = first ? "Hub_Flame_A" : loose ? "Hub_Flame_C" : "Hub_Flame_B";
            if (!BerneoxModels.TrySpawn(model, transform, out GameObject body)) continue;
            foreach (Renderer view in body.GetComponentsInChildren<Renderer>())
            {
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows = false;
            }
            tongues[i] = new Tongue
            {
                Body = body.transform, Loose = loose, Yaw = turn, Phase = i * 1.73f, Size = first ? 1.25f : loose ? 0.95f : 1f + 0.2f * (i % 2),
                Root = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * (first ? 0f : loose ? 0.24f : 0.17f)
            };
        }
        Move(0.4f);
    }

    private void Update() => Move(BerneoxPreferences.ReducedMotion ? 0.4f : Time.time);

    private void Move(float time)
    {
        float level = Mathf.Max(0f, Level);
        Vector3 blown = transform.InverseTransformDirection(GustWay) * (Gust * 58f);
        foreach (Tongue one in tongues)
        {
            if (one.Body == null) continue;
            if (one.Body.gameObject.activeSelf != level > 0.01f) one.Body.gameObject.SetActive(level > 0.01f);
            if (level <= 0.01f) continue;
            float slow = Mathf.PerlinNoise(time * 1.6f, one.Phase) - 0.5f, quick = Mathf.PerlinNoise(one.Phase, time * 4.2f) - 0.5f;
            Vector3 root = one.Root * Mathf.Lerp(0.4f, 1f, level);
            float tall = one.Size * level * (1f + 0.42f * slow + 0.34f * quick), wide = one.Size * Mathf.Sqrt(level) * (1f - 0.16f * slow + 0.1f * quick);
            if (one.Loose)
            {
                float rise = Mathf.Repeat(time * 0.95f + one.Phase, 1f), life = Mathf.Sin(rise * Mathf.PI);
                root = Vector3.Lerp(root, root * 0.25f, rise) + Vector3.up * (rise * 1.15f * level);
                tall *= life;
                wide *= life * (1f - 0.45f * rise);
            }
            Vector3 lean = new Vector3(blown.z, 0f, -blown.x) + new Vector3(slow + quick * 0.5f, 0f, Mathf.PerlinNoise(time * 1.3f + 9f, one.Phase) - 0.5f) * 20f;
            one.Body.localPosition = root;
            one.Body.localRotation = Quaternion.Euler(lean) * Quaternion.Euler(0f, one.Yaw + 24f * slow, 0f);
            one.Body.localScale = new Vector3(Mathf.Max(0.001f, wide), Mathf.Max(0.001f, tall), Mathf.Max(0.001f, wide));
        }
    }
}
