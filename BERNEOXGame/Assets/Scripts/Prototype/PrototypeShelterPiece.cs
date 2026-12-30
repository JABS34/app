using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A piece the player built. It can be damaged, repaired and, when it is a door, opened.</summary>
public sealed class PrototypeShelterPiece : SurvivalInteractable
{
    private const float DoorSwingSpeed = 260f;
    private const float OpenAngle = 100f;
    private const float SightMargin = 0.2f;
    private const float ShakeSeconds = 0.22f;
    private const float BarWidth = 1.1f;

    private PrototypeShelterBuilder owner;
    private ShelterPieceDefinition definition;
    private Transform hinge;
    private Transform bar;
    private Transform barFill;
    private float shakeUntil;
    private bool shaking;
    private Renderer[] parts;
    private Bounds space;
    private bool seeThrough;
    private float doorAngle;
    private Transform visuals;

    public ShelterPieceType PieceType => definition.Type;
    public ShelterSlot Slot { get; private set; }
    public float CurrentHealth { get; private set; }
    public float MaximumHealth => definition.Health;
    public bool IsDamaged => CurrentHealth < MaximumHealth;
    public bool IsOpen { get; private set; }

    public override Vector3 InteractionPoint => transform.position;
    public override float InteractionRange => PieceType == ShelterPieceType.Roof ? 3.2f : 2.6f;
    public override string Verb => IsDamaged && !NeedsQuickDoor ? "Reparar" : IsOpen ? "Cerrar" : "Abrir";

    public override string GestureWith(ItemId? tool) => IsDamaged && !NeedsQuickDoor ? "Repair" : "Push";

    /// <summary>During a horde a door must always answer as a door, even when it is damaged.</summary>
    private bool NeedsQuickDoor => PieceType == ShelterPieceType.Door && SurvivalSession.Current.Horde.HordeActive;

    public void Initialize(PrototypeShelterBuilder builder, ShelterPieceType type, ShelterSlot slot, Transform visualRoot, Transform doorHinge)
    {
        owner = builder;
        definition = ShelterCatalog.Get(type);
        Slot = slot;
        CurrentHealth = definition.Health;
        visuals = visualRoot;
        hinge = doorHinge;
        parts = visualRoot.GetComponentsInChildren<Renderer>();
        space = new Bounds(transform.position, Vector3.zero);
        foreach (Bounds solid in ShelterShapes.Solids(type))
        {
            // Pieces only turn in right angles, so the rotated box still follows the axes.
            Vector3 size = transform.rotation * solid.size;
            space.Encapsulate(new Bounds(transform.TransformPoint(solid.center),
                new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z))));
        }
        space.Expand(SightMargin);
    }

    /// <summary>Whether this piece hides the survivor from the camera.</summary>
    public bool Covers(Ray sight, float distance, Vector3 player)
    {
        if (PieceType == ShelterPieceType.Roof && player.x > space.min.x && player.x < space.max.x
            && player.z > space.min.z && player.z < space.max.z) return true;
        return space.IntersectRay(sight, out float hit) && hit < distance;
    }

    public void SetSeeThrough(bool value)
    {
        if (value == seeThrough) return;
        seeThrough = value;
        foreach (Renderer part in parts) part.shadowCastingMode = value ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }

    public override bool IsAvailable(SurvivalSession session) =>
        !session.Shelter.IsBuilding && (PieceType == ShelterPieceType.Door || IsDamaged);

    public override void Interact(SurvivalSession session)
    {
        if (!IsDamaged || NeedsQuickDoor)
        {
            if (PieceType != ShelterPieceType.Door) return;
            IsOpen = !IsOpen;
            owner.RefreshWays();
            BerneoxSound.PlayAt(Sfx.Door, transform.position, 0.7f);
            return;
        }
        if (!session.Backpack.TrySpend(ShelterCatalog.RepairCost))
        {
            ItemCost cost = ShelterCatalog.RepairCost[0];
            session.ShowMessage("Reparar cuesta " + cost.Amount + " de madera", cost.Item);
            return;
        }
        float amount = ShelterCatalog.RepairAmount
            * (session.Combat.Equipped == ItemId.Hammer ? ShelterCatalog.HammerRepairMultiplier : 1f);
        CurrentHealth = Mathf.Min(MaximumHealth, CurrentHealth + amount);
        RefreshBar();
        BerneoxSound.Play(Sfx.Repair, 0.8f);
        session.ShowMessage(definition.Name + ": " + Mathf.RoundToInt(100f * CurrentHealth / MaximumHealth) + " %");
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || CurrentHealth <= 0f) return;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        shakeUntil = Time.time + ShakeSeconds;
        shaking = true;
        RefreshBar();
        BerneoxSound.PlayAt(CurrentHealth > 0f ? Sfx.WoodHit : Sfx.WoodBreak, transform.position, 0.9f);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Planks(transform.position + Vector3.up, transform.right, CurrentHealth <= 0f);
        if (CurrentHealth <= 0f) owner.Demolish(this);
    }

    private void LateUpdate()
    {
        float swing = IsOpen ? OpenAngle : 0f;
        // A resting door must not move its collider every frame.
        if (hinge != null && doorAngle != swing)
        {
            doorAngle = Mathf.MoveTowards(doorAngle, swing, DoorSwingSpeed * Time.deltaTime);
            hinge.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
        }
        if (shaking)
        {
            float shake = Mathf.Max(0f, shakeUntil - Time.time) / ShakeSeconds * 0.05f;
            shaking = shake > 0f;
            visuals.localPosition = new Vector3(0f, 0f, Mathf.Sin(Time.time * 80f) * shake);
        }
        if (bar == null || !bar.gameObject.activeSelf || !SceneryView.Sees(bar.position, BarWidth)) return;
        Camera view = Camera.main;
        if (view != null) bar.rotation = Quaternion.LookRotation(bar.position - view.transform.position, Vector3.up);
    }

    private void RefreshBar()
    {
        if (bar == null) CreateBar();
        bar.gameObject.SetActive(IsDamaged && CurrentHealth > 0f);
        float ratio = CurrentHealth / MaximumHealth;
        barFill.localScale = new Vector3(BarWidth * ratio, 0.08f, 0.02f);
        barFill.localPosition = new Vector3(-BarWidth * (1f - ratio) * 0.5f, 0f, -0.02f);
        Material material = BerneoxModels.GetMaterial(ratio > 0.45f ? "BarHealthy" : "BarDanger");
        if (material != null) barFill.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void CreateBar()
    {
        bar = new GameObject("Condition Bar").transform;
        bar.SetParent(transform, false);
        bar.localPosition = Vector3.up * (PieceType == ShelterPieceType.Barricade ? 1.35f : PieceType == ShelterPieceType.Roof ? 3.2f : 2.0f);
        BerneoxModels.CreateBox("Back", bar, Vector3.zero, new Vector3(BarWidth + 0.1f, 0.16f, 0.02f), BerneoxModels.GetMaterial("BarBack"));
        barFill = BerneoxModels.CreateBox("Fill", bar, Vector3.zero, new Vector3(BarWidth, 0.08f, 0.02f), BerneoxModels.GetMaterial("BarHealthy"));
    }
}

