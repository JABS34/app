using UnityEngine;

/// <summary>
/// The strings of the piano. There is a recording every three semitones and the rest are reached by
/// changing its speed. What the player touches obeys the setting of the effects, and the left hand that of the music.
/// </summary>
public sealed class PianoVoices : MonoBehaviour
{
    private const string Folder = "BERNEOX/Audio/Piano_";
    private const int Lowest = 36, Highest = 87, Gap = 3;
    // A chord, the melody, the octaves of the fever and what is still ringing from the notes before.
    private const int Voices = 20;

    private readonly AudioClip[] strings = new AudioClip[(Highest - Lowest) / Gap + 1];
    private readonly AudioSource[] voices = new AudioSource[Voices];
    private int next;

    public static PianoVoices Create() => new GameObject("Piano Strings").AddComponent<PianoVoices>();

    private void Awake()
    {
        for (int i = 0; i < strings.Length; i++)
        {
            strings[i] = Resources.Load<AudioClip>(Folder + (Lowest + i * Gap));
            if (strings[i] == null) Debug.LogWarning("Falta la nota " + (Lowest + i * Gap) + " del piano");
        }
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }
    }

    /// <param name="pitch">MIDI number of the note.</param>
    /// <param name="own">It is one that the player touches, and not of the left hand.</param>
    public void Play(int pitch, float volume, bool own)
    {
        if (own ? !BerneoxPreferences.Effects : !BerneoxPreferences.Music) return;
        int nearest = Mathf.Clamp(Mathf.RoundToInt((pitch - Lowest) / (float)Gap), 0, strings.Length - 1);
        if (strings[nearest] == null) return;
        // In turns: the one that is cut is always the oldest, which can hardly be heard any more.
        AudioSource voice = voices[next = (next + 1) % voices.Length];
        voice.clip = strings[nearest];
        voice.pitch = Mathf.Pow(2f, (pitch - (Lowest + nearest * Gap)) / 12f);
        voice.volume = volume;
        voice.Play();
    }

    public void Silence()
    {
        foreach (AudioSource voice in voices) voice.Stop();
    }
}
