using System.Collections.Generic;
using System.IO;
using System.Xml;
using Berneox.Wallet;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// BERNEOX works without a connection, so a version for players only asks Android for one when it has
/// advertisements, a shop or games between two phones. Development builds keep it, because the profiler and the debugger need it.
/// The identifier that Android gives to each phone for advertising is never used, so nobody may ask for it.
/// </summary>
public sealed class BerneoxAndroidPrivacy : IPostGenerateGradleAndroidProject
{
    private const string Android = "http://schemas.android.com/apk/res/android";
    private const string Tools = "http://schemas.android.com/tools";
    private static readonly string[] Connection = { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" };
    private static readonly string[] Advertising =
    {
        "com.google.android.gms.permission.AD_ID", "android.permission.ACCESS_ADSERVICES_AD_ID",
        "android.permission.ACCESS_ADSERVICES_ATTRIBUTION", "android.permission.ACCESS_ADSERVICES_TOPICS"
    };

    public int callbackOrder => 100;

    /// <param name="path">Folder of the unityLibrary module; the app itself is in the one beside it.</param>
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        StoreKeys keys = BerneoxStoreBuild.Keys;
        var unused = new List<string>(Advertising);
        if (!EditorUserBuildSettings.development && !keys.HasAds && !keys.HasServer && !keys.HasDuels) unused.AddRange(Connection);
        // The manifest of the app has the last word over those of the libraries.
        foreach (string module in new[] { path, Path.Combine(path, "..", "launcher") })
        {
            string file = Path.Combine(module, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file))
            {
                Debug.LogWarning("BERNEOX: no manifest to clean in " + file);
                continue;
            }
            XmlDocument manifest = new XmlDocument();
            manifest.Load(file);
            RemoveUnused(manifest, unused);
            manifest.Save(file);
        }
    }

    /// <summary>Takes out the permissions and tells the merger to drop them if a library brings them back.</summary>
    public static void RemoveUnused(XmlDocument manifest, List<string> unused)
    {
        XmlElement root = manifest.DocumentElement;
        // The list of nodes follows the document while it changes, so the ones to remove are gathered first.
        var found = new List<XmlNode>();
        foreach (XmlNode node in root.SelectNodes("uses-permission"))
            if (unused.Contains(((XmlElement)node).GetAttribute("name", Android))) found.Add(node);
        foreach (XmlNode node in found) root.RemoveChild(node);
        root.SetAttribute("xmlns:tools", Tools);
        foreach (string permission in unused)
        {
            XmlElement drop = manifest.CreateElement("uses-permission");
            drop.SetAttribute("name", Android, permission);
            drop.SetAttribute("node", Tools, "remove");
            root.AppendChild(drop);
        }
    }
}
