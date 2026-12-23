using System;
using System.IO;
using Berneox.Account;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Adds the entry with Google to the Android project, but only when the owner has written the identifier of
/// BERNEOX in Google. Without it nothing changes in the build: no library, no permission and no button.
/// </summary>
public sealed class BerneoxGoogleBuild : IPostGenerateGradleAndroidProject
{
    public const string ClientFile = "Assets/Resources/BERNEOX/Account/google.json";
    private const string BridgeFile = "Assets/Editor/Android~/GoogleBridge.java";
    private const string Mark = "// BERNEOX: entry with Google";

    private static readonly string[] Libraries =
    {
        "androidx.credentials:credentials:1.6.0",
        "androidx.credentials:credentials-play-services-auth:1.6.0",
        "com.google.android.libraries.identity.googleid:googleid:1.1.1"
    };

    // Before the step that takes out the permissions that a library may bring.
    public int callbackOrder => 50;

    /// <param name="path">Folder of the unityLibrary module.</param>
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (!File.Exists(ClientFile)) return;
        string problem = Check(File.ReadAllText(ClientFile));
        if (problem != null) throw new BuildFailedException("BERNEOX: " + ClientFile + " " + problem);

        string folder = Path.Combine(path, "src", "main", "java", "com", "berneox", "app");
        Directory.CreateDirectory(folder);
        File.Copy(BridgeFile, Path.Combine(folder, "GoogleBridge.java"), true);
        string gradle = Path.Combine(path, "build.gradle");
        File.WriteAllText(gradle, AddLibraries(File.ReadAllText(gradle), Mark, Libraries));
        // The game calls the bridge by its name, so a shrinker must not change it.
        File.AppendAllText(Path.Combine(path, "proguard-unity.txt"), "\n-keep class com.berneox.app.GoogleBridge { *; }\n");
        Debug.Log("BERNEOX: entry with Google added to this build.");
    }

    /// <summary>What is wrong with the file, or null. A secret inside the app could be read by anybody.</summary>
    public static string Check(string text)
    {
        if (GoogleClient.LooksLikeSecret(text)) return "holds a secret of Google. Take it out and renew it: only the web client id belongs there.";
        try
        {
            GoogleClient client = JsonUtility.FromJson<GoogleClient>(text);
            return client != null && client.IsValid ? null : "has no valid web client id, such as 123456789012-abc….apps.googleusercontent.com";
        }
        catch (ArgumentException)
        {
            return "is not valid JSON.";
        }
    }

    /// <param name="mark">Line that says what they are for. With it already there nothing is added.</param>
    public static string AddLibraries(string gradle, string mark, string[] libraries)
    {
        if (gradle.Contains(mark)) return gradle;
        string block = "\n" + mark + "\ndependencies {\n";
        foreach (string library in libraries) block += "    implementation '" + library + "'\n";
        return gradle.TrimEnd() + "\n" + block + "}\n";
    }
}
