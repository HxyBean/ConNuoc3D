using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ConNuoc.Core;
using ConNuoc.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// Tools > Con Nuoc > Level Checker: lists every level file, parses it, runs the Solver and shows par,
    /// the shortest solution and any problem (parse error with line, oversize grid, unsolvable, par
    /// missing or different from the Solver). Rechecks by itself when files change.
    /// </summary>
    public sealed class LevelCheckerWindow : EditorWindow
    {
        sealed class Entry
        {
            public string Path;
            public string Id;
            public bool Bonus;
            public LevelReport Report;
        }

        static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f);
        static readonly Color WarningColor = new Color(1f, 0.8f, 0.3f);
        static readonly Color OkColor = new Color(0.5f, 0.9f, 0.5f);

        readonly List<Entry> entries = new List<Entry>();
        Vector2 scroll;
        bool dirty = true;

        [MenuItem("Tools/Con Nuoc/Level Checker")]
        public static void Open() => GetWindow<LevelCheckerWindow>("Level Checker").Show();

        void OnEnable() => EditorApplication.projectChanged += MarkDirty;
        void OnDisable() => EditorApplication.projectChanged -= MarkDirty;
        void MarkDirty() { dirty = true; Repaint(); }

        void OnGUI()
        {
            if (dirty) CheckAll();
            DrawToolbar();
            DrawSummary();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var entry in entries) DrawEntry(entry);
            EditorGUILayout.EndScrollView();
        }

        // ---- checking ----

        void CheckAll()
        {
            dirty = false;
            entries.Clear();
            AddFolder(LevelDatabaseTools.LevelsFolder, bonus: false);
            AddFolder(LevelDatabaseTools.BonusFolder, bonus: true);
        }

        void AddFolder(string folder, bool bonus)
        {
            foreach (var asset in LevelDatabaseTools.LevelFiles(folder))
            {
                string path = AssetDatabase.GetAssetPath(asset);
                entries.Add(new Entry
                {
                    Path = path,
                    Id = asset.name,
                    Bonus = bonus,
                    Report = LevelChecker.Check(asset.text, asset.name),
                });
            }
        }

        // ---- drawing ----

        void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("Kiểm tra lại", EditorStyles.toolbarButton)) dirty = true;
            if (GUILayout.Button("Làm mới danh sách màn", EditorStyles.toolbarButton)) LevelDatabaseTools.RefreshMenu();
            if (GUILayout.Button("Tạo màn mới", EditorStyles.toolbarButton)) CreateLevel();
            GUILayout.FlexibleSpace();
            bool unlock = GUILayout.Toggle(PlaytestOptions.UnlockAllLevels, "Mở khóa mọi màn (playtest)", EditorStyles.toolbarButton);
            if (unlock != PlaytestOptions.UnlockAllLevels) PlaytestOptions.UnlockAllLevels = unlock;
            EditorGUILayout.EndHorizontal();
        }

        void DrawSummary()
        {
            int errors = entries.Count(e => e.Report.HasErrors);
            int warnings = entries.Count(e => !e.Report.HasErrors && e.Report.HasWarnings);
            string text = $"{entries.Count(e => !e.Bonus)} màn, {entries.Count(e => e.Bonus)} màn bonus  ·  {errors} lỗi  ·  {warnings} cảnh báo";
            EditorGUILayout.HelpBox(text, errors > 0 ? MessageType.Error : warnings > 0 ? MessageType.Warning : MessageType.Info);
        }

        void DrawEntry(Entry entry)
        {
            var report = entry.Report;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            DrawStatus(report);
            string title = report.Parsed ? $"{entry.Id}  —  {report.Level.Name}" : entry.Id;
            EditorGUILayout.LabelField(entry.Bonus ? $"[Bonus] {title}" : title, EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();

            if (report.Parsed) DrawFacts(report);
            foreach (var issue in report.Issues) DrawIssue(issue);
            DrawButtons(entry);

            EditorGUILayout.EndVertical();
        }

        static void DrawStatus(LevelReport report)
        {
            var old = GUI.color;
            GUI.color = report.HasErrors ? ErrorColor : report.HasWarnings ? WarningColor : OkColor;
            GUILayout.Label(report.HasErrors ? "LỖI" : report.HasWarnings ? "CHÚ Ý" : "OK", EditorStyles.miniButton, GUILayout.Width(52));
            GUI.color = old;
        }

        static void DrawFacts(LevelReport report)
        {
            var level = report.Level;
            string par = report.DeclaredPar > 0 ? report.DeclaredPar.ToString() : "chưa ghi";
            string solver = report.Solved ? report.SolverPar.ToString() : "—";
            EditorGUILayout.LabelField(
                $"Lưới {level.Width}×{level.Height}  ·  pha {level.StartPhase}  ·  par trong file: {par}  ·  par Solver: {solver}  ·  " +
                $"{level.Rafts.Count} bè, {level.Gates.Count} cần gạt, {level.Zones.Count} vùng, {level.Pearls.Count} ngọc",
                EditorStyles.wordWrappedMiniLabel);
            if (report.Solved)
                EditorGUILayout.SelectableLabel($"Lời giải: {report.SolutionText}   ({report.Result.StatesExplored} trạng thái)",
                    EditorStyles.miniLabel, GUILayout.Height(16));
        }

        static void DrawIssue(LevelIssue issue)
        {
            var old = GUI.color;
            GUI.color = issue.Severity == IssueSeverity.Error ? ErrorColor : WarningColor;
            EditorGUILayout.LabelField("• " + issue, EditorStyles.wordWrappedLabel);
            GUI.color = old;
        }

        void DrawButtons(Entry entry)
        {
            var report = entry.Report;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Mở file", GUILayout.Width(90))) OpenFile(entry, report.Issues.FirstOrDefault().Line);
            using (new EditorGUI.DisabledScope(!report.Parsed || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Chơi thử", GUILayout.Width(90))) PlayLevel(entry);
            if (report.Solved && report.DeclaredPar != report.SolverPar &&
                GUILayout.Button($"Ghi par: {report.SolverPar}", GUILayout.Width(110))) WritePar(entry, report.SolverPar);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        // ---- actions ----

        static void OpenFile(Entry entry, int line)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(entry.Path);
            if (line > 0) AssetDatabase.OpenAsset(asset, line);
            else AssetDatabase.OpenAsset(asset);
        }

        static void PlayLevel(Entry entry)
        {
            LevelDatabaseTools.Refresh();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PlaytestOptions.RequestStartLevel(entry.Id);
            EditorSceneManager.OpenScene(PlayScenePath);
            EditorApplication.EnterPlaymode();
        }

        void WritePar(Entry entry, int par)
        {
            string text = File.ReadAllText(entry.Path);
            File.WriteAllText(entry.Path, LevelText.WithPar(text, par), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(entry.Path);
            dirty = true;
        }

        void CreateLevel()
        {
            string path = NextLevelPath();
            File.WriteAllText(path, NewLevelTemplate, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path);
            LevelDatabaseTools.Refresh();
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Selection.activeObject = asset;
            AssetDatabase.OpenAsset(asset);
            dirty = true;
        }

        /// <summary>3D remake: the Play scene is built by hand, so its path is a constant (was PlaySceneBuilder.ScenePath).</summary>
        public const string PlayScenePath = "Assets/Scenes/Play.unity";

        /// <summary>Next free "N.txt" after the highest number used so far (level files are named 1.txt … 12.txt, NOTES.md).</summary>
        static string NextLevelPath()
        {
            int highest = 0;
            foreach (var asset in LevelDatabaseTools.LevelFiles(LevelDatabaseTools.LevelsFolder))
            {
                var match = Regex.Match(asset.name, @"^(\d+)");
                if (match.Success) highest = Mathf.Max(highest, int.Parse(match.Groups[1].Value));
            }
            string path;
            int number = highest + 1;
            do path = $"{LevelDatabaseTools.LevelsFolder}/{number++}.txt";
            while (File.Exists(path));
            return path;
        }

        const string NewLevelTemplate =
            "name: Màn mới\n" +
            "phase: 0 up\n" +
            "grid:\n" +
            "# # # # # # #\n" +
            "# S 4 2 4 H #\n" +
            "# # # # # # #\n" +
            "objects:\n";
    }
}
