using System;
using System.Collections.Generic;
using Berneox.Account;
using Berneox.Pass;
using Berneox.Wallet;
using UnityEngine;

/// <summary>
/// Buying billetes and the pass with Google Play. A purchase only counts when the server of BERNEOX has asked Google and
/// answers what this account has bought; the phone never adds by itself anything that is paid for. Without the
/// identifiers of the owner nothing is sold and players do not even see it (see docs/MONETIZACION.md).
/// </summary>
public sealed class TicketStore : MonoBehaviour
{
    private const string Bridge = "com.berneox.app.BillingBridge";
    private const string Host = "BERNEOX Store";

    private static readonly Dictionary<string, string> Prices = new Dictionary<string, string>();
    /// <summary>What the server said is still good for this long: opening a page twice does not ask twice.</summary>
    private const float FreshSeconds = 300f;

    private static TicketStore instance;
    private static float settledAt = float.NegativeInfinity, askedAt = float.NegativeInfinity;
    private static string settledFor;
    private static Action<bool> forgetting;

    /// <summary>What the last try to buy has to say, or null.</summary>
    public static string Note { get; private set; }
    /// <summary>A purchase is on its way.</summary>
    public static bool IsBusy { get; private set; }
    /// <summary>The prices, the note or the wait are not the same as before.</summary>
    public static event Action Changed;
    /// <summary>The server has confirmed so many new ones.</summary>
    public static event Action<int> Bought;
    /// <summary>The server has confirmed the golden way of the pass.</summary>
    public static event Action PassBought;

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
        PassBought = null;
        settledAt = askedAt = float.NegativeInfinity;
        settledFor = null;
    }

    /// <summary>Whether this version was built with a server that confirms accounts and payments.</summary>
    public static bool IsConnected => BerneoxWallet.Keys.HasServer && BerneoxAccount.IsGoogleReady;
    /// <summary>Players only see the packs when they can be bought. Whoever develops always sees them.</summary>
    public static bool IsOffered => IsConnected || Debug.isDebugBuild;

    /// <summary>The price as Google Play writes it, in the money of the player. Null until it answers.</summary>
    public static string PriceOf(TicketPack pack) => Prices.TryGetValue(pack.Id, out string price) ? price : null;

    /// <summary>What to write on a button: the price, or the suggested one for whoever develops without Google Play.</summary>
    public static string LabelOf(TicketPack pack) => PriceOf(pack) ?? (IsConnected ? "…" : pack.Example);

    /// <summary>
    /// Asks for the prices, and finishes any payment that was left halfway. What was asked a moment ago is not
    /// asked again, unless somebody is waiting for an answer.
    /// </summary>
    public static void Open(bool insist = false)
    {
        Note = null;
        if (!IsConnected) return;
        bool google = BerneoxAccount.Current.Kind == AccountKind.Google;
        string account = google ? "Google " + BerneoxAccount.Current.name : string.Empty;
        float now = Time.realtimeSinceStartup;
        bool known = Prices.Count > 0 && account == settledFor && now - settledAt < FreshSeconds, asking = account == settledFor && now - askedAt < 10f;
        if (!insist && (known || asking)) return;
        settledFor = account;
        askedAt = now;
        // Without an account only the prices are asked for.
        settledAt = google ? float.NegativeInfinity : now;
        List<string> packs = new List<string>();
        foreach (TicketPack pack in TicketPacks.OnSale) packs.Add(pack.Id);
        Call("open", Host, BerneoxAccount.ClientId, BerneoxWallet.Keys.server, string.Join(",", packs.ToArray()), google, BerneoxWallet.Current.owner, BerneoxWallet.Current.spent, BerneoxPass.Current.points);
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
            Open(true);
            return;
        }
        IsBusy = true;
        Note = null;
        Changed?.Invoke();
        Call("buy", pack.Id, BerneoxWallet.Current.owner, BerneoxWallet.Current.spent, BerneoxPass.Current.points);
    }

    /// <summary>
    /// Tells the server that a paid billete has been used, without anybody waiting for it. It never opens a window
    /// of Google: if there is no connection, or Google has to ask who the player is, it is told when the shop opens.
    /// </summary>
    public static void Report()
    {
        TicketWallet wallet = BerneoxWallet.Current;
        if (!IsConnected || !wallet.HasNews || BerneoxAccount.Current.Kind != AccountKind.Google) return;
        TryCall("report", Host, BerneoxWallet.Keys.server, wallet.owner, wallet.spent, BerneoxPass.Current.points);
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
            settledAt = float.NegativeInfinity;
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

    /// <summary>For what the player has asked for: if it cannot be done, it is said.</summary>
    private static void Call(string method, params object[] values)
    {
        if (TryCall(method, values)) return;
        IsBusy = false;
        Forgotten(false);
        Say(Application.isEditor ? "Las compras solo funcionan en un teléfono Android." : "Google Play no está disponible en este teléfono.");
    }

    private static bool TryCall(string method, params object[] values)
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
            return true;
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("BERNEOX: no se pudo usar Google Play. " + error.Message);
        }
#endif
        return false;
    }

    /// <summary>The server has answered. The passes come as "pase_1=1200", with the points that it remembers of each one.</summary>
    private static void Settle(string account, int bought, int spent, string passes)
    {
        settledAt = Time.realtimeSinceStartup;
        List<string> owned = new List<string>();
        int points = 0;
        foreach (string each in passes.Split(','))
        {
            int cut = each.IndexOf('=');
            if (cut <= 0) continue;
            owned.Add(each.Substring(0, cut));
            if (each.Substring(0, cut) == SeasonPass.Id) int.TryParse(each.Substring(cut + 1), out points);
        }
        bool before = BerneoxWallet.Current.OwnsPass;
        int more = BerneoxWallet.Current.Settle(account, bought, spent, owned);
        BerneoxWallet.Save();
        BerneoxPass.Remember(points);
        if (more > 0) Bought?.Invoke(more);
        if (!before && BerneoxWallet.Current.OwnsPass) PassBought?.Invoke();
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
                if (lines.Length == 5 && int.TryParse(lines[2], out int bought) && int.TryParse(lines[3], out int spent)) Settle(lines[1], bought, spent, lines[4]);
                Changed?.Invoke();
                return;
            case "noted":
                if (lines.Length != 3 || !int.TryParse(lines[2], out int noted)) return;
                BerneoxWallet.Current.Told(lines[1], noted);
                BerneoxWallet.Save();
                return;
            case "cancelled":
                IsBusy = false;
                Say(null);
                return;
            case "pending":
                IsBusy = false;
                settledAt = float.NegativeInfinity;
                Say("El pago está pendiente. La compra llegará cuando se confirme.");
                return;
            case "later":
                IsBusy = false;
                settledAt = float.NegativeInfinity;
                Say("El pago está hecho. La compra llegará en cuanto haya conexión.");
                return;
            case "other":
                IsBusy = false;
                Say("Hay un pago hecho con otra cuenta de Google. Entra con ella para recibir la compra.");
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
