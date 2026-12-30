using System;
using System.Collections;
using System.Text;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Carries what a <see cref="DuelRoom"/> says to the server of the rooms and back, one call at a time. It goes from the
/// start screen into the game with the player. Without the address of a server nobody is offered to play online: it is
/// never pretended (see docs/EN_LINEA.md).
/// </summary>
public sealed class DuelLink : MonoBehaviour
{
    private const int Patience = 8;
    /// <summary>The answers are a few hundred letters, and those of a whole game of chess, some thousands. Whatever is longer does not come from the server of BERNEOX.</summary>
    private const int LongestAnswer = 16000;

    private static DuelLink instance;

    private DuelRoom room;
    private bool isCalling;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => instance = null;

    /// <summary>Whether this version was built with the address of a server.</summary>
    public static bool IsConnected => BerneoxWallet.Keys.HasDuels;
    /// <summary>Players only see it when it works. Whoever develops always sees it.</summary>
    public static bool IsOffered => IsConnected || Debug.isDebugBuild;

    /// <summary>The room where this player is, or null.</summary>
    public static DuelRoom Room => instance == null ? null : instance.room;

    public static void Open(Challenge game) => Enter(DuelRoom.Open(game, NewKey()));
    public static void Join(string code) => Enter(DuelRoom.Join(code, NewKey(), BerneoxDuels.Editions()));

    private static void Enter(DuelRoom room)
    {
        Leave();
        if (instance == null)
        {
            instance = new GameObject("Duel Link").AddComponent<DuelLink>();
            DontDestroyOnLoad(instance.gameObject);
        }
        instance.room = room;
        instance.isCalling = false;
    }

    /// <summary>Gets up from the room. The other one is told, if there is somebody to tell.</summary>
    public static void Leave()
    {
        if (instance == null || instance.room == null) return;
        DuelCall last = instance.room.Leave();
        instance.StopAllCoroutines();
        instance.room = null;
        if (last != null) instance.StartCoroutine(instance.Send(last, null));
    }

    private void Update()
    {
        if (room == null) return;
        room.Tick(Time.unscaledDeltaTime);
        if (isCalling) return;
        DuelCall call = room.Next();
        if (call != null) StartCoroutine(Send(call, room));
    }

    /// <param name="heard">Who the answer is for, or nobody.</param>
    private IEnumerator Send(DuelCall call, DuelRoom heard)
    {
        if (heard != null) isCalling = true;
        DuelAnswer answer = null;
        using (UnityWebRequest request = new UnityWebRequest(BerneoxWallet.Keys.duels, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(call))) { contentType = "application/json" };
            if (!string.IsNullOrEmpty(BerneoxWallet.Keys.duelsKey)) request.SetRequestHeader("apikey", BerneoxWallet.Keys.duelsKey);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = Patience;
            // The address is the one that was written down, and no other.
            request.redirectLimit = 0;
            yield return request.SendWebRequest();
            // A refusal of the server also has something to say.
            if (request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError) answer = Read(request.downloadHandler.text);
        }
        if (heard == null || heard != room) yield break;
        isCalling = false;
        if (answer == null) heard.Miss();
        else heard.Hear(answer);
    }

    private static DuelAnswer Read(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > LongestAnswer) return null;
        try
        {
            return JsonUtility.FromJson<DuelAnswer>(text);
        }
        catch (ArgumentException)
        {
            // The page of some hotel, for example.
            return null;
        }
    }

    /// <summary>It is only for this room, and nobody else can speak for this player without it.</summary>
    private static string NewKey()
    {
        byte[] bytes = new byte[16];
        using (System.Security.Cryptography.RandomNumberGenerator random = System.Security.Cryptography.RandomNumberGenerator.Create()) random.GetBytes(bytes);
        StringBuilder key = new StringBuilder(32);
        foreach (byte each in bytes) key.Append(each.ToString("x2"));
        return key.ToString();
    }
}
