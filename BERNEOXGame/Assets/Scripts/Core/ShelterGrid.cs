using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>Serialized values: append only.</summary>
    public enum ShelterPieceType
    {
        Wall = 0,
        Barricade = 1,
        Doorway = 2,
        Door = 3,
        Roof = 4
    }

    public sealed class ShelterPieceDefinition
    {
        public readonly ShelterPieceType Type;
        public readonly string Name;
        public readonly float Health;
        public readonly ItemCost[] Costs;

        public ShelterPieceDefinition(ShelterPieceType type, string name, float health, params ItemCost[] costs)
        {
            Type = type;
            Name = name;
            Health = health;
            Costs = costs;
        }
    }

    /// <summary>Building palette. Costs and health are provisional.</summary>
    public static class ShelterCatalog
    {
        public const float RepairAmount = 50f;
        public const float HammerRepairMultiplier = 1.5f;
        public static readonly ItemCost[] RepairCost = { new ItemCost(ItemId.Wood, 2) };

        public static readonly IReadOnlyList<ShelterPieceDefinition> All = new[]
        {
            new ShelterPieceDefinition(ShelterPieceType.Wall, "Pared", 160f, new ItemCost(ItemId.Wood, 8)),
            new ShelterPieceDefinition(ShelterPieceType.Doorway, "Pared con hueco", 140f, new ItemCost(ItemId.Wood, 7)),
            new ShelterPieceDefinition(ShelterPieceType.Door, "Puerta", 100f, new ItemCost(ItemId.Wood, 5), new ItemCost(ItemId.Scrap, 1)),
            new ShelterPieceDefinition(ShelterPieceType.Roof, "Techo", 120f, new ItemCost(ItemId.Wood, 6), new ItemCost(ItemId.Fiber, 2)),
            new ShelterPieceDefinition(ShelterPieceType.Barricade, "Barricada", 90f, new ItemCost(ItemId.Wood, 4))
        };

        public static ShelterPieceDefinition Get(ShelterPieceType type)
        {
            foreach (ShelterPieceDefinition definition in All)
                if (definition.Type == type) return definition;
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown shelter piece");
        }
    }

    /// <summary>
    /// A position on the building grid. Walls sit on the edges between cells and roofs cover
    /// a cell, so neighbouring pieces always meet without gaps.
    /// </summary>
    public readonly struct ShelterSlot : IEquatable<ShelterSlot>
    {
        public enum Place
        {
            /// <summary>Edge that runs along X, on the south side of cell (X, Z).</summary>
            EdgeAlongX,
            /// <summary>Edge that runs along Z, on the west side of cell (X, Z).</summary>
            EdgeAlongZ,
            Cell
        }

        public readonly Place Kind;
        public readonly int X;
        public readonly int Z;

        public ShelterSlot(Place kind, int x, int z)
        {
            Kind = kind;
            X = x;
            Z = z;
        }

        public bool Equals(ShelterSlot other) => Kind == other.Kind && X == other.X && Z == other.Z;
        public override bool Equals(object other) => other is ShelterSlot slot && Equals(slot);
        public override int GetHashCode() => ((int)Kind * 397 ^ X) * 397 ^ Z;
        public override string ToString() => Kind + "(" + X + "," + Z + ")";
    }

    public enum PlacementCheck
    {
        Valid,
        OutsideZone,
        Occupied,
        NeedsDoorway,
        NeedsWalls
    }

    /// <summary>Snapping, occupancy and support rules of the shelter, independent of the engine.</summary>
    public sealed class ShelterGrid
    {
        public const float CellSize = 3f;
        public const int WallsToSupportRoof = 2;

        private readonly float centerX;
        private readonly float centerZ;
        private readonly float radius;
        private readonly Dictionary<ShelterSlot, ShelterPieceType> structures = new Dictionary<ShelterSlot, ShelterPieceType>();
        private readonly HashSet<ShelterSlot> doors = new HashSet<ShelterSlot>();

        public ShelterGrid(float centerX, float centerZ, float radius)
        {
            this.centerX = centerX;
            this.centerZ = centerZ;
            this.radius = radius;
        }

        public int Count => structures.Count + doors.Count;

        /// <summary>
        /// Nearest slot for a piece. Edge pieces use the rotation to choose between walls that
        /// run along X or along Z; doors jump to the closest empty doorway within reach.
        /// </summary>
        public ShelterSlot Snap(ShelterPieceType type, float worldX, float worldZ, int quarterTurns)
        {
            float x = (worldX - centerX) / CellSize;
            float z = (worldZ - centerZ) / CellSize;
            if (type == ShelterPieceType.Roof)
                return new ShelterSlot(ShelterSlot.Place.Cell, Floor(x), Floor(z));
            if (type == ShelterPieceType.Door && TryFindOpenDoorway(worldX, worldZ, out ShelterSlot doorway))
                return doorway;
            return quarterTurns % 2 == 0
                ? new ShelterSlot(ShelterSlot.Place.EdgeAlongX, Floor(x), Floor(z + 0.5f))
                : new ShelterSlot(ShelterSlot.Place.EdgeAlongZ, Floor(x + 0.5f), Floor(z));
        }

        /// <summary>
        /// The same as <see cref="Snap"/>, but whoever aims outside the marked ground gets the nearest place inside it:
        /// there is always somewhere to build.
        /// </summary>
        public ShelterSlot SnapInside(ShelterPieceType type, float worldX, float worldZ, int quarterTurns)
        {
            float x = worldX - centerX, z = worldZ - centerZ, away = (float)Math.Sqrt(x * x + z * z);
            for (float reach = away; ; reach -= CellSize * 0.25f)
            {
                float share = away > 0f ? Math.Max(0f, reach) / away : 0f;
                ShelterSlot slot = Snap(type, centerX + x * share, centerZ + z * share, quarterTurns);
                if (reach <= 0f || IsInside(slot)) return slot;
            }
        }

        private bool IsInside(ShelterSlot slot)
        {
            GetCenter(slot, out float x, out float z);
            return (x - centerX) * (x - centerX) + (z - centerZ) * (z - centerZ) <= radius * radius;
        }

        public void GetCenter(ShelterSlot slot, out float worldX, out float worldZ)
        {
            float x = slot.X + (slot.Kind == ShelterSlot.Place.EdgeAlongZ ? 0f : 0.5f);
            float z = slot.Z + (slot.Kind == ShelterSlot.Place.EdgeAlongX ? 0f : 0.5f);
            worldX = centerX + x * CellSize;
            worldZ = centerZ + z * CellSize;
        }

        public PlacementCheck Check(ShelterPieceType type, ShelterSlot slot)
        {
            if (!IsInside(slot)) return PlacementCheck.OutsideZone;
            if (type == ShelterPieceType.Door)
            {
                if (!structures.TryGetValue(slot, out ShelterPieceType frame) || frame != ShelterPieceType.Doorway)
                    return PlacementCheck.NeedsDoorway;
                return doors.Contains(slot) ? PlacementCheck.Occupied : PlacementCheck.Valid;
            }
            if (structures.ContainsKey(slot)) return PlacementCheck.Occupied;
            if (type == ShelterPieceType.Roof && CountSupports(slot) < WallsToSupportRoof)
                return PlacementCheck.NeedsWalls;
            return PlacementCheck.Valid;
        }

        public bool TryAdd(ShelterPieceType type, ShelterSlot slot)
        {
            if (Check(type, slot) != PlacementCheck.Valid) return false;
            if (type == ShelterPieceType.Door) doors.Add(slot);
            else structures.Add(slot, type);
            return true;
        }

        /// <summary>
        /// Removes a piece and lists everything that falls with it: the door of a doorway and
        /// any roof that no longer rests on enough walls.
        /// </summary>
        public List<KeyValuePair<ShelterPieceType, ShelterSlot>> Remove(ShelterPieceType type, ShelterSlot slot)
        {
            var fallen = new List<KeyValuePair<ShelterPieceType, ShelterSlot>>();
            if (type == ShelterPieceType.Door)
            {
                doors.Remove(slot);
                return fallen;
            }
            if (!structures.TryGetValue(slot, out ShelterPieceType present) || present != type) return fallen;
            structures.Remove(slot);
            if (doors.Remove(slot))
                fallen.Add(new KeyValuePair<ShelterPieceType, ShelterSlot>(ShelterPieceType.Door, slot));
            if (type == ShelterPieceType.Roof) return fallen;

            foreach (ShelterSlot cell in CellsBeside(slot))
            {
                if (!structures.TryGetValue(cell, out ShelterPieceType above) || above != ShelterPieceType.Roof) continue;
                if (CountSupports(cell) >= WallsToSupportRoof) continue;
                structures.Remove(cell);
                fallen.Add(new KeyValuePair<ShelterPieceType, ShelterSlot>(ShelterPieceType.Roof, cell));
            }
            return fallen;
        }

        public bool IsUnderRoof(float worldX, float worldZ)
        {
            ShelterSlot cell = Snap(ShelterPieceType.Roof, worldX, worldZ, 0);
            return structures.TryGetValue(cell, out ShelterPieceType type) && type == ShelterPieceType.Roof;
        }

        /// <summary>
        /// True when nobody can walk from there to the open land without breaking something. A doorway without a
        /// door, or with it open, is a way out, and also a way in.
        /// </summary>
        public bool IsClosedIn(float worldX, float worldZ, Predicate<ShelterSlot> isDoorOpen)
        {
            if (structures.Count < 4) return false;
            ShelterSlot start = Snap(ShelterPieceType.Roof, worldX, worldZ, 0);
            int limit = (int)Math.Ceiling(radius / CellSize) + 1;
            var seen = new HashSet<ShelterSlot> { start };
            var waiting = new Stack<ShelterSlot>();
            waiting.Push(start);
            while (waiting.Count > 0)
            {
                ShelterSlot cell = waiting.Pop();
                if (Math.Abs(cell.X) > limit || Math.Abs(cell.Z) > limit) return false;
                Step(new ShelterSlot(ShelterSlot.Place.EdgeAlongX, cell.X, cell.Z), 0, -1);
                Step(new ShelterSlot(ShelterSlot.Place.EdgeAlongX, cell.X, cell.Z + 1), 0, 1);
                Step(new ShelterSlot(ShelterSlot.Place.EdgeAlongZ, cell.X, cell.Z), -1, 0);
                Step(new ShelterSlot(ShelterSlot.Place.EdgeAlongZ, cell.X + 1, cell.Z), 1, 0);

                void Step(ShelterSlot edge, int x, int z)
                {
                    var next = new ShelterSlot(ShelterSlot.Place.Cell, cell.X + x, cell.Z + z);
                    if (!IsWall(edge, isDoorOpen) && seen.Add(next)) waiting.Push(next);
                }
            }
            return true;
        }

        /// <summary>Tells the ways of the land where the shelter stands, so that whoever walks goes around it.</summary>
        public void Close(WayMap ways, Predicate<ShelterSlot> isDoorOpen)
        {
            ways.ClearBuilt();
            foreach (KeyValuePair<ShelterSlot, ShelterPieceType> entry in structures)
            {
                if (entry.Value == ShelterPieceType.Roof) continue;
                GetCenter(entry.Key, out float x, out float z);
                bool alongX = entry.Key.Kind == ShelterSlot.Place.EdgeAlongX, passes = !IsWall(entry.Key, isDoorOpen);
                for (float at = -CellSize * 0.5f; at <= CellSize * 0.5f; at += 0.5f)
                    // The leaf of a doorway is in its middle, and its posts at both ends.
                    if (!passes || Math.Abs(at) > CellSize * 0.4f) ways.Build(x + (alongX ? at : 0f), z + (alongX ? 0f : at));
            }
        }

        private bool IsWall(ShelterSlot edge, Predicate<ShelterSlot> isDoorOpen) =>
            structures.TryGetValue(edge, out ShelterPieceType type) && (type != ShelterPieceType.Doorway || doors.Contains(edge) && !isDoorOpen(edge));

        public int CountSupports(ShelterSlot cell)
        {
            int count = 0;
            if (IsLoadBearing(new ShelterSlot(ShelterSlot.Place.EdgeAlongX, cell.X, cell.Z))) count++;
            if (IsLoadBearing(new ShelterSlot(ShelterSlot.Place.EdgeAlongX, cell.X, cell.Z + 1))) count++;
            if (IsLoadBearing(new ShelterSlot(ShelterSlot.Place.EdgeAlongZ, cell.X, cell.Z))) count++;
            if (IsLoadBearing(new ShelterSlot(ShelterSlot.Place.EdgeAlongZ, cell.X + 1, cell.Z))) count++;
            return count;
        }

        private bool IsLoadBearing(ShelterSlot edge) =>
            structures.TryGetValue(edge, out ShelterPieceType type)
            && (type == ShelterPieceType.Wall || type == ShelterPieceType.Doorway);

        private bool TryFindOpenDoorway(float worldX, float worldZ, out ShelterSlot nearest)
        {
            nearest = default;
            float best = CellSize * CellSize;
            bool found = false;
            foreach (KeyValuePair<ShelterSlot, ShelterPieceType> entry in structures)
            {
                if (entry.Value != ShelterPieceType.Doorway || doors.Contains(entry.Key)) continue;
                GetCenter(entry.Key, out float x, out float z);
                float distance = (x - worldX) * (x - worldX) + (z - worldZ) * (z - worldZ);
                if (distance > best) continue;
                best = distance;
                nearest = entry.Key;
                found = true;
            }
            return found;
        }

        private static ShelterSlot[] CellsBeside(ShelterSlot edge) =>
            edge.Kind == ShelterSlot.Place.EdgeAlongX
                ? new[] { new ShelterSlot(ShelterSlot.Place.Cell, edge.X, edge.Z), new ShelterSlot(ShelterSlot.Place.Cell, edge.X, edge.Z - 1) }
                : new[] { new ShelterSlot(ShelterSlot.Place.Cell, edge.X, edge.Z), new ShelterSlot(ShelterSlot.Place.Cell, edge.X - 1, edge.Z) };

        private static int Floor(float value) => (int)Math.Floor(value);
    }
}
