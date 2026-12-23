using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>
/// Builds the two coursework players ("before" and "after") via Unity batchmode.
/// </summary>
public static class BuildCoursework
{
    private static readonly string[] Scenes =
    {
        "Assets/Scenes/Menu.unity",
        "Assets/Localization/Scenes/Settings.unity",
        "Assets/Scenes/Loading.unity",
        "Assets/Scenes/Main.unity"
    };

    public static void BuildBefore()
    {
        Build("C:/Users/maxsh/tmp_amy_ego/otval_builds/before/OtvalBashki.exe");
    }

    public static void BuildAfter()
    {
        // Build settings: managed code stripping (reduces the size of the managed assemblies).
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone, ManagedStrippingLevel.Medium);
        Build("C:/Users/maxsh/tmp_amy_ego/otval_builds/after/OtvalBashki.exe");
    }

    private static void Build(string locationPathName)
    {
        var opts = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = locationPathName,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        UnityEngine.Debug.Log("COURSEWORK_BUILD " + report.summary.result
            + " errors=" + report.summary.totalErrors
            + " size=" + report.summary.totalSize
            + " time=" + report.summary.totalTime);
    }
}
