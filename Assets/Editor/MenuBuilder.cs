using System.Linq;
using ConNuoc.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// Title screen (owner's request, NOTES.md): Tools > Con Nuoc > Build Menu Scene creates Assets/Scenes/Menu.unity
    /// (title, Chơi / Cài đặt / Thoát, Settings, quit dialog), wires MenuView and sets the build scene list to
    /// [Menu, LevelSelect, Play]. Re-running rebuilds the scene (asks first).
    /// </summary>
    public static class MenuBuilder
    {
        public const string ScenePath = "Assets/Scenes/Menu.unity";
        static readonly Color Sea = new Color32(0x0E, 0x22, 0x33, 255);

        [MenuItem("Tools/Con Nuoc/Build Menu Scene")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.LogError("[ConNuoc] Import TMP Essential Resources first.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Build Menu Scene", $"{ScenePath} exists. Rebuild it (hand edits are lost)?", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HudBuilder.LoadSharedUiAssets();
            BuildMenu(BuildCamera());
            HudBuilder.EnsureEventSystem();
            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildScenes.Apply();
            Debug.Log($"[ConNuoc] {ScenePath} built; build scenes = [Menu, LevelSelect, Play].");
        }

        static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sea;
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            return camera;
        }

        static void BuildMenu(Camera camera)
        {
            var canvasGo = HudBuilder.NewCanvas(camera, "Menu UI");
            var view = canvasGo.AddComponent<MenuView>();
            var safe = UiBuilder.Stretch(UiBuilder.Rect("Safe Area", canvasGo.transform));
            safe.gameObject.AddComponent<SafeAreaPanel>();

            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Title", safe), true, 380, 200), "Con Nước", 150);
            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Subtitle", safe), true, 590, 70), "Tide Steps", 54,
                TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f));

            var play = MenuButton(safe, "Play Button", "Chơi", -80f, new Vector2(620, 200), HudBuilder.WaitColor, 84);
            var settingsButton = MenuButton(safe, "Settings Button", "Cài đặt", -330f, new Vector2(520, 150), HudBuilder.ButtonColor, 56);
            var quit = MenuButton(safe, "Quit Button", "Thoát", -530f, new Vector2(520, 150), HudBuilder.ButtonColor, 56);

            var quitDialog = BuildQuitDialog(canvasGo.transform, out var yes, out var no);
            var settings = HudBuilder.BuildSettingsPanel(canvasGo);
            HudBuilder.Wire(view, ("playButton", play), ("settingsButton", settingsButton), ("quitButton", quit),
                ("settings", settings), ("quitDialog", quitDialog), ("quitYesButton", yes), ("quitNoButton", no));
            quitDialog.SetActive(false);
        }

        /// <summary>A button centred horizontally, <paramref name="y"/> below the middle of the safe area.</summary>
        static Button MenuButton(RectTransform parent, string name, string label, float y, Vector2 size, Color color, float fontSize) =>
            UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect(name, parent), 0.5f, 0.5f, size, new Vector2(0f, y)), color, label, fontSize);

        static GameObject BuildQuitDialog(Transform canvas, out Button yes, out Button no)
        {
            var panel = UiBuilder.Stretch(UiBuilder.Rect("Quit Dialog", canvas));
            UiBuilder.Image(panel, HudBuilder.Dim);
            var box = UiBuilder.Box(UiBuilder.Rect("Box", panel), 0.5f, 0.5f, new Vector2(800, 460));
            UiBuilder.Image(box, HudBuilder.PanelColor, rounded: true);
            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Title", box), true, 70, 100), "Thoát trò chơi?", 64);
            no = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("No", box), 0.28f, 0f, new Vector2(320, 130), new Vector2(0, 110)),
                HudBuilder.WaitColor, "Ở lại", 44);
            yes = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Yes", box), 0.72f, 0f, new Vector2(320, 130), new Vector2(0, 110)),
                HudBuilder.ButtonColor, "Thoát", 44);
            return panel.gameObject;
        }
    }

    /// <summary>The scenes in a build, first = app start: Menu → LevelSelect → Play.</summary>
    public static class BuildScenes
    {
        public static void Apply()
        {
            EditorBuildSettings.scenes = new[] { MenuBuilder.ScenePath, LevelSelectBuilder.ScenePath, LevelCheckerWindow.PlayScenePath }
                .Where(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) // a scene not built yet is left out
                .Select(path => new EditorBuildSettingsScene(path, true))
                .ToArray();
            AssetDatabase.SaveAssets(); // writes ProjectSettings/EditorBuildSettings.asset now
        }
    }
}
