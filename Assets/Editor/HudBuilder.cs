using System.IO;
using System.Linq;
using ConNuoc.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// Step 5.2 (owner's choice, NOTES.md): builds the portrait HUD of the 2D version into the open scene and
    /// wires every Inspector slot. Menu: Tools > Con Nuoc > Build HUD. Re-running deletes the old "HUD" and
    /// builds it again, so hand edits to the HUD are lost: tweak colours / sizes after the last run.
    /// Placeholder sprites are Unity's built-in UI sprites; the font is a dynamic LiberationSans asset with
    /// every Vietnamese letter.
    /// </summary>
    public static class HudBuilder
    {
        const string HudName = "HUD";
        const string FontPath = "Assets/Fonts/UI Font (LiberationSans Dynamic).asset";
        const string SourceFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        /// <summary>Vietnamese letters pre-baked into the dynamic font atlas (others are added on demand).</summary>
        const string VietnameseSample =
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

        internal static readonly Color Bar = new Color32(0x0A, 0x18, 0x24, 235);
        internal static readonly Color ButtonColor = new Color32(0x24, 0x4A, 0x66, 255);
        internal static readonly Color WaitColor = new Color32(0x2E, 0x86, 0xC1, 255);
        internal static readonly Color PanelColor = new Color32(0x16, 0x34, 0x4A, 255);
        internal static readonly Color Dim = new Color(0f, 0f, 0f, 0.62f);

        [MenuItem("Tools/Con Nuoc/Build HUD")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.LogError("[ConNuoc] Import TMP Essential Resources first (Window > TextMeshPro > Import TMP Essential Resources).");
                return;
            }
            var camera = FindCamera();
            if (camera == null)
            {
                Debug.LogError("[ConNuoc] Build HUD: the open scene needs a camera with CameraFitter (Main Camera).");
                return;
            }
            LoadSharedUiAssets();
            RemoveOldHud();
            var hud = BuildHud(camera);
            EnsureEventSystem();
            WireCameraFitter(camera, hud.BoardArea);
            Undo.RegisterCreatedObjectUndo(hud.gameObject, "Build HUD");
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            Selection.activeGameObject = hud.gameObject;
            Debug.Log("[ConNuoc] HUD built and wired. Save the scene (Ctrl+S).");
        }

        // ---- setup ----

        static Camera FindCamera()
        {
            var fitter = Object.FindObjectsByType<CameraFitter>(FindObjectsSortMode.None).FirstOrDefault();
            return fitter != null ? fitter.GetComponent<Camera>() : Camera.main;
        }

        static void RemoveOldHud()
        {
            foreach (var old in Object.FindObjectsByType<HudView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (old.gameObject.name == HudName) Undo.DestroyObjectImmediate(old.gameObject);
        }

        internal static void LoadSharedUiAssets()
        {
            UiBuilder.Font = BuildFont();
            UiBuilder.Rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            UiBuilder.Square = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            UiBuilder.Ring = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            UiBuilder.Star = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        }

        static TMP_FontAsset BuildFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            var font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            font.name = "UI Font";
            Directory.CreateDirectory(Path.GetDirectoryName(FontPath));
            AssetDatabase.CreateAsset(font, FontPath);
            font.material.name = "UI Font Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.atlasTexture.name = "UI Font Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.TryAddCharacters(AsciiPrintable() + VietnameseSample);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        static string AsciiPrintable()
        {
            var chars = new char[95];
            for (int i = 0; i < chars.Length; i++) chars[i] = (char)(32 + i);
            return new string(chars);
        }

        internal static void EnsureEventSystem()
        {
            if (Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length > 0) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Build HUD");
        }

        static void WireCameraFitter(Camera camera, RectTransform boardArea)
        {
            var fitter = camera.GetComponent<CameraFitter>();
            if (fitter != null) Wire(fitter, ("boardArea", boardArea));
        }

        // ---- HUD (layout of the 2D version, reference 1080 × 1920) ----

        internal static GameObject NewCanvas(Camera camera, string name = HudName)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f; // in front of the board: CameraFitter keeps the board 10+ units away
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        static HudView BuildHud(Camera camera)
        {
            var canvasGo = NewCanvas(camera);
            var hud = canvasGo.AddComponent<HudView>();

            var safe = UiBuilder.Stretch(UiBuilder.Rect("Safe Area", canvasGo.transform));
            safe.gameObject.AddComponent<SafeAreaPanel>();

            BuildTopBar(safe, out var levelName, out var steps, out var pause);
            BuildGauge(safe);
            BuildBottomBar(safe, out var undo, out var wait, out var reset, out var hint);
            var boardArea = UiBuilder.Stretch(UiBuilder.Rect("Board Area", safe), 0, 280, 0, 340);
            var toast = UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Toast", safe), false, 290, 70),
                "", 40, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.6f));

            var autoPlay = BuildAutoPlayLayer(canvasGo.transform, out var autoStop);
            var win = BuildWinPanel(canvasGo.transform, out var winDetails, out var winStars, out var starImages,
                out var winUndo, out var winRestart, out var winNext, out var winMap);
            var pausePanel = BuildPausePanel(canvasGo.transform, out var resume, out var pauseSettings, out var pauseMap);
            BuildSettingsPanel(canvasGo);

            Wire(hud, ("levelName", levelName), ("stepsText", steps), ("pauseButton", pause),
                ("undoButton", undo), ("waitButton", wait), ("resetButton", reset), ("hintButton", hint),
                ("hintLabel", hint.GetComponentInChildren<TMP_Text>()),
                ("boardArea", boardArea), ("toastText", toast),
                ("winPanel", win), ("winDetails", winDetails), ("winStars", winStars),
                ("winUndoButton", winUndo), ("winRestartButton", winRestart),
                ("winNextButton", winNext), ("winMapButton", winMap),
                ("pausePanel", pausePanel), ("resumeButton", resume),
                ("pauseSettingsButton", pauseSettings), ("pauseMapButton", pauseMap),
                ("autoPlayLayer", autoPlay), ("autoPlayStopButton", autoStop));
            WireArray(hud, "winStarImages", starImages);
            // Panels start hidden in the scene too, so the board is visible while editing.
            win.SetActive(false);
            pausePanel.SetActive(false);
            autoPlay.SetActive(false);
            return hud;
        }

        static void BuildTopBar(RectTransform safe, out TMP_Text levelName, out TMP_Text steps, out Button pause)
        {
            var bar = UiBuilder.Strip(UiBuilder.Rect("Top Bar", safe), true, 0, 150);
            UiBuilder.Image(bar, Bar);
            levelName = UiBuilder.Text(UiBuilder.Stretch(UiBuilder.Rect("Level Name", bar), 40, 0, 560, 0),
                "Tên màn", 54, TextAlignmentOptions.Left);
            steps = UiBuilder.Text(UiBuilder.Stretch(UiBuilder.Rect("Steps", bar), 520, 0, 170, 0),
                "Nhịp 0 / par 0", 44, TextAlignmentOptions.Right, new Color(0.8f, 0.9f, 1f));
            pause = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Pause Button", bar), 1f, 0.5f,
                new Vector2(120, 120), new Vector2(-85, 0)), ButtonColor, "II", 52);
        }

        static void BuildGauge(RectTransform safe)
        {
            var strip = UiBuilder.Strip(UiBuilder.Rect("Tide Gauge", safe), true, 150, 190);
            UiBuilder.Image(strip, new Color(0.05f, 0.12f, 0.18f, 0.9f));
            var gauge = strip.gameObject.AddComponent<TideGaugeView>();
            var caption = UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Caption", strip), true, 6, 44),
                "Thủy triều", 34, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f));

            int count = Core.TideForecast.PreviewBeats + 1;
            var backgrounds = new Image[count];
            var fills = new Image[count];
            var labels = new TMP_Text[count];
            for (int i = 0; i < count; i++) BuildGaugeCell(strip, i, count, out backgrounds[i], out fills[i], out labels[i]);

            // Locked-zone strips are created at runtime under the gauge, one per zone (§11).
            var zoneStrips = UiBuilder.Rect("Zone Strips", strip);
            zoneStrips.anchorMin = new Vector2(0f, 0f);
            zoneStrips.anchorMax = new Vector2(1f, 0f);
            zoneStrips.pivot = new Vector2(0.5f, 1f);
            zoneStrips.anchoredPosition = new Vector2(0f, -4f);
            zoneStrips.sizeDelta = Vector2.zero;

            Wire(gauge, ("caption", caption), ("zoneStripRoot", zoneStrips));
            WireArray(gauge, "cellBackgrounds", backgrounds);
            WireArray(gauge, "cellFills", fills);
            WireArray(gauge, "cellLabels", labels);
        }

        static void BuildGaugeCell(RectTransform strip, int index, int count, out Image background, out Image fill, out TMP_Text label)
        {
            var cell = UiBuilder.Rect($"Beat {index}", strip);
            cell.anchorMin = new Vector2(index / (float)count, 0f);
            cell.anchorMax = new Vector2((index + 1) / (float)count, 1f);
            cell.offsetMin = new Vector2(8, 12);
            cell.offsetMax = new Vector2(-8, -54);
            background = UiBuilder.Image(cell, new Color(0.12f, 0.2f, 0.28f), rounded: true, raycast: false);

            var fillRect = UiBuilder.Stretch(UiBuilder.Rect("Water", cell), 10, 34, 10, 8);
            fill = UiBuilder.Image(fillRect, new Color(0.18f, 0.52f, 0.85f), raycast: false);
            fill.sprite = UiBuilder.Square; // Filled images need a sprite to clip
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;

            label = UiBuilder.Text(UiBuilder.Stretch(UiBuilder.Rect("Level", cell), 0, 30, 0, 0), "0", 40);
            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Beat", cell), false, 0, 32),
                index == 0 ? "giờ" : $"+{index}", 26, TextAlignmentOptions.Center, new Color(0.8f, 0.85f, 0.9f));
        }

        static void BuildBottomBar(RectTransform safe, out HoldButton undo, out Button wait, out HoldButton reset, out Button hint)
        {
            var bar = UiBuilder.Strip(UiBuilder.Rect("Bottom Bar", safe), false, 0, 280);
            UiBuilder.Image(bar, Bar);

            undo = BuildHoldButton(bar, "Undo Button", "Hoàn tác", 0.12f, HoldButton.HoldMode.Repeat);
            wait = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Wait Button", bar), 0.5f, 0.5f, new Vector2(270, 230)),
                WaitColor, "Chờ", 64);
            reset = BuildHoldButton(bar, "Reset Button", "Chơi lại", 0.74f, HoldButton.HoldMode.Confirm);
            hint = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Hint Button", bar), 0.915f, 0.5f, new Vector2(140, 180)),
                ButtonColor, "Gợi ý", 30);
        }

        static HoldButton BuildHoldButton(RectTransform bar, string name, string label, float anchorX, HoldButton.HoldMode mode)
        {
            var rect = UiBuilder.Box(UiBuilder.Rect(name, bar), anchorX, 0.5f, new Vector2(190, 180));
            UiBuilder.Image(rect, ButtonColor, rounded: true);
            UiBuilder.Label(rect, "Label", label, 36);
            var button = rect.gameObject.AddComponent<HoldButton>();
            Image ring = null;
            if (mode == HoldButton.HoldMode.Confirm)
            {
                var ringRect = UiBuilder.Box(UiBuilder.Rect("Progress Ring", rect), 0.5f, 0.5f, new Vector2(170, 170));
                ring = UiBuilder.Image(ringRect, new Color(1f, 0.84f, 0.3f, 0.6f), raycast: false);
                ring.sprite = UiBuilder.Ring;
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillAmount = 0f;
            }
            Wire(button, ("mode", (int)mode), ("progressRing", ring));
            return button;
        }

        /// <summary>Hint tier 3: a see-through layer over everything; any tap on it stops the auto-play.</summary>
        static GameObject BuildAutoPlayLayer(Transform canvas, out Button stop)
        {
            var layer = UiBuilder.Stretch(UiBuilder.Rect("Auto-Play Layer", canvas));
            var image = UiBuilder.Image(layer, new Color(0f, 0f, 0f, 0.01f));
            stop = layer.gameObject.AddComponent<Button>();
            stop.targetGraphic = image;
            var banner = UiBuilder.Strip(UiBuilder.Rect("Banner", layer), false, 330, 90);
            UiBuilder.Image(banner, new Color(0.85f, 0.62f, 0.12f, 0.95f), raycast: false);
            UiBuilder.Label(banner, "Label", "Đang tự chơi: chạm bất kỳ đâu để dừng", 40, TextAlignmentOptions.Center,
                new Color(0.08f, 0.08f, 0.1f));
            return layer.gameObject;
        }

        static GameObject BuildWinPanel(Transform canvas, out TMP_Text details, out TMP_Text stars, out Image[] starImages,
            out Button undo, out Button restart, out Button next, out Button map)
        {
            var panel = UiBuilder.Stretch(UiBuilder.Rect("Win Panel", canvas));
            UiBuilder.Image(panel, Dim);
            var box = UiBuilder.Box(UiBuilder.Rect("Box", panel), 0.5f, 0.5f, new Vector2(900, 860));
            UiBuilder.Image(box, PanelColor, rounded: true);
            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Title", box), true, 40, 100), "Hoàn thành!", 76);

            starImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var star = UiBuilder.Box(UiBuilder.Rect($"Star {i + 1}", box), 0.5f, 1f, new Vector2(130, 130),
                    new Vector2((i - 1) * 150f, -230f));
                starImages[i] = UiBuilder.Image(star, Color.white, raycast: false);
                starImages[i].sprite = UiBuilder.Star;
            }
            details = UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Details", box), true, 320, 64), "", 42);
            stars = UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Par Note", box), true, 386, 56), "", 36,
                TextAlignmentOptions.Center, new Color(1f, 0.84f, 0.3f));

            undo = PanelButton(box, "Undo", 0.27f, 230, ButtonColor, "Hoàn tác");
            restart = PanelButton(box, "Restart", 0.73f, 230, ButtonColor, "Chơi lại");
            map = PanelButton(box, "Map", 0.27f, 90, ButtonColor, "Bản đồ");
            next = PanelButton(box, "Next", 0.73f, 90, WaitColor, "Màn tiếp");
            return panel.gameObject;
        }

        static Button PanelButton(RectTransform box, string name, float anchorX, float y, Color color, string label) =>
            UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect(name, box), anchorX, 0f, new Vector2(360, 120), new Vector2(0, y)),
                color, label, 42);

        static GameObject BuildPausePanel(Transform canvas, out Button resume, out Button settings, out Button map)
        {
            var panel = UiBuilder.Stretch(UiBuilder.Rect("Pause Panel", canvas));
            UiBuilder.Image(panel, Dim);
            var box = UiBuilder.Box(UiBuilder.Rect("Box", panel), 0.5f, 0.5f, new Vector2(800, 720));
            UiBuilder.Image(box, PanelColor, rounded: true);
            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Title", box), true, 50, 100), "Tạm dừng", 76);
            resume = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Resume", box), 0.5f, 1f, new Vector2(460, 130), new Vector2(0, -250)),
                WaitColor, "Tiếp tục", 48);
            settings = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Settings", box), 0.5f, 1f, new Vector2(460, 120), new Vector2(0, -410)),
                ButtonColor, "Cài đặt", 44);
            map = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Map", box), 0.5f, 1f, new Vector2(460, 120), new Vector2(0, -560)),
                ButtonColor, "Về bản đồ", 44);
            return panel.gameObject;
        }

        /// <summary>Settings screen (sound, music, haptics). SettingsView sits on the always-active canvas.</summary>
        internal static SettingsView BuildSettingsPanel(GameObject canvas)
        {
            var view = canvas.AddComponent<SettingsView>();
            var panel = UiBuilder.Stretch(UiBuilder.Rect("Settings Panel", canvas.transform));
            UiBuilder.Image(panel, Dim);
            var box = UiBuilder.Box(UiBuilder.Rect("Box", panel), 0.5f, 0.5f, new Vector2(860, 780));
            UiBuilder.Image(box, PanelColor, rounded: true);
            UiBuilder.Text(UiBuilder.Strip(UiBuilder.Rect("Title", box), true, 50, 100), "Cài đặt", 72);

            var sound = SettingsRow(box, "Âm thanh", -230f);
            var music = SettingsRow(box, "Nhạc", -380f);
            var haptics = SettingsRow(box, "Rung", -530f);
            var close = UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Close", box), 0.5f, 0f, new Vector2(420, 120), new Vector2(0, 100)),
                WaitColor, "Xong", 46);

            Wire(view, ("panel", panel.gameObject), ("soundButton", sound), ("musicButton", music),
                ("hapticsButton", haptics), ("closeButton", close));
            panel.gameObject.SetActive(false);
            return view;
        }

        static Button SettingsRow(RectTransform box, string label, float y)
        {
            var row = UiBuilder.Box(UiBuilder.Rect($"{label} Row", box), 0.5f, 1f, new Vector2(740, 120), new Vector2(0, y));
            UiBuilder.Text(UiBuilder.Stretch(UiBuilder.Rect("Label", row), 0, 0, 300, 0), label, 48, TextAlignmentOptions.Left);
            return UiBuilder.Button(UiBuilder.Box(UiBuilder.Rect("Switch", row), 1f, 0.5f, new Vector2(240, 110), new Vector2(-120, 0)),
                ButtonColor, "Bật", 44);
        }

        // ---- serialized field wiring ----

        internal static void Wire(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var property = so.FindProperty(field);
                if (property == null) throw new System.ArgumentException($"{target.GetType().Name} has no field '{field}'");
                if (value is int i) property.intValue = i;
                else property.objectReferenceValue = value as Object;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void WireArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
