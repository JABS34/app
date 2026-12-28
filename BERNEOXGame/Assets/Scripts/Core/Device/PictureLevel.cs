namespace Berneox.Device
{
    public enum PictureDetail
    {
        /// <summary>The plainest picture: colours, light and haze.</summary>
        Light,
        /// <summary>Every material has its relief and its shine, and light goes through leaves and water.</summary>
        Medium,
        /// <summary>Also what draws the scene more than once: soft shadows, mirrors and the glow of lamps.</summary>
        Full
    }

    /// <summary>
    /// How much detail a phone gets. It begins with what its parts promise, and what it really does has the last word:
    /// whoever cannot keep up goes down one step, and the next time begins from there.
    /// </summary>
    public static class PictureLevel
    {
        // A phone sold with 8 GB says about 7400 MB, one of 6 GB about 5600, and one of 4 GB about 3700.
        private const int FullMemory = 5400, MediumMemory = 2700, FullCores = 8;
        // 45 is OpenGL ES 3.1 with everything, or Vulkan; 35 is OpenGL ES 3.0.
        private const int FullShaders = 45, MediumShaders = 35;

        /// <summary>What to try on a phone that has never been measured.</summary>
        public static PictureDetail For(int memoryMegabytes, int cores, int shaders)
        {
            if (memoryMegabytes >= FullMemory && cores >= FullCores && shaders >= FullShaders) return PictureDetail.Full;
            return memoryMegabytes >= MediumMemory && shaders >= MediumShaders ? PictureDetail.Medium : PictureDetail.Light;
        }

        /// <param name="chosen">What the player has chosen, or null to let the phone decide.</param>
        /// <param name="learned">The highest that this phone has been able to hold, or null when nothing went wrong yet.</param>
        public static PictureDetail Begin(PictureDetail? chosen, PictureDetail? learned, PictureDetail promised)
        {
            if (chosen.HasValue) return chosen.Value;
            return learned.HasValue && learned.Value < promised ? learned.Value : promised;
        }

        /// <summary>One step less, or null when there is nothing left to take away.</summary>
        public static PictureDetail? Lower(PictureDetail now) => now == PictureDetail.Light ? (PictureDetail?)null : now - 1;

        /// <summary>A saved number, or null when it is none of them.</summary>
        public static PictureDetail? Read(int saved) => saved >= (int)PictureDetail.Light && saved <= (int)PictureDetail.Full ? (PictureDetail?)saved : null;

        public static string NameOf(PictureDetail detail)
        {
            switch (detail)
            {
                case PictureDetail.Light: return "Ligera";
                case PictureDetail.Medium: return "Media";
                default: return "Completa";
            }
        }
    }
}
