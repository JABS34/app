using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public enum BuildState
{
    Ready,
    OutsideZone,
    Occupied,
    NeedsDoorway,
    NeedsWalls,
    SomethingInTheWay,
    MissingMaterials
}

/// <summary>Build mode: a ghost ahead of the player that snaps to the yard's grid.</summary>
public sealed class PrototypeShelterBuilder : MonoBehaviour
{
    private const float GhostDistance = 2f;
    private const float TurnMargin = 1.25f;
    private const float PinRelease = 3.5f;
    private static readonly Collider[] Overlaps = new Collider[24];

    private readonly Dictionary<ShelterSlot, PrototypeShelterPiece> structures = new Dictionary<ShelterSlot, PrototypeShelterPiece>();
    private readonly Dictionary<ShelterSlot, PrototypeShelterPiece> doors = new Dictionary<ShelterSlot, PrototypeShelterPiece>();
    // Made when the land is already known: before that it would be the one of the run before.
    private ShelterGrid grid;
    private bool closedIn;

    private GameObject ghost;
    private ShelterPieceType ghostType;
    private bool ghostIsValid;
    private ShelterSlot slot;
    private int quarterTurns;
    private bool facesAlongX;
    private Vector3? pinnedPoint;
    private Vector3 pinnedFrom;

    public bool IsBuilding { get; private set; }
    public ShelterPieceType Selected { get; private set; } = ShelterPieceType.Wall;
    public BuildState State { get; private set; }
    public int PieceCount => Grid.Count;
    private ShelterGrid Grid => grid ?? (grid = new ShelterGrid(SurvivalWorld.YardCenter.x, SurvivalWorld.YardCenter.z, SurvivalWorld.YardRadius));

    /// <summary>
    /// The survivor is inside and there is no way in: only then the horde goes against the walls. Whoever is
    /// outside is what the horde wants, and the shelter is just something to walk around.
    /// </summary>
    public bool ClosesIn => closedIn;

    /// <summary>Piece already standing in the highlighted slot, which can be taken down.</summary>
    public PrototypeShelterPiece PieceInSlot =>
        IsBuilding && (Selected == ShelterPieceType.Door ? doors : structures).TryGetValue(slot, out PrototypeShelterPiece piece) ? piece : null;

    public event Action ModeChanged;
    public event Action PiecePlaced;

    public bool IsUnderRoof(Vector3 position) => Grid.IsUnderRoof(position.x, position.z);

    /// <summary>Looks again at whether the survivor is closed in. The world asks before each search of the ways.</summary>
    public void Look(Vector3 survivor) => closedIn = PieceCount > 0 && Grid.IsClosedIn(survivor.x, survivor.z, IsDoorOpen);

    /// <summary>Something has been built, has fallen, or a door has been opened or closed.</summary>
    public void RefreshWays()
    {
        if (SurvivalWorld.Current == null) return;
        Grid.Close(SurvivalWorld.Current.Ways, IsDoorOpen);
        if (SurvivalSession.Current != null) Look(SurvivalSession.Current.Player.transform.position);
    }

    private bool IsDoorOpen(ShelterSlot at) => !doors.TryGetValue(at, out PrototypeShelterPiece door) || door.IsOpen;

