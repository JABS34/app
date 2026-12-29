using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Loose material lying on the ground: loot from zombies and the first supplies.</summary>
public sealed class PrototypeResourcePickup : SurvivalInteractable
{
    private const float LootLifetime = 90f;
    private const float RestHeight = 0.30f;
    private static readonly Dictionary<Color, Material> ResourceMaterials = new Dictionary<Color, Material>();
    [SerializeField] private ItemId resourceType;
    [SerializeField, Min(1)] private int amount = 1;

    private ItemStack dropped;
    // It is still there until the frame ends, and the button and the magnet can both reach it before that.
    private bool taken;

    public ItemId Item => resourceType;
    public int Amount => amount;
    /// <summary>Something found in the forest, and not what the player left on the ground.</summary>
    public bool IsLoose => dropped.IsEmpty;
    /// <summary>It is already on its way to the backpack.</summary>
    public bool IsPulled { get; set; }
    public override bool IsAvailable(SurvivalSession session) => !IsPulled && !taken;
    public override string Verb => "Recoger";
    public override float RepeatSeconds => 0.25f;
    public override string GestureWith(ItemId? tool) => "PickUp";
    public override string Icon => HudFormat.Icon(resourceType);
    public override string Label => ItemCatalog.Get(resourceType).Name + (amount > 1 ? " x" + amount : string.Empty);
    public override float LabelHeight => 0.75f;
    public override Color? Glow => GetResourceColor(resourceType);
    protected override bool CanGlow => true;

    public override void Interact(SurvivalSession session)
    {
        if (taken) return;
        taken = dropped.IsEmpty ? session.TryCollect(resourceType, amount) : session.TryPickBack(dropped);
        if (taken) Destroy(gameObject);
    }

    /// <summary>Lies on the ground, under wherever it was.</summary>
    public override float LiftOfGlow => RestHeight - 0.05f;

    public void Rest() => transform.position = ForestGround.Floor(transform.position, RestHeight);

    /// <summary>Loot that disappears by itself so long runs do not fill the forest with objects.</summary>
    public static void SpawnLoot(Vector3 position, ItemId type, int count) =>
        Destroy(Spawn(position, type, count).gameObject, LootLifetime);

    /// <summary>Something the player left on the ground. It stays there until it is picked up.</summary>
    public static void SpawnDropped(Vector3 position, ItemStack stack) =>
        Spawn(position, stack.Item, stack.Amount).dropped = stack;

    public static PrototypeResourcePickup Spawn(Vector3 position, ItemId type, int count)
    {
        GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickup.name = "Recurso_" + type;
        pickup.transform.position = ForestGround.Floor(position, RestHeight);
        pickup.transform.localScale = Vector3.one;
        Collider collider = pickup.GetComponent<Collider>();
        collider.isTrigger = true;
        pickup.GetComponent<SphereCollider>().radius = 0.75f;
        PrototypeResourcePickup component = pickup.AddComponent<PrototypeResourcePickup>();
        component.resourceType = type;
        component.amount = Mathf.Max(1, count);
        component.RefreshVisual();
        return component;
    }

    public void RefreshVisual()
    {
        transform.localScale = Vector3.one;
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null) sphere.radius = 0.75f;
        Renderer rootRenderer = GetComponent<Renderer>();
        if (rootRenderer != null) rootRenderer.enabled = false;
        Transform baked = transform.Find("Resource_Visual");
        if (Application.isPlaying && BerneoxModels.Has("Item_" + resourceType))
        {
            if (transform.Find("Resource_Model") != null) return;
            // Pickups saved in the scene carry the old shapes.
            if (baked != null) baked.gameObject.SetActive(false);
            Transform holder = new GameObject("Resource_Model").transform;
            holder.SetParent(transform, false);
            // Modelled props rest on the ground, 0.30 m below this object's origin.
            holder.localPosition = Vector3.down * 0.30f;
            BerneoxModels.TrySpawn("Item_" + resourceType, holder, out _);
            return;
        }
        if (baked != null) return;

        Transform visual = new GameObject("Resource_Visual").transform;
        visual.SetParent(transform, false);
        Material main = GetMaterial(resourceType, GetResourceColor(resourceType));
        Material dark = GetMaterial(resourceType, Color.Lerp(GetResourceColor(resourceType), Color.black, 0.38f));
        Material accent = GetMaterial(resourceType, Color.Lerp(GetResourceColor(resourceType), Color.white, 0.42f));

