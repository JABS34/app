using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The houses that can be entered. While the survivor is inside one and is seen from behind, its roof stops being drawn
/// but still gives its shadow, and the camera looks from higher up. Through its own eyes the roof is where it should be.
/// </summary>
public sealed class ForestRooms
{
    private const float InMargin = 0.1f, OutMargin = 0.7f;
    private const string RoofSuffix = "_Roof";

    private readonly List<Room> rooms = new List<Room>();
    private Room open;

    /// <summary>The house where the survivor is now, or null outside.</summary>
    public static Room Inside { get; private set; }

    public IReadOnlyList<Room> All => rooms;

    public ForestRooms() => Inside = null;

    public Room Add(Landmark place, Vector3 center, float turn, Vector3 corner)
    {
        Room room = new Room(place, center, turn, Mathf.Abs(corner.x), Mathf.Abs(corner.z), Mathf.Abs(corner.y));
        rooms.Add(room);
        return room;
    }

    /// <summary>Puts over a house the part of it that can be taken away.</summary>
    public static void Cover(Room room, Transform body, string model, SceneryView view)
    {
        if (!BerneoxModels.TrySpawn(model + RoofSuffix, body, out GameObject roof))
        {
            Debug.LogWarning("Falta el techo de " + model + ".");
            return;
        }
        room.Roof = roof.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer part in room.Roof) view.Add(part);
        // Whoever begins inside was there before the roof.
        if (room.IsOpen) room.Show(false);
    }

    public void Follow(Vector3 survivor)
    {
        if (Inside != null && !Inside.Contains(survivor, OutMargin)) Inside = null;
        for (int i = 0; Inside == null && i < rooms.Count; i++) if (rooms[i].Contains(survivor, -InMargin)) Inside = rooms[i];
        Room wanted = PrototypeFollowCamera.Current != null && PrototypeFollowCamera.Current.Share > 0.5f ? null : Inside;
        if (wanted == open) return;
        open?.Show(true);
        wanted?.Show(false);
        open = wanted;
    }

    public sealed class Room
    {
        public readonly Landmark Place;
        public readonly Vector3 Center;
        public readonly float Turn, HalfWidth, HalfLength, Height;
        internal Renderer[] Roof;
        internal bool IsOpen { get; private set; }
        private readonly Quaternion back;

        internal Room(Landmark place, Vector3 center, float turn, float halfWidth, float halfLength, float height)
        {
            Place = place;
            Center = center;
            Turn = turn;
            HalfWidth = halfWidth;
            HalfLength = halfLength;
            Height = height;
            back = Quaternion.Inverse(Quaternion.Euler(0f, turn, 0f));
        }

        public bool Contains(Vector3 point, float margin)
        {
            Vector3 local = back * (point - Center);
            return Mathf.Abs(local.x) < HalfWidth + margin && Mathf.Abs(local.z) < HalfLength + margin && local.y > -1f && local.y < Height + 1f;
        }

        internal void Show(bool roof)
        {
            IsOpen = !roof;
            if (Roof == null) return;
            foreach (Renderer part in Roof) if (part != null) part.shadowCastingMode = roof ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }
    }
}
