using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// BERNEOX works without a connection, so a version for players must not even ask Android for one.
/// Development builds keep it, because the profiler and the debugger need it.
/// </summary>
public sealed class BerneoxAndroidPrivacy : IPostGenerateGradleAndroidProject
{
    private const string Android = "http://schemas.android.com/apk/res/android";
    private const string Tools = "http://schemas.android.com/tools";
    private static readonly string[] Unused = { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" };

    public int callbackOrder => 100;

    /// <param name="path">Folder of the unityLibrary module; the app itself is in the one beside it.</param>
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (EditorUserBuildSettings.development) return;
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
            RemoveUnused(manifest);
            manifest.Save(file);
        }
    }

    /// <summary>Takes out the permissions and tells the merger to drop them if a library brings them back.</summary>
    public static void RemoveUnused(XmlDocument manifest)
    {
        XmlElement root = manifest.DocumentElement;
        // The list of nodes follows the document while it changes, so the ones to remove are gathered first.
        var found = new List<XmlNode>();
        foreach (XmlNode node in root.SelectNodes("uses-permission"))
            if (System.Array.IndexOf(Unused, ((XmlElement)node).GetAttribute("name", Android)) >= 0) found.Add(node);
        foreach (XmlNode node in found) root.RemoveChild(node);
        root.SetAttribute("xmlns:tools", Tools);
        foreach (string permission in Unused)
        {
            XmlElement drop = manifest.CreateElement("uses-permission");
            drop.SetAttribute("name", Android, permission);
            drop.SetAttribute("node", Tools, "remove");
            root.AppendChild(drop);
        }
    }
}