/// <summary>Shape of every shelter piece: colliders, model and the plank version used if the model is missing.</summary>
public static class ShelterShapes
{
    public const float WallHeight = 2.5f;
    private const float Thickness = 0.2f;
    private const float DoorWidth = 1.2f;
    private const float DoorHeight = 2.05f;

    /// <summary>Boxes that block movement, as centre and size in the piece's own space.</summary>
    public static Bounds[] Solids(ShelterPieceType type)
    {
        const float cell = ShelterGrid.CellSize;
        const float post = (cell - DoorWidth) * 0.5f;
        switch (type)
        {
            case ShelterPieceType.Wall:
                return new[] { new Bounds(new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(cell, WallHeight, Thickness)) };
            case ShelterPieceType.Doorway:
                return new[]
                {
                    new Bounds(new Vector3(-(DoorWidth + post) * 0.5f, WallHeight * 0.5f, 0f), new Vector3(post, WallHeight, Thickness)),
                    new Bounds(new Vector3((DoorWidth + post) * 0.5f, WallHeight * 0.5f, 0f), new Vector3(post, WallHeight, Thickness)),
                    new Bounds(new Vector3(0f, (WallHeight + DoorHeight) * 0.5f, 0f), new Vector3(DoorWidth, WallHeight - DoorHeight, Thickness))
                };
            case ShelterPieceType.Door:
                return new[] { new Bounds(new Vector3(0f, DoorHeight * 0.5f, 0f), new Vector3(DoorWidth, DoorHeight, Thickness * 0.7f)) };
            case ShelterPieceType.Roof:
                return new[] { new Bounds(new Vector3(0f, WallHeight + 0.09f, 0f), new Vector3(cell + 0.2f, 0.18f, cell + 0.2f)) };
            default:
                return new[] { new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(cell, 1f, 0.5f)) };
        }
    }

    /// <summary>Builds the visible part and returns the hinge for doors, or null for everything else.</summary>
    public static Transform BuildVisuals(ShelterPieceType type, Transform parent, Material overrideMaterial = null)
    {
        Transform content = parent;
        Transform hinge = null;
        if (type == ShelterPieceType.Door)
        {
            // Everything hangs from the left edge so the leaf turns around its hinge.
            hinge = new GameObject("Hinge").transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = new Vector3(-DoorWidth * 0.5f, 0f, 0f);
            content = new GameObject("Leaf").transform;
            content.SetParent(hinge, false);
            content.localPosition = new Vector3(DoorWidth * 0.5f, 0f, 0f);
        }

        if (!BerneoxModels.TrySpawn("Shelter_" + type, content, out _))
            foreach (Bounds solid in Solids(type)) BuildPlanks(content, solid, type == ShelterPieceType.Roof);
        if (overrideMaterial != null)
            foreach (Renderer item in parent.GetComponentsInChildren<Renderer>())
            {
                item.sharedMaterial = overrideMaterial;
                item.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        return hinge;
    }

    private static void BuildPlanks(Transform parent, Bounds solid, bool flat)
    {
        Material wood = BerneoxModels.GetMaterial("Wood");
        int planks = Mathf.Max(1, Mathf.RoundToInt((flat ? solid.size.z : solid.size.y) / 0.32f));
        for (int i = 0; i < planks; i++)
        {
            float offset = ((i + 0.5f) / planks - 0.5f) * (flat ? solid.size.z : solid.size.y);
            float inset = i % 2 == 0 ? 1f : 0.985f;
            Vector3 position = solid.center + (flat ? new Vector3(0f, 0f, offset) : new Vector3(0f, offset, 0f));
            Vector3 size = flat
                ? new Vector3(solid.size.x * inset, solid.size.y, solid.size.z / planks - 0.03f)
                : new Vector3(solid.size.x * inset, solid.size.y / planks - 0.03f, solid.size.z);
            BerneoxModels.CreateBox("Plank", parent, position, size, wood);
        }
    }
}
