using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One file to put on a phone and try the game, from the menu or from a terminal:
/// Unity -batchmode -quit -projectPath BERNEOXGame -buildTarget Android -executeMethod BerneoxTestApk.Build
/// It is a development build: it brings the drafts of Trivia and the test advertisements, and it runs slower than
/// the version for players. Unity signs it with its own test key, which Google Play does not accept.
/// </summary>
public static class BerneoxTestApk
{
    /// <summary>Beside Assets, in a folder that git leaves out.</summary>
    public const string Output = "Builds/BERNEOX-prueba.apk";

    [MenuItem("BERNEOX/Crear APK de prueba")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new BuildFailedException("BERNEOX: this Unity cannot build for Android. Add «Android Build Support», with its SDK, NDK and OpenJDK, from Unity Hub.");

        var bad = BerneoxAssetImport.BadPictures();
        if (bad.Count > 0) throw new BuildFailedException("BERNEOX: " + bad.Count + " pictures were not imported well, such as " + bad[0] + ". Import Assets/Resources/BERNEOX again.");

        // The other build scripts read these two, so they are set for this build and put back afterwards.
        bool development = EditorUserBuildSettings.development, bundle = EditorUserBuildSettings.buildAppBundle;
        try
        {
            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = Output,
                targetGroup = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.CompressWithLz4
            });
            // From a terminal, only an exception makes Unity end with an error.
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("BERNEOX: the test APK was not built (" + report.summary.result + ", " + report.summary.totalErrors + " errors). The first red line above says why.");
        }
        finally
        {
            EditorUserBuildSettings.development = development;
            EditorUserBuildSettings.buildAppBundle = bundle;
        }
        Debug.Log("BERNEOX: test APK ready in " + Path.GetFullPath(Output));
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(Output);
    }
}
