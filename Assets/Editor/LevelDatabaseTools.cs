using System.IO;
using System.Linq;
using ConNuoc.Game;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.EditorTools
{
    /// <summary>
    /// Keeps Assets/Data/LevelDatabase.asset in step with the level files, without rebuilding any scene:
    /// regular levels are Assets/Levels/*.txt, bonus levels Assets/Levels/Bonus/*.txt, in natural file-name order.
    /// Runs by itself whenever a level file is added, removed, renamed or moved.
    /// </summary>
    public static class LevelDatabaseTools
    {
        public const string DatabasePath = "Assets/Data/LevelDatabase.asset";
        public const string LevelsFolder = "Assets/Levels";
        public const string BonusFolder = "Assets/Levels/Bonus";
        const string UnlockAllMenu = "Tools/Con Nuoc/Playtest: Unlock All Levels";

        [MenuItem("Tools/Con Nuoc/Refresh Level List")]
        public static void RefreshMenu()
        {
            var database = Refresh() ?? Create();
            Debug.Log($"[ConNuoc] Level list: {database.RegularCount} level(s), {database.Count - database.RegularCount} bonus.");
        }

        /// <summary>
        /// Creates the database asset when it is missing. The 2D project made it in PlaySceneBuilder;
        /// the 3D project builds its scenes by hand, so the menu creates it instead.
        /// </summary>
        static LevelDatabase Create()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<LevelDatabase>(), DatabasePath);
            return Refresh();
        }

        /// <summary>Re-reads the level folders into the database asset. Returns null if the asset does not exist yet.</summary>
        public static LevelDatabase Refresh()
        {
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
            if (database == null) return null;
            database.SetLevels(LevelFiles(LevelsFolder), LevelFiles(BonusFolder));
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssetIfDirty(database);
            return database;
        }

        /// <summary>The .txt files directly inside <paramref name="folder"/> (not its subfolders), by file name.</summary>
        public static TextAsset[] LevelFiles(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new TextAsset[0];
            return AssetDatabase.FindAssets("t:TextAsset", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".txt") && Path.GetDirectoryName(p).Replace(Path.DirectorySeparatorChar, '/') == folder)
                .OrderBy(p => SortKey(Path.GetFileNameWithoutExtension(p)), System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();
        }

        /// <summary>
        /// Natural order: numbers compare by value, so "4" comes before "10" (the owner renamed the level
        /// files to 1.txt, 4.txt … 12.txt on 2026-11-12; plain name order would give 1, 10, 11, 12, 4 …).
        /// </summary>
        public static string SortKey(string fileName) =>
            System.Text.RegularExpressions.Regex.Replace(fileName, @"\d+", m => m.Value.PadLeft(6, '0'));

        public static bool IsLevelFile(string path) =>
            path.EndsWith(".txt") && path.Replace('\\', '/').StartsWith(LevelsFolder + "/");

        // ---- playtest switch ----

        [MenuItem(UnlockAllMenu)]
        static void ToggleUnlockAll() => PlaytestOptions.UnlockAllLevels = !PlaytestOptions.UnlockAllLevels;

        [MenuItem(UnlockAllMenu, true)]
        static bool ToggleUnlockAllValidate()
        {
            Menu.SetChecked(UnlockAllMenu, PlaytestOptions.UnlockAllLevels);
            return true;
        }
    }

    /// <summary>Refreshes the level list after level files change on disk.</summary>
    sealed class LevelFileWatcher : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool changed = imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(LevelDatabaseTools.IsLevelFile);
            if (changed) EditorApplication.delayCall += () => LevelDatabaseTools.Refresh();
        }
    }
}