        switch (resourceType)
        {
            case ItemId.Wood:
                ResourcePart(PrimitiveType.Cylinder, "Cut Log", visual, new Vector3(-0.08f, -0.10f, 0f), new Vector3(0.22f, 0.48f, 0.22f), main, Quaternion.Euler(90f, 0f, 68f));
                ResourcePart(PrimitiveType.Cylinder, "Split Log", visual, new Vector3(0.10f, -0.02f, 0.08f), new Vector3(0.18f, 0.38f, 0.18f), dark, Quaternion.Euler(90f, 0f, -28f));
                ResourcePart(PrimitiveType.Cylinder, "Short Branch", visual, new Vector3(0f, 0.08f, -0.1f), new Vector3(0.11f, 0.35f, 0.11f), accent, Quaternion.Euler(90f, 0f, 14f));
                break;
            case ItemId.Stone:
                ResourcePart(PrimitiveType.Sphere, "Stone Chunk A", visual, new Vector3(-0.18f, -0.10f, 0f), new Vector3(0.42f, 0.32f, 0.36f), main, Quaternion.Euler(18f, 24f, 7f));
                ResourcePart(PrimitiveType.Sphere, "Stone Chunk B", visual, new Vector3(0.15f, -0.14f, 0.06f), new Vector3(0.36f, 0.28f, 0.34f), dark, Quaternion.Euler(0f, 51f, 16f));
                ResourcePart(PrimitiveType.Sphere, "Stone Chip", visual, new Vector3(0.02f, 0.10f, -0.13f), new Vector3(0.26f, 0.22f, 0.22f), accent, Quaternion.Euler(30f, 6f, 2f));
                break;
            case ItemId.Fiber:
                ResourcePart(PrimitiveType.Capsule, "Fiber Bundle A", visual, new Vector3(-0.18f, 0f, 0f), new Vector3(0.12f, 0.42f, 0.12f), main, Quaternion.Euler(4f, 0f, 19f));
                ResourcePart(PrimitiveType.Capsule, "Fiber Bundle B", visual, new Vector3(0f, 0f, 0.04f), new Vector3(0.12f, 0.45f, 0.12f), accent, Quaternion.Euler(-8f, 0f, -12f));
                ResourcePart(PrimitiveType.Capsule, "Fiber Bundle C", visual, new Vector3(0.18f, 0f, -0.01f), new Vector3(0.12f, 0.38f, 0.12f), dark, Quaternion.Euler(0f, 0f, -24f));
                ResourcePart(PrimitiveType.Cylinder, "Fiber Tie", visual, new Vector3(0f, -0.05f, 0f), new Vector3(0.2f, 0.08f, 0.2f), dark, Quaternion.identity);
                break;
            case ItemId.Scrap:
                ResourcePart(PrimitiveType.Cube, "Bent Metal Plate", visual, new Vector3(-0.12f, -0.04f, 0f), new Vector3(0.54f, 0.13f, 0.36f), main, Quaternion.Euler(12f, 0f, -13f));
                ResourcePart(PrimitiveType.Cube, "Rusty Metal Fragment", visual, new Vector3(0.16f, 0.08f, 0.02f), new Vector3(0.35f, 0.14f, 0.28f), dark, Quaternion.Euler(-8f, 17f, 19f));
                ResourcePart(PrimitiveType.Cylinder, "Exposed Bolt", visual, new Vector3(0f, 0.17f, 0.13f), new Vector3(0.08f, 0.10f, 0.08f), accent, Quaternion.identity);
                break;
            case ItemId.Food:
                ResourcePart(PrimitiveType.Cube, "Ration Pouch", visual, new Vector3(0f, -0.02f, 0f), new Vector3(0.44f, 0.50f, 0.30f), main, Quaternion.Euler(0f, 0f, -8f));
                ResourcePart(PrimitiveType.Cube, "Ration Seal", visual, new Vector3(0f, 0.24f, 0f), new Vector3(0.46f, 0.08f, 0.31f), dark, Quaternion.Euler(0f, 0f, -8f));
                ResourcePart(PrimitiveType.Cube, "Medical Cross Horizontal", visual, new Vector3(0f, 0f, 0.157f), new Vector3(0.24f, 0.07f, 0.025f), ColorMaterial(Color.white), Quaternion.identity);
                ResourcePart(PrimitiveType.Cube, "Medical Cross Vertical", visual, new Vector3(0f, 0f, 0.17f), new Vector3(0.07f, 0.24f, 0.025f), ColorMaterial(Color.white), Quaternion.identity);
                break;
        }
    }

    private static Transform ResourcePart(PrimitiveType type, string name, Transform parent, Vector3 position,
        Vector3 scale, Material material, Quaternion rotation)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localRotation = rotation;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            if (Application.isPlaying) Destroy(collider);
            else DestroyImmediate(collider);
        }
        return part.transform;
    }

    private static Material GetMaterial(ItemId type, Color color)
    {
        if (ResourceMaterials.TryGetValue(color, out Material existing) && existing != null) return existing;
        Material created = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        created.color = color;
        if (created.HasProperty("_EmissionColor"))
        {
            created.EnableKeyword("_EMISSION");
            created.SetColor("_EmissionColor", color * 0.22f);
        }
        ResourceMaterials[color] = created;
        return created;
    }

    private static Material ColorMaterial(Color color)
    {
        return GetMaterial(ItemId.Food, color);
    }

    public static Color GetResourceColor(ItemId type)
    {
        switch (type)
        {
            case ItemId.Wood: return new Color(0.76f, 0.44f, 0.2f);
            case ItemId.Stone: return new Color(0.62f, 0.66f, 0.72f);
            case ItemId.Fiber: return new Color(0.53f, 0.78f, 0.42f);
            case ItemId.Food: return new Color(0.93f, 0.3f, 0.34f);
            default: return new Color(0.58f, 0.68f, 0.76f);
        }
    }

    private void Awake()
    {
        // The prototype uses a level ground plane at y=0. Keep pickups resting on it;
        // they should not hover or drift while the player is trying to collect them.
        Rest();
    }

    private void Start() => RefreshVisual();
}
