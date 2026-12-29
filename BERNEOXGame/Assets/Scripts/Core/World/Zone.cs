using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    public enum ZoneId { Countryside, City }

    /// <summary>
    /// One of the lands of Zombie Survival: how large it is, what stands on it and what grows. Only one is raised
    /// at a time, and it is chosen before the run begins.
    /// </summary>
    public sealed class Zone
    {
        public readonly ZoneId Id;
        public readonly string Name;
        /// <summary>The survivor cannot go beyond this distance from the centre, on each axis.</summary>
        public readonly float Border;

        // The camp: where the shelter is built, the open ground around it and the campfire.
        public float YardX, YardZ, YardRadius;
        public float ClearingX, ClearingZ, ClearingRadius;
        public float FireX, FireZ;
        /// <summary>A pond without radius does not exist.</summary>
        public float PondX, PondZ, PondRadius;
        /// <summary>Where a run begins when nothing else says so, and which way it looks, in degrees.</summary>
        public float StartX, StartZ, StartTurn;

        /// <summary>There is a camp with its fire and a yard to build on.</summary>
        public bool HasCamp;
        /// <summary>Streets and squares, without hills.</summary>
        public bool IsFlat;
        /// <summary>The trails are streets with pavements.</summary>
        public bool IsPaved;

        public Landmark[] Landmarks = Array.Empty<Landmark>();
        public Trail[] Trails = Array.Empty<Trail>();
        public ZipRoute[] Cables = Array.Empty<ZipRoute>();
        /// <summary>Things that are always in the same place.</summary>
        public Spot[] Furniture = Array.Empty<Spot>();
        public Spot[] Cars = Array.Empty<Spot>();
        /// <summary>Flat pieces that only decorate the ground, such as the lines of a street.</summary>
        public Spot[] Paint = Array.Empty<Spot>();
        /// <summary>What closes the view beyond the border. A land without any gets a thick row of pines.</summary>
        public Spot[] Backdrop = Array.Empty<Spot>();
        public Hill[] Hills = Array.Empty<Hill>();
        /// <summary>More level ground, besides that of the places.</summary>
        public Hill[] Level = Array.Empty<Hill>();

        // ---- What grows ----
        public int Trees, Rocks, DryBushes, BerryBushes;
        public Spot[] Orchard = Array.Empty<Spot>();
        /// <summary>The kind of tree that grows in a place, for a chance from 0 to 1.</summary>
        public Func<Random, float, float, string> Species;
        /// <summary>From 0 to 1, how much grows there. Without it, everywhere.</summary>
        public Func<float, float, float> Green;

        private Relief ground;

        public Zone(ZoneId id, string name, float border)
        {
            Id = id;
            Name = name;
            Border = border;
        }

        /// <summary>Its heights, worked out the first time that somebody asks.</summary>
        public Relief Ground => ground ?? (ground = new Relief(this));

        /// <summary>Height of the level ground of a place, or zero in the open.</summary>
        public float LevelAt(float x, float z)
        {
            foreach (Landmark place in Landmarks) if (place.Spot.DistanceTo(x, z) < place.Radius + 3f) return place.Level;
            foreach (Hill flat in Level) if (ForestPlan.Distance(x, z, flat.X, flat.Z) < flat.Radius) return flat.Height;
            return 0f;
        }

        /// <summary>Spots with a name that are not a place by themselves: beside the fire, in the garden.</summary>
        public Dictionary<string, Spot> Points = new Dictionary<string, Spot>();

        /// <summary>The place with that key, or null.</summary>
        public Landmark Find(string key)
        {
            foreach (Landmark place in Landmarks) if (place.Key == key) return place;
            return null;
        }

        // ---- The one that is played --------------------------------------------------------------

        private static readonly Dictionary<ZoneId, Zone> Made = new Dictionary<ZoneId, Zone>();
        private static Zone current;

        public static Zone Current => current ?? (current = Of(ZoneId.Countryside));

        public static Zone Of(ZoneId id)
        {
            lock (Made)
            {
                if (!Made.TryGetValue(id, out Zone zone)) Made[id] = zone = id == ZoneId.City ? City.Make() : Countryside.Make();
                return zone;
            }
        }

        /// <summary>From now on the land is this one. Only before it is raised.</summary>
        public static void Enter(ZoneId id) => current = Of(id);
    }
}