    public bool Begin()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session.Horde.HordeActive)
        {
            session.ShowMessage("Construye cuando termine la horda");
            return false;
        }
        Vector3 offset = session.Player.transform.position - SurvivalWorld.YardCenter;
        offset.y = 0f;
        if (offset.magnitude > SurvivalWorld.YardRadius + 9f)
        {
            session.ShowMessage("Vuelve al campamento para construir: el claro está junto a la hoguera");
            return false;
        }
        IsBuilding = true;
        pinnedPoint = null;
        ModeChanged?.Invoke();
        return true;
    }

    public void End()
    {
        if (!IsBuilding) return;
        IsBuilding = false;
        if (ghost != null) Destroy(ghost);
        ghost = null;
        ModeChanged?.Invoke();
    }

    public void Select(ShelterPieceType type)
    {
        Selected = type;
        ModeChanged?.Invoke();
    }

    public void Rotate() => quarterTurns = (quarterTurns + 1) % 4;

    public bool TryPlace()
    {
        if (!IsBuilding) return false;
        SurvivalSession session = SurvivalSession.Current;
        RefreshState(session);
        ShelterPieceDefinition definition = ShelterCatalog.Get(Selected);
        if (State != BuildState.Ready || !Grid.TryAdd(Selected, slot)) return false;
        session.Backpack.TrySpend(definition.Costs);
        CreatePiece(Selected, slot);
        RefreshWays();
        BerneoxSound.Play(Sfx.Build, 0.8f);
        PiecePlaced?.Invoke();
        pinnedPoint = null;
        return true;
    }

    /// <summary>Takes down the highlighted piece and returns half of what it cost.</summary>
    public bool TryDismantle()
    {
        PrototypeShelterPiece piece = PieceInSlot;
        if (piece == null) return false;
        SurvivalSession session = SurvivalSession.Current;
        bool leftOnGround = false;
        foreach (ItemCost cost in ShelterCatalog.Get(piece.PieceType).Costs)
        {
            int refund = cost.Amount / 2;
            if (refund == 0 || session.Backpack.TryAdd(cost.Item, refund)) continue;
            session.LeaveOnGround(new ItemStack { Item = cost.Item, Amount = refund });
            leftOnGround = true;
        }
        Demolish(piece);
        BerneoxSound.Play(Sfx.Dismantle, 0.8f);
        session.ShowMessage(leftOnGround ? "Mochila llena. El material queda en el suelo." : "Pieza retirada. Recuperas la mitad del material.");
        return true;
    }

    /// <summary>Removes a piece and whatever was resting on it.</summary>
    public void Demolish(PrototypeShelterPiece piece)
    {
        List<KeyValuePair<ShelterPieceType, ShelterSlot>> fallen = Grid.Remove(piece.PieceType, piece.Slot);
        Remove(piece.PieceType, piece.Slot);
        foreach (KeyValuePair<ShelterPieceType, ShelterSlot> entry in fallen) Remove(entry.Key, entry.Value);
        RefreshWays();
    }

    private void Remove(ShelterPieceType type, ShelterSlot at)
    {
        Dictionary<ShelterSlot, PrototypeShelterPiece> pieces = type == ShelterPieceType.Door ? doors : structures;
        if (!pieces.TryGetValue(at, out PrototypeShelterPiece piece)) return;
        pieces.Remove(at);
        Destroy(piece.gameObject);
    }

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || Time.timeScale <= 0f) return;
        if (!IsBuilding) return;
        if (session.Horde.HordeActive || !session.Player.IsAlive)
        {
            End();
            return;
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame) Rotate();
        if (!PrototypeFollowCamera.IsFirstPerson) ReadWorldTap();
        RefreshState(session);
        RefreshGhost();
    }

    private void RefreshState(SurvivalSession session)
    {
        Transform player = session.Player.transform;
        if (pinnedPoint.HasValue && (player.position - pinnedFrom).sqrMagnitude > PinRelease * PinRelease) pinnedPoint = null;
        bool looks = PrototypeFollowCamera.IsFirstPerson;
        // The finger that looks around would choose a place at every touch, so there the look chooses it.
        if (looks) pinnedPoint = null;
        float gaze = looks ? PrototypeFollowCamera.Current.Gaze : 0f;
        float ahead = looks ? FirstPerson.PlaceAhead(player.position.y + FirstPerson.EyeHeight, gaze) : GhostDistance;
        Vector3 aim = pinnedPoint ?? player.position + player.forward * ahead;
        // Pieces cross the way the survivor looks; the margin keeps them from flickering on diagonals.
        float along = Mathf.Abs(player.forward.x), across = Mathf.Abs(player.forward.z);
        if (facesAlongX ? across > along * TurnMargin : along > across * TurnMargin) facesAlongX = !facesAlongX;
        slot = Grid.SnapInside(Selected, aim.x, aim.z, quarterTurns + (facesAlongX ? 1 : 0));
        if (Selected == ShelterPieceType.Roof && !pinnedPoint.HasValue && (looks && gaze < FirstPerson.RoofLook || Grid.Check(Selected, slot) != PlacementCheck.Valid))
        {
            // Inside a finished room the roof goes overhead, not over the next cell.
            ShelterSlot overhead = Grid.Snap(Selected, player.position.x, player.position.z, 0);
            if (Grid.Check(Selected, overhead) == PlacementCheck.Valid) slot = overhead;
        }

        switch (Grid.Check(Selected, slot))
        {
            case PlacementCheck.OutsideZone: State = BuildState.OutsideZone; return;
            case PlacementCheck.Occupied: State = BuildState.Occupied; return;
            case PlacementCheck.NeedsDoorway: State = BuildState.NeedsDoorway; return;
            case PlacementCheck.NeedsWalls: State = BuildState.NeedsWalls; return;
        }
        if (HasObstacle()) State = BuildState.SomethingInTheWay;
        else State = session.Backpack.Has(ShelterCatalog.Get(Selected).Costs) ? BuildState.Ready : BuildState.MissingMaterials;
    }

    private bool HasObstacle()
    {
        Pose pose = GetPose(slot);
        foreach (Bounds solid in ShelterShapes.Solids(Selected))
        {
            Vector3 extents = solid.extents * 0.96f;
            int count = Physics.OverlapBoxNonAlloc(pose.position + pose.rotation * solid.center + Vector3.up * 0.06f, extents,
                Overlaps, pose.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(Overlaps[i] is MeshCollider) && Overlaps[i].GetComponentInParent<PrototypeShelterPiece>() == null) return true;
        }
        return false;
    }

    private void RefreshGhost()
    {
        bool valid = State == BuildState.Ready;
        if (ghost == null || ghostType != Selected || ghostIsValid != valid)
        {
            if (ghost != null) Destroy(ghost);
            ghost = new GameObject("Build Ghost");
            ShelterShapes.BuildVisuals(Selected, ghost.transform, BerneoxModels.GetMaterial(valid ? "GhostValid" : "GhostBlocked"));
            ghostType = Selected;
            ghostIsValid = valid;
        }
        Pose pose = GetPose(slot);
        ghost.transform.SetPositionAndRotation(pose.position, pose.rotation);
        // A touch larger than the real piece, so the ghost stays readable over an occupied slot.
        ghost.transform.localScale = Vector3.one * 1.015f;
    }

    private Pose GetPose(ShelterSlot at)
    {
        Grid.GetCenter(at, out float x, out float z);
        return new Pose(new Vector3(x, 0f, z), Quaternion.Euler(0f, at.Kind == ShelterSlot.Place.EdgeAlongZ ? 90f : 0f, 0f));
    }

    private void CreatePiece(ShelterPieceType type, ShelterSlot at)
    {
        GameObject root = new GameObject("Shelter_" + type);
        Pose pose = GetPose(at);
        root.transform.SetPositionAndRotation(pose.position, pose.rotation);
        Transform visuals = new GameObject("Visuals").transform;
        visuals.SetParent(root.transform, false);
        Transform hinge = ShelterShapes.BuildVisuals(type, visuals);

        Transform solid = root.transform;
        Vector3 shift = Vector3.zero;
        if (hinge != null)
        {
            // The collider turns with the leaf, so an open door really leaves the way free.
            solid = hinge;
            shift = -hinge.localPosition;
        }
        foreach (Bounds bounds in ShelterShapes.Solids(type))
        {
            BoxCollider box = solid.gameObject.AddComponent<BoxCollider>();
            box.center = bounds.center + shift;
            box.size = bounds.size;
        }

        PrototypeShelterPiece piece = root.AddComponent<PrototypeShelterPiece>();
        piece.Initialize(this, type, at, visuals, hinge);
        (type == ShelterPieceType.Door ? doors : structures)[at] = piece;
    }

    /// <summary>The roof overhead and the pieces between the camera and the survivor leave only their shadow.</summary>
    private void LateUpdate()
    {
        SurvivalSession session = SurvivalSession.Current;
        Camera view = Camera.main;
        if (session == null || view == null || PieceCount == 0) return;
        Vector3 player = session.Player.transform.position;
        Vector3 path = player - view.transform.position;
        Ray sight = new Ray(view.transform.position, path);
        // From inside there is nobody to cover: the walls and the roof are what is seen of the shelter.
        bool outside = !PrototypeFollowCamera.ShowsHands;
        foreach (PrototypeShelterPiece piece in structures.Values)
            piece.SetSeeThrough(outside && piece.Covers(sight, path.magnitude, player));
        foreach (PrototypeShelterPiece piece in doors.Values)
            piece.SetSeeThrough(outside && piece.Covers(sight, path.magnitude, player));
    }


    private void ReadWorldTap()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            foreach (var touch in touchscreen.touches)
                if (touch.press.wasPressedThisFrame && !IsOverInterface(touch.touchId.ReadValue()))
                    PinTo(touch.position.ReadValue());
        }
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !IsOverInterface(PointerInputModule.kMouseLeftId))
            PinTo(mouse.position.ReadValue());
    }

    private static bool IsOverInterface(int pointer) =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointer);

    private void PinTo(Vector2 screenPosition)
    {
        Camera view = Camera.main;
        if (view == null) return;
        Ray ray = view.ScreenPointToRay(screenPosition);
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
        pinnedPoint = ray.GetPoint(distance);
        pinnedFrom = SurvivalSession.Current.Player.transform.position;
    }
}
