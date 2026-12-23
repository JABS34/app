using System;
using Berneox.Wallet;
using UnityEngine;

/// <summary>The billetes of this device, and the identifiers with which the owner connects ads and purchases.</summary>
public static class BerneoxWallet
{
    private const string Key = "berneox.wallet";
    private const string KeysPath = "BERNEOX/Store/store";

    private static TicketWallet current;
    private static StoreKeys keys;

    /// <summary>The balance is not the same as before.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        current = null;
        keys = null;
        Changed = null;
    }

    public static TicketWallet Current => current ?? (current = BerneoxStorage.Load<TicketWallet>(Key));

    /// <summary>What the owner has written in store.json. Without that file everything in it is empty.</summary>
    public static StoreKeys Keys
    {
        get
        {
            if (keys != null) return keys;
            keys = new StoreKeys();
            TextAsset file = Resources.Load<TextAsset>(KeysPath);
            if (file == null) return keys;
            try
            {
                keys = JsonUtility.FromJson<StoreKeys>(file.text) ?? keys;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("BERNEOX: el archivo " + KeysPath + " no se puede leer.");
            }
            return keys;
        }
    }

    /// <summary>Call after changing the wallet.</summary>
    public static void Save()
    {
        BerneoxStorage.Save(Key, Current);
        Changed?.Invoke();
    }

    public static string Count(int tickets) => tickets + (tickets == 1 ? " billete" : " billetes");
}
