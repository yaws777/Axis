using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Command-line iOS export. Writes an Xcode project to Builds/iOS.
// The unsigned .ipa is compiled from it on macOS (.github/workflows/ios-ipa.yml).
public static class CliIOSBuild
{
    public static void Build()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.stierspresents.axis");

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/iOS",
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("CLI build result: " + report.summary.result);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
