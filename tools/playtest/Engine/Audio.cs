using System.Collections.Generic;

namespace UnityEngine
{
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public class AudioListener : Behaviour { public static bool pause { get; set; } }
    public class AudioClip : Object { }

    /// <summary>Nothing is heard here: it only notes what would have been played, to check it.</summary>
    public class AudioSource : Behaviour
    {
        public static readonly Dictionary<string, int> Played = new Dictionary<string, int>();
        public AudioClip clip { get; set; }
        public float volume { get; set; } = 1f;
        public float pitch { get; set; } = 1f;
        public bool loop { get; set; }
        public bool playOnAwake { get; set; } = true;
        public float spatialBlend { get; set; }
        public float dopplerLevel { get; set; } = 1f;
        public float minDistance { get; set; } = 1f;
        public float maxDistance { get; set; } = 500f;
        public AudioRolloffMode rolloffMode { get; set; }
        public bool isPlaying { get; private set; }
        public void Play()
        {
            isPlaying = clip;
            if (!clip) return;
            if (World.CountListeners() != 1) World.Problems.Add("Suena " + clip.name + " con " + World.CountListeners() + " oyentes en la escena");
            Played[clip.name] = Played.GetValueOrDefault(clip.name) + 1;
        }
        public void Stop() => isPlaying = false;
    }
}
