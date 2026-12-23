using System;
using System.Collections.Generic;
using Berneox.Account;
using Berneox.Wallet;
using UnityEngine;

/// <summary>
/// Buying billetes with Google Play. A purchase only counts when the server of BERNEOX has asked Google and
/// answers how many this account has bought; the phone never adds paid billetes by itself. Without the
/// identifiers of the owner nothing is sold and players do not even see it (see docs/MONETIZACION.md).
/// </summary>
public sealed class TicketStore : MonoBehaviour
{
    private const string Bridge = "com.berneox.app.BillingBridge";
    private const string Host = "BERNEOX Store";

    private static readonly Dictionary<string, string> Prices = new Dictionary<string, string>();
    private static TicketStore instance;
    private static Action<bool> forgetting;

    /// <summary>What the last try to buy has to say, or null.</summary>
    public static string Note { get; private set; }
    /// <summary>A purchase is on its way.</summary>
    public static bool IsBusy { get; private set; }
    /// <summary>The prices, the note or the wait are not the same as before.</summary>
    public static event Action Changed;
    /// <summary>The server has confirmed so many new ones.</summary>
    public static event Action<int> Bought;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        Prices.Clear();
        Note = null;
        IsBusy = false;
        forgetting = null;
        Changed = null;
        Bought = null;
    }

    /// <summary>Whether this version was built with a server that confirms accounts and payments.</summary>
    public static bool IsConnected => BerneoxWallet.Keys.HasServer && BerneoxAccount.IsGoogleReady;
    /// <summary>Players only see the packs when they can be bought. Whoever develops always sees them.</summary>
    public static bool IsOffered => IsConnected || Debug.isDebugBuild;

    /// <summary>The price as Google Play writes it, in the money of the player. Null until it answers.</summary>
    public static string PriceOf(TicketPack pack) => Prices.TryGetValue(pack.Id, out string price) ? price : null;

    /// <summary>Asks for the prices, and finishes any payment that was left halfway.</summary>
    public static void Open()
    {
        Note = null;
        if (!IsConnected) return;
        List<string> packs = new List<string>();
        foreach (TicketPack pack in TicketPacks.All) packs.Add(pack.Id);
        Call("open", Host, BerneoxAccount.ClientId, BerneoxWallet.Keys.server, string.Join(",", packs.ToArray()), BerneoxAccount.Current.Kind == AccountKind.Google, BerneoxWallet.Current.spent);
    }

    public static void Buy(TicketPack pack)
    {
        if (IsBusy) return;
        if (!IsConnected)
        {
            Say("Falta conectar BERNEOX con Google Play. Los pasos están en docs/MONETIZACION.md.");
            return;
        }
        if (BerneoxAccount.PurchaseGate != PurchaseGate.Open) return;
        if (PriceOf(pack) == null)
        {
            Say("Google Play no responde. Comprueba la conexión.");
            Open();
            return;
        }
        IsBusy = true;
        Note = null;
        Changed?.Invoke();
        Call("buy", pack.Id, BerneoxWallet.Current.spent);
    }

    /// <summary>Deletes from the server everything about this account. It answers whether it could be done.</summary>
    public static void Forget(Action<bool> done)
    {
        if (!IsConnected || forgetting != null) return;
        forgetting = done;
        Call("forget", Host, BerneoxAccount.ClientId, BerneoxWallet.Keys.server);
    }

    private static void Forgotten(bool done)
    {
        Action<bool> call = forgetting;
        forgetting = null;
        if (done)
        {
            BerneoxWallet.Current.Forget();
            BerneoxWallet.Save();
        }
        call?.Invoke(done);
    }

    private static void Say(string note)
    {
        Note = note;
        Changed?.Invoke();
    }

    private static void Call(string method, params object[] values)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (instance == null)
        {
            instance = new GameObject(Host).AddComponent<TicketStore>();
            DontDestroyOnLoad(instance.gameObject);
        }
        try
        {
            using (AndroidJavaClass bridge = new AndroidJavaClass(Bridge)) bridge.CallStatic(method, values);
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("BERNEOX: no se pudo usar Google Play. " + error.Message);
            IsBusy = false;
            Forgotten(false);
            Say("Google Play no está disponible en este teléfono.");
        }
#else
        IsBusy = false;
        Forgotten(false);
        Say("Las compras solo funcionan en un teléfono Android.");
#endif
    }

    /// <summary>Called from Java: a word, and in the lines below what goes with it.</summary>
    public void OnStore(string message)
    {
        string[] lines = (message ?? string.Empty).Split('\n');
        switch (lines[0])
        {
            case "prices":
                for (int i = 1; i < lines.Length; i++)
                {
                    int cut = lines[i].IndexOf('=');
                    if (cut > 0 && TicketPacks.Find(lines[i].Substring(0, cut)) != null) Prices[lines[i].Substring(0, cut)] = lines[i].Substring(cut + 1);
                }
                Changed?.Invoke();
                return;
            case "settled":
                IsBusy = false;
                Note = null;
                if (lines.Length == 4 && int.TryParse(lines[2], out int bought) && int.TryParse(lines[3], out int spent))
                {
                    int more = BerneoxWallet.Current.Settle(lines[1], bought, spent);
                    BerneoxWallet.Save();
                    if (more > 0) Bought?.Invoke(more);
                }
                Changed?.Invoke();
                return;
            case "cancelled":
                IsBusy = false;
                Say(null);
                return;
            case "pending":
                IsBusy = false;
                Say("El pago está pendiente. Los billetes llegarán cuando se confirme.");
                return;
            case "later":
                IsBusy = false;
                Say("El pago está hecho. Los billetes llegarán en cuanto haya conexión.");
                return;
            case "other":
                IsBusy = false;
                Say("Hay un pago hecho con otra cuenta de Google. Entra con ella para recibir los billetes.");
                return;
            case "forgotten":
            case "kept":
                Forgotten(lines[0] == "forgotten");
                return;
            case "account":
                IsBusy = false;
                Say("No se pudo comprobar tu cuenta. No se ha cobrado nada.");
                return;
            default:
                IsBusy = false;
                Say("No se pudo completar la compra.");
                return;
        }
    }
}
