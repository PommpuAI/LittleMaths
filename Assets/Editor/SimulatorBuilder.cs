using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-off helper to export an iOS Xcode project targeting the SIMULATOR SDK,
// so the app can run in the iOS Simulator for trailer capture.
// Invoked via: -executeMethod SimulatorBuilder.Build
public static class SimulatorBuilder
{
    // Normal simulator build (real app, no capture driver).
    public static void Build() => BuildInternal(showcase: false);

    // Capture build: adds the TRAILER_CAPTURE define so TemplateShowcase runs.
    public static void BuildShowcase() => BuildInternal(showcase: true);

    static void BuildInternal(bool showcase)
    {
        // Target the Simulator SDK (default builds target device-only arm64).
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;

        // Toggle the capture-only scripting define for the iOS group.
        var group = NamedBuildTarget.iOS;
        var defines = PlayerSettings.GetScriptingDefineSymbols(group)
            .Split(';').Where(d => d.Length > 0 && d != "TRAILER_CAPTURE").ToList();
        if (showcase) defines.Add("TRAILER_CAPTURE");
        PlayerSettings.SetScriptingDefineSymbols(group, string.Join(";", defines));
        Debug.Log("[SimulatorBuilder] Defines: " + string.Join(";", defines));

        var scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            scenes = new[] { "Assets/MathSafari/Scenes/Main.unity" };
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Build_Sim",
            target = BuildTarget.iOS,
            options = BuildOptions.None,
        };

        Debug.Log("[SimulatorBuilder] Building " + scenes.Length + " scene(s) to Build_Sim (Simulator SDK)...");
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log("[SimulatorBuilder] Result: " + summary.result + ", errors: " + summary.totalErrors);

        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
