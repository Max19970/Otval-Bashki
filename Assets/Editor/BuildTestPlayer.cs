using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildTestPlayer
{
    public static void Run()
    {
        var opts = new BuildPlayerOptions
        {
            scenes = new[]
            {
                "Assets/Localization/Scenes/Settings.unity",
                "Assets/Scenes/Menu.unity",
                "Assets/Scenes/Loading.unity",
                "Assets/Scenes/Main.unity"
            },
            locationPathName = "C:/Users/maxsh/tmp_amy_ego/OtvalBashki_test/OtvalBashki_test.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        UnityEngine.Debug.Log("BUILD_RESULT " + report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize);
    }
}
