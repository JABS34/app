using System.Collections.Generic;
using UnityEngine;

/// <summary>Every effect of BERNEOX. Each one has files with its name and a number: Step_1, Step_2...</summary>
public enum Sfx
{
    Tap, Denied, Pickup, Step, Chop, Rock, Rustle, Metal, TreeFall, Craft, Build, Repair, Dismantle, Door,
    WoodHit, WoodBreak, Swing, Arrow, Hit, Hurt, Eat, Zombie, ZombieFall, HordeStart, HordeCleared, Defeat,
    Dodge, Slam, Emerge, Roar, Discover,
    RunnerVoice, CrawlerVoice, BloaterVoice, ArmedVoice, ScreamerVoice, Wake, Swell, Burst, Scream, LegLost, Grab,
    Heartbeat, Twig, Whisper,
    PianoWrong, PianoStar, PianoEnd,
    CardFlip, CardPair, CardMiss, LevelWon, TimeUp, Tick,
    IntroDraw, IntroBolt, Whoosh, Owl, Wings, Creak, Limb,
    Howl, Knock, MusicBox, Sting, Caw,
    Ticket, GoOn, Gift, Streak1, Streak2, Streak3,
    Ember, Boon, BoonTaken, Fury, Perfect, Zap, Pop, Bite, Leap,
    Jump, Land, Slide, Zip,
    Spit, Splat, Clang, ShadeVoice
}

/// <summary>
/// Plays effects and loops, and respects the sound settings. It survives scene changes, so the
/// music does not start again on every screen.
/// </summary>
public sealed class BerneoxSound : MonoBehaviour
{
    public const string HubMusic = "Music_Hub";
    public const string HordeMusic = "Music_Horde";
    public const string NightAmbience = "Ambience_Night";
    public const string DayAmbience = "Ambience_Day";
    public const string DawnAmbience = "Ambience_Dawn";

    private const string Folder = "BERNEOX/Audio/";
    private const int Voices = 12;
    private const float FadeSeconds = 1.4f;
    private const float NearDistance = 5f;
    private const float FarDistance = 32f;
    // The same effect twice in this time only sounds louder and rougher.
    private const float RepeatGap = 0.05f;

    private static readonly Dictionary<Sfx, AudioClip[]> Clips = new Dictionary<Sfx, AudioClip[]>();
    private static BerneoxSound instance;

    private readonly AudioSource[] voices = new AudioSource[Voices];
    private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
    private Loop music;
    private Loop ambience;
    private readonly List<AudioSource> worldVoices = new List<AudioSource>();
    private int nextVoice;
    private int nextWorldVoice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Clips.Clear();
        instance = null;
    }

    private static BerneoxSound Instance
    {
        get
        {
            if (instance != null) return instance;
            instance = new GameObject("BERNEOX Sound").AddComponent<BerneoxSound>();
            DontDestroyOnLoad(instance.gameObject);
            return instance;
        }
    }

    /// <summary>An effect that comes from the interface or from the player.</summary>
    public static void Play(Sfx effect, float volume = 1f, float pitchSpread = 0.05f) =>
        Instance.Emit(effect, volume, pitchSpread, null);

    /// <summary>The same effect some half tones higher, for what climbs step by step.</summary>
    public static void PlayTuned(Sfx effect, float volume, int halfTones) =>
        Instance.Emit(effect, volume, 0f, null, Mathf.Pow(2f, halfTones / 12f));

    /// <summary>An effect with a place in the world: it fades with distance and tells its side.</summary>
    public static void PlayAt(Sfx effect, Vector3 position, float volume = 1f, float pitchSpread = 0.08f) =>
        Instance.Emit(effect, volume, pitchSpread, position);

    /// <summary>Changes the loops with a fade. Null leaves that part silent.</summary>
    public static void SetLoops(string musicName, float musicVolume, string ambienceName = null, float ambienceVolume = 0f)
    {
        Instance.music.Set(musicName, musicVolume);
        Instance.ambience.Set(ambienceName, ambienceVolume);
    }

    private void Awake()
    {
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }
        music = new Loop(gameObject);
        ambience = new Loop(gameObject);
    }

    private void Update()
    {
        float step = Time.unscaledDeltaTime / FadeSeconds;
        music.Tick(step);
        ambience.Tick(step);
    }

    private void Emit(Sfx effect, float volume, float pitchSpread, Vector3? position, float pitch = 1f)
    {
        if (!BerneoxPreferences.Effects) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(effect, out float last) && now - last < RepeatGap) return;
        AudioClip[] options = GetClips(effect);
        if (options.Length == 0) return;
        lastPlayed[effect] = now;
        // An effect in the world needs a source of its own, placed there.
        AudioSource voice = position.HasValue ? WorldVoice(position.Value) : voices[nextVoice = (nextVoice + 1) % voices.Length];
        voice.clip = options[Random.Range(0, options.Length)];
        voice.volume = volume;
        voice.pitch = pitch + Random.Range(-pitchSpread, pitchSpread);
        voice.Play();
    }

    private AudioSource WorldVoice(Vector3 position)
    {
        AudioSource voice;
        if (worldVoices.Count < Voices)
        {
            GameObject host = new GameObject("Voice " + worldVoices.Count);
            host.transform.SetParent(transform, false);
            voice = host.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.dopplerLevel = 0f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = NearDistance;
            voice.maxDistance = FarDistance;
            worldVoices.Add(voice);
        }
        else voice = worldVoices[nextWorldVoice = (nextWorldVoice + 1) % worldVoices.Count];
        voice.transform.position = position;
        return voice;
    }

    private static AudioClip[] GetClips(Sfx effect)
    {
        if (Clips.TryGetValue(effect, out AudioClip[] found)) return found;
        List<AudioClip> variants = new List<AudioClip>();
        for (AudioClip clip; (clip = Resources.Load<AudioClip>(Folder + effect + "_" + (variants.Count + 1))) != null;) variants.Add(clip);
        if (variants.Count == 0) Debug.LogWarning("Falta el sonido " + effect);
        return Clips[effect] = variants.ToArray();
    }

    /// <summary>One loop at a time: the old one fades out before the next begins.</summary>
    private sealed class Loop
    {
        private readonly AudioSource source;
        private string playing;
        private string wanted;
        private float volume;

        public Loop(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0f;
        }

        public void Set(string name, float level)
        {
            wanted = name;
            volume = level;
        }

        public void Tick(float step)
        {
            string target = BerneoxPreferences.Music ? wanted : null;
            source.volume = Mathf.MoveTowards(source.volume, target == playing ? volume : 0f, step);
            if (target == playing || source.volume > 0f) return;
            source.Stop();
            playing = target;
            if (target == null) return;
            source.clip = Resources.Load<AudioClip>(Folder + target);
            if (source.clip == null) Debug.LogWarning("Falta la pista " + target);
            else source.Play();
        }
    }
}
