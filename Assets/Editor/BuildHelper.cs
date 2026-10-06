using UnityEngine;
using UnityEditor;
using System.Linq;

public class BuildHelper
{
    [MenuItem("Build/Build APK")]
    public static void BuildAPK()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        
        string path = EditorUtility.SaveFilePanel("Build APK", "", "ARVR_App", "apk");
        if (string.IsNullOrEmpty(path)) return;

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = path;
        buildPlayerOptions.target = BuildTarget.Android;
        buildPlayerOptions.options = BuildOptions.None;

        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("Build Succeeded: " + path);
            EditorUtility.RevealInFinder(path);
        }
        else
        {
            Debug.LogError("Build Failed: " + report.summary.result);
        }
    }
}
