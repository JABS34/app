namespace Berneox.Survival
{
    /// <summary>Movements that are explained once, the first time that they would be useful.</summary>
    public enum MoveLesson { Jump, Vault, Slide, Drop, Zip }

    /// <summary>
    /// Tells one movement at a time and never in the middle of a fight. Whoever finds a movement alone is never told about it.
    /// What is known is a number in which each movement has its own bit.
    /// </summary>
    public sealed class MoveLessons
    {
        /// <summary>Seconds of calm from the beginning of the run to the first one, and between two of them.</summary>
        public const float First = 14f, Between = 24f;
        private float nextAt = First;

        public int Known { get; private set; }

        public MoveLessons(int known) => Known = known;

        public bool Knows(MoveLesson lesson) => (Known & 1 << (int)lesson) != 0;

        /// <summary>True when it was new.</summary>
        public bool Learn(MoveLesson lesson)
        {
            if (Knows(lesson)) return false;
            Known |= 1 << (int)lesson;
            return true;
        }

        /// <summary>What to say now, or null. What is said counts as known.</summary>
        /// <param name="time">Seconds since the beginning of the run.</param>
        /// <param name="nearLow">There is something low in front.</param>
        /// <param name="running">The survivor is running.</param>
        /// <param name="nearZip">There is a cable near.</param>
        public string Next(float time, bool calm, bool nearLow, bool running, bool nearZip)
        {
            if (!calm || time < nextAt) return null;
            string text = null;
            if (nearZip && Learn(MoveLesson.Zip)) text = "Usa «Subir» en el mástil: la tirolesa te lleva de vuelta en segundos";
            else if (nearLow && Learn(MoveLesson.Vault)) text = "Salta junto a algo bajo para pasar al otro lado";
            else if (running && Learn(MoveLesson.Slide)) text = "Esquiva mientras corres para deslizarte y tumbar a quien toques";
            else if (time > First + Between && Learn(MoveLesson.Jump)) text = "Salta para evitar manos en el suelo y golpes contra la tierra";
            else if (Knows(MoveLesson.Jump) && time > First + Between * 2f && Learn(MoveLesson.Drop)) text = "Ataca en el aire para caer con todo tu peso";
            if (text != null) nextAt = time + Between;
            return text;
        }
    }
}
