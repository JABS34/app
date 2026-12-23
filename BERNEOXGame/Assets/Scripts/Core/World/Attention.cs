namespace Berneox.Survival
{
    /// <summary>
    /// How often something that is alive needs to think and move, by whether the camera sees it and how far
    /// it is. Whoever may strike is attended to in every frame; whoever walks behind the camera only now and then.
    /// The time in between is not lost: it is added up and given to the next turn.
    /// </summary>
    public static class Attention
    {
        /// <summary>Up to here everything can touch the survivor soon, seen or not.</summary>
        public const float Close = 9f;
        /// <summary>Up to here what is not seen still moves often enough to be in its place when the camera turns.</summary>
        public const float Near = 26f;
        /// <summary>From here on, in the haze, a step of two frames is smaller than what the eye tells apart.</summary>
        public const float Far = 38f;

        /// <summary>Frames from one turn to the next.</summary>
        public static int FramesApart(bool seen, float distance)
        {
            if (distance <= Close) return 1;
            if (seen) return distance <= Far ? 1 : 2;
            return distance <= Near ? 2 : 4;
        }

        /// <summary>Whether it is its turn. Different places in the queue spread the work of a crowd over the frames.</summary>
        /// <param name="place">Any number that is not the same for everybody.</param>
        public static bool IsTurn(int frame, int place, int apart) => apart <= 1 || (frame + place) % apart == 0;
    }
}
