using System;

namespace Berneox.Survival
{
    /// <summary>Fills with every blow, and once full it can be let loose: stronger, quicker and harder to stop.</summary>
    public sealed class FuryMeter
    {
        public const float Full = 100f;
        public const float Seconds = 6f;
        public const float PerBlow = 3f, PerHeavyBlow = 5f, PerFall = 6f, PerPerfectDodge = 20f, PerWound = 4f;
        public const float Damage = 1.5f, Cooldown = 0.62f, Pace = 1.15f;
        /// <summary>Metres around the survivor that are cleared when it begins.</summary>
        public const float RepelRadius = 5f;

        private float left, length = Seconds;

        public float Charge { get; private set; }
        public bool IsFull => Charge >= Full;
        public bool IsActive => left > 0f;
        /// <summary>From 1 to 0 while it lasts.</summary>
        public float Remaining => Math.Max(0f, left / length);

        public void Add(float amount)
        {
            // What it gives cannot feed the next one, or it would never end.
            if (!IsActive && amount > 0f) Charge = Math.Min(Full, Charge + amount);
        }

        public bool TryStart(float seconds = Seconds)
        {
            if (!IsFull || IsActive) return false;
            Charge = 0f;
            left = length = seconds;
            return true;
        }

        /// <summary>True in the moment it ends.</summary>
        public bool Tick(float delta)
        {
            if (!IsActive) return false;
            left -= delta;
            return !IsActive;
        }

        public void Stop() => left = 0f;
    }
}
