using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// One place that applies the Android project settings from the kickoff brief.
    /// Run from the menu, or headless:
    /// Unity -batchmode -projectPath . -buildTarget Android
    ///       -executeMethod ConNuoc.EditorTools.ProjectSetup.ApplyFromCommandLine -quit
    /// </summary>
    public static class ProjectSetup
    {
        // Placeholder: confirm with the owner before the first store upload.
        public const string PackageName = "com.tranphuonghoa.connuoc";
        public const int TargetApiLevel = 36;

        [MenuItem("Tools/Con Nuoc/Apply Android Settings")]
        public static void ApplyAndroidSettings()
        {
            SwitchToAndroid();
            ApplyOrientation();
            ApplyScripting();
            ApplyAndroidPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log(Describe());
        }

        public static void ApplyFromCommandLine()
        {
            ApplyAndroidSettings();
            EditorApplication.Exit(0);
        }

        /// <summary>TextMeshPro needs its essential resources (shaders, settings, LiberationSans) in Assets/.</summary>
        [MenuItem("Tools/Con Nuoc/Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = System.IO.Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(package, false);
            AssetDatabase.Refresh();
        }

        public static void ImportTmpEssentialsFromCommandLine()
        {
            ImportTmpEssentials();
            EditorApplication.Exit(0);
        }

        [MenuItem("Tools/Con Nuoc/Log Android Settings")]
        public static void LogSettings() => Debug.Log(Describe());

        static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        static void ApplyOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        static void ApplyScripting()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        static void ApplyAndroidPlayer()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApiLevel;
            // Minimum API level intentionally left at the editor default.
            PlayerSettings.Android.forceInternetPermission = false; // no network, no permissions
            PlayerSettings.Android.forceSDCardPermission = false;
        }

        static string Describe()
        {
            return "[ConNuoc] Android settings:" +
                   $"\n  active target   = {EditorUserBuildSettings.activeBuildTarget}" +
                   $"\n  orientation     = {PlayerSettings.defaultInterfaceOrientation}" +
                   $"\n  backend         = {PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)}" +
                   $"\n  architectures   = {PlayerSettings.Android.targetArchitectures}" +
                   $"\n  target API      = {(int)PlayerSettings.Android.targetSdkVersion}" +
                   $"\n  min API         = {(int)PlayerSettings.Android.minSdkVersion}" +
                   $"\n  package         = {PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}" +
                   $"\n  internet perm   = {PlayerSettings.Android.forceInternetPermission}";
        }
    }
}
