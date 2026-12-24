namespace Berneox.Pass
{
    /// <summary>
    /// A look that is put on without having it, to see it on the real thing before deciding anything. It lasts
    /// until its game has been visited, nothing of it is saved, and what was worn is still there underneath.
    /// </summary>
    public sealed class LookTrial
    {
        /// <summary>What is being tried, or null.</summary>
        public Look Look { get; private set; }

        /// <summary>The only game in which a kind is seen, or an empty text for the fire, which is in the clearing.</summary>
        public static string GameOf(LookKind kind) =>
            kind == LookKind.Keys ? "piano" : kind == LookKind.Cards ? "memory" : kind == LookKind.Jacket ? "zombie" : string.Empty;

        /// <summary>One at a time. What is already owned is simply worn.</summary>
        public bool Begin(Look look, Wardrobe wardrobe)
        {
            if (look == null || wardrobe.Has(look)) return false;
            Look = look;
            return true;
        }

        /// <summary>What is seen: the one that is being tried, or the one that is worn.</summary>
        public Look Over(Look worn) => Look != null && Look.Kind == worn.Kind ? Look : worn;

        /// <returns>What was being tried, or null.</returns>
        public Look End()
        {
            Look tried = Look;
            Look = null;
            return tried;
        }

        /// <summary>Somebody comes back from a game. The fire is given back after any of them.</summary>
        /// <returns>The look that has just been given back, or null.</returns>
        public Look ComeBack(string game)
        {
            if (Look == null) return null;
            string own = GameOf(Look.Kind);
            return own.Length == 0 || own == game ? End() : null;
        }
    }
}
