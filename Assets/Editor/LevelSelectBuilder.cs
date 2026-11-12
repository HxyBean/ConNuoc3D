using ConNuoc.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// Step 9.1 (same choice as the HUD: built by a menu, NOTES.md): Tools > Con Nuoc > Build Level Select Scene.
    /// Creates Assets/Scenes/LevelSelect.unity with the 2D layout (top bar with pearls and Settings, a vertical
    /// scroll of islands filled at runtime by LevelSelectView, toast, quit dialog, Settings), wires every slot,
    /// and sets the build scene list to [LevelSelect, Play]. Re-running rebuilds the scene (asks first).
    /// </summary>
    public static class LevelSelectBuilder
    {
        public const string ScenePath = "Assets/Scenes/LevelSelect.unity";
        const string DatabasePath = "Assets/Data/LevelDatabase.asset";
        static readonly Color Sea = new Color32(0x0E, 0x22, 0x33, 255);

        [MenuItem("Tools/Con Nuoc/Build Level Select Scene")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.LogError("[ConNuoc] Import TMP Essential Resources first.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Build Level Select Scene", $"{ScenePath} exists. Rebuild it (hand edits are lost)?", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HudBuilder.LoadSharedUiAssets();
            BuildMap(BuildCamera());
            HudBuilder.EnsureEventSystem();
            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes();
            Debug.Log($"[ConNuoc] {ScenePath} built; build scenes = [LevelSelect, Play].");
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

        static void BuildMap(Camera camera)
        {
            var canvasGo = HudBuilder.NewCanvas(camera, "Map UI");
            var view = canvasGo.AddComponent<LevelSelectView>();
            var safe = UiBuilder.Stretch(UiBuilder.Rect("Safe Area", canvasGo.transform));
            safe.gameObject.AddComponent<SafeAreaPanel>();

            var top = UiBuilder.Strip(UiBuilder.Rect("Top Bar", safe), true, 0, 160);
            UiBuilder.Image(top, HudBuilder.Bar);
            UiBuilder.Text(UiBuilder.Stretch(UiBuilder.Rect("Title", top), 40, 0, 560, 0), "Con Nước", 64, TextAlignmentOptions.Left);
            var pearls = UiBuilder.Text(UiBuilder.Stretch(UiBuilder.Rect("Pearls", top), 420, 0, 260, 0), "Ngọc: 0/10", 42,
                TextAlignmentOptions.Right, new Color(0.85f, 0.95f, 1f));
            var settingsButton = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Settings Button", top), 1f, 0.5f,
                new Vector2(200, 110), new Vector2(-125, 0)), HudBuilder.ButtonColor, "Cài đặt", 36);

            var scroll = BuildScroll(safe, out var content);
            var toast = UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Toast", safe), false, 60, 80), "", 40,
                TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.6f));
            var quit = BuildQuitDialog(canvasGo.transform, out var yes, out var no);
            var settings = HudBuilder.BuildSettingsPanel(canvasGo);

            HudBuilder.Wire(view, ("database", AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath)),
                ("scroll", scroll), ("content", content), ("pearlsText", pearls), ("toastText", toast),
                ("settingsButton", settingsButton), ("settings", settings),
                ("quitDialog", quit), ("quitYesButton", yes), ("quitNoButton", no),
                ("font", UiBuilder.Font), ("islandSprite", UiBuilder.Ring), ("starSprite", UiBuilder.Star),
                ("dotSprite", UiBuilder.Ring));
            quit.SetActive(false);
        }

        static ScrollRect BuildScroll(RectTransform safe, out RectTransform content)
        {
            var viewport = UiBuilder.Stretch(UiBuilder.Rect("Map Viewport", safe), 0, 0, 0, 160);
            UiBuilder.Image(viewport, new Color(0.06f, 0.2f, 0.3f), raycast: true);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UiBuilder.Rect("Islands", viewport);
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(1f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.sizeDelta = new Vector2(0f, 2000f);

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;
            return scroll;
        }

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

        static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),                          // first scene = app start
                new EditorBuildSettingsScene(LevelCheckerWindow.PlayScenePath, true),
            };
        }
    }
}
