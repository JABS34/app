using System;

namespace Berneox.Survival
{
    /// <summary>
    /// A cable from a mast next to a far place down to a post on the way back. It only goes down,
    /// so it saves the way home but is no place to wait for the dawn.
    /// </summary>
    public sealed class ZipRoute
    {
        public const string Mast = "Zip_Mast", Post = "Zip_Post";
        /// <summary>Metres from the ground to both ends of the cable.</summary>
        public const float MastHeight = 5.5f, PostHeight = 3.1f;
        /// <summary>From the cable to the feet of whoever hangs from it.</summary>
        public const float Hang = 2.3f;
        public const float ClimbSeconds = 1.1f;
        /// <summary>Metres before the post at which they let go.</summary>
        public const float LetGo = 1.6f;
        /// <summary>Trees stay this far from the cable, so nobody goes through a crown.</summary>
        public const float Clear = 3f;
        private const float Sag = 0.022f, AverageSpeed = 10.5f;
        // Where the ladder is, in metres from the middle of the mast to the side it is climbed from.
        private const float LadderAway = 0.75f;

        public readonly string Name;
        public readonly float FromX, FromZ, ToX, ToZ;

        public ZipRoute(string name, float fromX, float fromZ, float toX, float toZ)
        {
            Name = name;
            FromX = fromX;
            FromZ = fromZ;
            ToX = toX;
            ToZ = toZ;
        }

        /// <summary>Those of the land that is played.</summary>
        public static ZipRoute[] All => Zone.Current.Cables;

        public float Length => ForestPlan.Distance(FromX, FromZ, ToX, ToZ);
        /// <summary>Degrees from north to the way it goes.</summary>
        public float Turn => (float)(Math.Atan2(ToX - FromX, ToZ - FromZ) * 180.0 / Math.PI);
        public float RideSeconds => (Length - LetGo) / AverageSpeed;
        /// <summary>Share of the cable at which they let go.</summary>
        public float EndShare => 1f - LetGo / Length;

        /// <summary>Foot of the ladder, behind the mast.</summary>
        public float FootX => FromX - (ToX - FromX) / Length * LadderAway;
        public float FootZ => FromZ - (ToZ - FromZ) / Length * LadderAway;

        /// <summary>Height of the cable at a share of its length, over the camp. It hangs a little in the middle.</summary>
        public float HeightAt(float share)
        {
            Relief ground = Zone.Current.Ground;
            float from = ground.HeightAt(FromX, FromZ) + MastHeight, to = ground.HeightAt(ToX, ToZ) + PostHeight;
            return from + (to - from) * share - 4f * Sag * Length * share * (1f - share);
        }

        /// <summary>Share of the cable done some seconds after leaving the mast: it leaves slowly and brakes a little at the end.</summary>
        public float ShareAt(float seconds)
        {
            float x = Math.Max(0f, Math.Min(1f, seconds / RideSeconds));
            return EndShare * (0.3f * x + 0.7f * x * x * (2.2f - 1.2f * x));
        }

        /// <summary>Metres from a place on the ground to the cable.</summary>
        public float DistanceTo(float x, float z)
        {
            float along = Along(x, z);
            return ForestPlan.Distance(x, z, FromX + (ToX - FromX) * along, FromZ + (ToZ - FromZ) * along);
        }

        /// <summary>Share of the cable that is nearest to a place.</summary>
        public float Along(float x, float z)
        {
            float wayX = ToX - FromX, wayZ = ToZ - FromZ;
            return Math.Max(0f, Math.Min(1f, ((x - FromX) * wayX + (z - FromZ) * wayZ) / (wayX * wayX + wayZ * wayZ)));
        }

        public static float DistanceToNearest(float x, float z)
        {
            float nearest = float.MaxValue;
            foreach (ZipRoute route in All) nearest = Math.Min(nearest, route.DistanceTo(x, z));
            return nearest;
        }
    }
}
