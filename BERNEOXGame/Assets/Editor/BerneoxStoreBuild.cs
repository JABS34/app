using System;
using System.IO;
using System.Xml;
using Berneox.Account;
using Berneox.Wallet;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Adds the advertisements of AdMob and the shop of Google Play to the Android project, each one only when the
/// owner has written what it needs (see docs/MONETIZACION.md). Without them nothing changes in the build.
/// </summary>
public sealed class BerneoxStoreBuild : IPostGenerateGradleAndroidProject
{
    public const string KeysFile = "Assets/Resources/BERNEOX/Store/store.json";
    private const string Bridges = "Assets/Editor/Android~/";
    private const string AdsMark = "// BERNEOX: advertisements", ShopMark = "// BERNEOX: shop";
    private const string Android = "http://schemas.android.com/apk/res/android";

    private static readonly string[] AdsLibraries =
    {
        "com.google.android.libraries.ads.mobile.sdk:ads-mobile-sdk:1.7.0",
        "com.google.android.ump:user-messaging-platform:4.0.0"
    };

    private static readonly string[] ShopLibraries = { "com.android.billingclient:billing:9.2.1" };

    // After the entry with Google, which the shop uses, and before the permissions are cleaned.
    public int callbackOrder => 60;

    /// <summary>What the owner has written, or nothing.</summary>
    public static StoreKeys Keys => File.Exists(KeysFile) ? JsonUtility.FromJson<StoreKeys>(File.ReadAllText(KeysFile)) ?? new StoreKeys() : new StoreKeys();

    /// <param name="path">Folder of the unityLibrary module.</param>
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (!File.Exists(KeysFile)) return;
        string problem = Check(File.ReadAllText(KeysFile), EditorUserBuildSettings.development, File.Exists(BerneoxGoogleBuild.ClientFile));
        if (problem != null) throw new BuildFailedException("BERNEOX: " + KeysFile + " " + problem);

        StoreKeys keys = Keys;
        string gradle = Path.Combine(path, "build.gradle");
        if (keys.HasAds)
        {
            AddBridge(path, "AdsBridge");
            File.WriteAllText(gradle, BerneoxGoogleBuild.AddLibraries(File.ReadAllText(gradle), AdsMark, AdsLibraries));
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            XmlDocument manifest = new XmlDocument();
            manifest.Load(file);
            AddApplication(manifest, keys.adMobApplication);
            manifest.Save(file);
        }
        if (keys.HasServer)
        {
            AddBridge(path, "TicketServer");
            AddBridge(path, "BillingBridge");
            File.WriteAllText(gradle, BerneoxGoogleBuild.AddLibraries(File.ReadAllText(gradle), ShopMark, ShopLibraries));
        }
        Debug.Log("BERNEOX: advertisements " + (keys.HasAds ? "added" : "left out") + ", shop " + (keys.HasServer ? "added" : "left out") + ", games between two phones " + (keys.HasDuels ? "added." : "left out."));
    }

    private static void AddBridge(string path, string name)
    {
        string folder = Path.Combine(path, "src", "main", "java", "com", "berneox", "app");
        Directory.CreateDirectory(folder);
        File.Copy(Bridges + name + ".java", Path.Combine(folder, name + ".java"), true);
        File.AppendAllText(Path.Combine(path, "proguard-unity.txt"), "\n-keep class com.berneox.app." + name + " { *; }\n");
    }

    /// <summary>What is wrong with the file, or null.</summary>
    /// <param name="hasGoogle">Whether the entry with Google is ready: without it nobody could buy.</param>
    public static string Check(string text, bool development, bool hasGoogle)
    {
        if (text.Contains("sb_secret_") || text.Contains("\"eyJ")) return "holds a key of Supabase that opens everything. Take it out and renew it: only the one that begins with sb_publishable_ may go in the app.";
        if (GoogleClient.LooksLikeSecret(text) || text.Contains("private_key")) return "holds a secret of Google. Take it out and renew it: anybody could read it inside the app.";
        StoreKeys keys;
        try
        {
            keys = JsonUtility.FromJson<StoreKeys>(text);
        }
        catch (ArgumentException)
        {
            return "is not valid JSON.";
        }
        if (keys == null) return "is empty.";
        bool ads = !string.IsNullOrEmpty(keys.adMobApplication) || !string.IsNullOrEmpty(keys.rewardedAd);
        if (ads && !keys.HasAds) return "needs both identifiers of AdMob: the one of the application has a ~ and the one of the rewarded ad has a /";
        if (ads && keys.IsTest && !development) return "has the identifiers that Google gives for tests. A version for players needs those of the owner.";
        if (!string.IsNullOrEmpty(keys.server) && !keys.HasServer) return "needs the address of the server to begin with https:// and to have nothing after a ? in it.";
        if (!string.IsNullOrEmpty(keys.duels) && !keys.HasDuels) return "needs the address of the games between two to begin with https:// and to have nothing after a ? in it, and a key that begins with sb_publishable_ if there is one.";
        if (keys.HasDuels && keys.duels.Contains("/rest/v1/") && string.IsNullOrEmpty(keys.duelsKey)) return "has the rooms in Supabase, and they need its public key in \"duelsKey\": see docs/EN_LINEA.md.";
        if (keys.HasServer && !hasGoogle) return "has a server, but the entry with Google is not ready: see docs/CUENTA.md.";
        return null;
    }

    /// <summary>Google closes the app at the start if this line is not in its manifest.</summary>
    public static void AddApplication(XmlDocument manifest, string application)
    {
        const string name = "com.google.android.gms.ads.APPLICATION_ID";
        XmlElement parent = (XmlElement)manifest.DocumentElement.SelectSingleNode("application")
            ?? (XmlElement)manifest.DocumentElement.AppendChild(manifest.CreateElement("application"));
        XmlElement line = null;
        foreach (XmlNode node in parent.SelectNodes("meta-data"))
            if (((XmlElement)node).GetAttribute("name", Android) == name) line = (XmlElement)node;
        line = line ?? (XmlElement)parent.AppendChild(manifest.CreateElement("meta-data"));
        line.SetAttribute("name", Android, name);
        line.SetAttribute("value", Android, application);
    }
}
