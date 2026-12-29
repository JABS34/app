using System;
using System.IO;
using Berneox.Legal;
using Berneox.Wallet;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// A version for players that sells, shows advertisements or lets people in with Google needs somebody who answers
/// for it. While the owner has not written who that is, it is not built. See docs/PUBLICAR.md.
/// </summary>
public sealed class BerneoxLegalBuild : IPostGenerateGradleAndroidProject
{
    public const string OwnerFile = "Assets/Resources/BERNEOX/Legal/owner.json";

    // Before anything is added to the project.
    public int callbackOrder => 40;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        StoreKeys keys = BerneoxStoreBuild.Keys;
        string problem = Check(File.Exists(OwnerFile) ? File.ReadAllText(OwnerFile) : string.Empty);
        if (problem == null) return;
        bool needed = keys.HasAds || keys.HasServer || keys.HasDuels || File.Exists(BerneoxGoogleBuild.ClientFile);
        if (needed && !EditorUserBuildSettings.development) throw new BuildFailedException("BERNEOX: " + OwnerFile + " " + problem);
        Debug.LogWarning("BERNEOX: " + OwnerFile + " " + problem + " Google Play asks for the privacy text of every app before it is published.");
    }

    /// <summary>What is missing in the file, or null.</summary>
    public static string Check(string text)
    {
        LegalOwner owner;
        try
        {
            owner = JsonUtility.FromJson<LegalOwner>(text) ?? new LegalOwner();
        }
        catch (ArgumentException)
        {
            return "is not valid JSON.";
        }
        string missing = string.Join(", ", owner.Missing());
        return missing.Length == 0 ? null : "still needs: " + missing + ".";
    }
}
