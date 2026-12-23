using System;
using Berneox.Account;
using UnityEngine;

/// <summary>The account of this device: who plays, and the way in with Google.</summary>
public static class BerneoxAccount
{
    private const string Key = "berneox.account";
    private const string ClientPath = "BERNEOX/Account/google";

    private static PlayerAccount current;
    private static string clientId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        current = null;
        clientId = null;
    }

    public static PlayerAccount Current => current ?? (current = BerneoxStorage.Load<PlayerAccount>(Key).Checked());

    /// <summary>
    /// There is no server yet, so nobody can confirm an account or a payment. Until this changes nothing is sold.
    /// </summary>
    public static PurchaseGate PurchaseGate => Purchases.GateFor(Current, false);

    /// <summary>The identifier of BERNEOX in Google, or an empty text while its owner has not created it.</summary>
    private static string ClientId
    {
        get
        {
            if (clientId != null) return clientId;
            clientId = string.Empty;
            TextAsset file = Resources.Load<TextAsset>(ClientPath);
            if (file == null) return clientId;
            try
            {
                GoogleClient client = JsonUtility.FromJson<GoogleClient>(file.text);
                if (client != null && client.IsValid) clientId = client.webClientId;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("BERNEOX: el archivo " + ClientPath + " no se puede leer.");
            }
            return clientId;
        }
    }

    /// <summary>Whether this version was built with an identifier of Google.</summary>
    public static bool IsGoogleReady => ClientId.Length > 0;
    /// <summary>Players only see the button when it works. Whoever develops always sees it.</summary>
    public static bool OffersGoogle => IsGoogleReady || Debug.isDebugBuild;

    public static void EnterAsGuest() => Store(PlayerAccount.Guest());

    /// <param name="done">Null when it went well, or what to tell the player. An empty text means that they changed their mind.</param>
    public static void EnterWithGoogle(Action<string> done)
    {
        if (!IsGoogleReady)
        {
            done("Falta conectar BERNEOX con Google. Los pasos están en docs/CUENTA.md.");
            return;
        }
        GoogleSignIn.Ask(ClientId, (result, name) =>
        {
            if (result == GoogleSignIn.Result.Done) Store(PlayerAccount.Google(name));
            done(result == GoogleSignIn.Result.Done ? null : result == GoogleSignIn.Result.Cancelled ? string.Empty
                : result == GoogleSignIn.Result.NoAccount ? "Este teléfono no tiene una cuenta de Google. Puedes entrar como invitado."
                : result == GoogleSignIn.Result.Unavailable ? "Aquí no se puede entrar con Google. Puedes entrar como invitado."
                : "No se pudo entrar. Comprueba la conexión e inténtalo otra vez.");
        });
    }

    /// <summary>Records stay on the device: they belong to it and not to the account.</summary>
    public static void Leave()
    {
        GoogleSignIn.Forget();
        Store(PlayerAccount.Guest());
    }

    private static void Store(PlayerAccount account)
    {
        current = account;
        BerneoxStorage.Save(Key, account);
    }
}
