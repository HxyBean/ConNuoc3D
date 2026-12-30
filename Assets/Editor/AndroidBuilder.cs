using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// Development APK for sideloading over USB. Signed with Unity's debug keystore.
    /// Menu: Tools > Con Nuoc > Build Development APK, or headless:
    /// Unity -batchmode -projectPath . -buildTarget Android -executeMethod ConNuoc.EditorTools.AndroidBuilder.BuildDevelopmentApkFromCommandLine
    /// </summary>
    public static class AndroidBuilder
    {
        public const string OutputPath = "Builds/ConNuoc-dev.apk";

        [MenuItem("Tools/Con Nuoc/Build Development APK")]
        public static bool BuildDevelopmentApk()
        {
            ProjectSetup.ApplyAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = true;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            });

            var summary = report.summary;
            Debug.Log($"[ConNuoc] Build {summary.result}: {OutputPath}, {summary.totalSize / (1024f * 1024f):F1} MB, " +
                      $"{summary.totalErrors} errors, {summary.totalWarnings} warnings, {summary.totalTime:mm\\:ss}, scenes: {string.Join(", ", scenes)}");
            return summary.result == BuildResult.Succeeded;
        }

        public static void BuildDevelopmentApkFromCommandLine()
        {
            bool ok = BuildDevelopmentApk();
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
