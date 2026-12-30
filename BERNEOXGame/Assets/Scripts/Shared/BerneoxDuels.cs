using Berneox.Duels;
using UnityEngine;

public enum DuelRole
{
    /// <summary>Playing it first, to send it afterwards.</summary>
    Making,
    /// <summary>Playing what somebody else has sent.</summary>
    Answering,
    /// <summary>At the same time as somebody else.</summary>
    Live
}

/// <summary>A game that is played against somebody, on its way from the start screen to the game.</summary>
public sealed class Duel
{
    public readonly DuelRole Role;
    public readonly Challenge Game;
    /// <summary>The second time the questions and the cards are known: it does not touch the records.</summary>
    public bool Counts = true;

    public Duel(DuelRole role, Challenge game)
    {
        Role = role;
        Game = game;
    }
}

/// <summary>What the start screen and the games share about challenges: the next one, the contents of this version and how a code goes out.</summary>
public static class BerneoxDuels
{
    private const string LogKey = "berneox.duels";
    /// <summary>In the order of <see cref="DuelGame"/>, as the catalog calls them.</summary>
    private static readonly string[] Ids = { "zombie", "piano", "memory", "chess" };
    /// <summary>It goes up when a board or a run no longer comes out the same from the same number.</summary>
    private const int RulesEdition = 1;

    private static Duel next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => next = null;

    public static string IdOf(DuelGame game) => Ids[(int)game];
    public static DuelGame GameOf(string id) => (DuelGame)System.Array.IndexOf(Ids, id);

    /// <summary>The next game that opens is this one.</summary>
    public static void Prepare(Duel duel) => next = duel;

    /// <summary>The duel that has brought the player to this game, once. Null when they have come to play as usual.</summary>
    public static Duel Take(DuelGame game)
    {
        Duel duel = next;
        next = null;
        return duel != null && duel.Game.Game == game ? duel : null;
    }

    /// <summary>A number that nobody has chosen, and that fits in a code.</summary>
    public static int NewSeed() => Random.Range(0, Challenge.MostSeed + 1);

    /// <summary>A new game with what the player has chosen in it.</summary>
    public static Challenge New(DuelGame game)
    {
        int seed = NewSeed();
        switch (game)
        {
            case DuelGame.Zombie: return Challenge.OfZombie(0, seed, EditionOf(game));
            case DuelGame.Piano: return PianoScreen.NextDuel(seed);
            case DuelGame.Memory: return MemoryScreen.NextDuel(seed);
            default: return ChessScreen.NextDuel(seed);
        }
    }

    /// <summary>The same, for two at the same time. In chess they play each other, and not each one with their own checkmates.</summary>
    public static Challenge NewTogether(DuelGame game) => game == DuelGame.Chess ? Challenge.OfChessGame(NewSeed(), EditionOf(game)) : New(game);

    public static int EditionOf(DuelGame game)
    {
        switch (game)
        {
            case DuelGame.Piano: return PianoScreen.Edition;
            case DuelGame.Chess: return ChessScreen.Edition;
            default: return RulesEdition;
        }
    }

    public static int[] Editions()
    {
        int[] all = new int[Challenge.Games];
        for (int i = 0; i < all.Length; i++) all[i] = EditionOf((DuelGame)i);
        return all;
    }

    /// <summary>What there is to say about a code before playing it, or null when it can be played.</summary>
    public static string ProblemOf(Challenge duel) =>
        !BerneoxCatalog.IsPlayable(IdOf(duel.Game)) ? "Ese juego todavía no está en esta versión."
        : duel.Edition != EditionOf(duel.Game) ? "Ese reto es de otra versión de BERNEOX. Actualicen los dos la aplicación." : null;

    /// <summary>Notes down that it is being played.</summary>
    /// <returns>False when it had already been played on this phone.</returns>
    public static bool Begin(Challenge duel)
    {
        DuelLog log = BerneoxStorage.Load<DuelLog>(LogKey);
        bool first = log.Begin(duel);
        if (first) BerneoxStorage.Save(LogKey, log);
        return first;
    }

    public static void DeleteLog()
    {
        PlayerPrefs.DeleteKey(LogKey);
        PlayerPrefs.Save();
    }

    // ---- In and out of the app -----------------------------------------------------------

    public static void Copy(string text) => GUIUtility.systemCopyBuffer = text;

    /// <summary>What was copied last. It is only read when the player asks for it: Android tells them so.</summary>
    public static string Paste() => GUIUtility.systemCopyBuffer ?? string.Empty;

    /// <summary>Opens the list of Android to choose who to send it to. The app never knows who that was.</summary>
    /// <returns>False when there is no such list and the text has been copied instead.</returns>
    public static bool Share(string text)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass intents = new AndroidJavaClass("android.content.Intent"))
            using (AndroidJavaObject send = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                send.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                send.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                using (AndroidJavaObject chooser = intents.CallStatic<AndroidJavaObject>("createChooser", send, "Enviar el reto")) activity.Call("startActivity", chooser);
            }
            return true;
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("BERNEOX: no se pudo abrir la lista para compartir. " + error.Message);
        }
#endif
        Copy(text);
        return false;
    }
}
