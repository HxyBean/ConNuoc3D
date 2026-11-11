#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ConNuoc.Game
{
    /// <summary>
    /// Editor-only playtest switches, stored in EditorPrefs (per machine, never in the build or the save file).
    /// In a player build every option is off.
    /// </summary>
    public static class PlaytestOptions
    {
        public const string UnlockAllKey = "ConNuoc.Playtest.UnlockAllLevels";
        public const string StartLevelKey = "ConNuoc.Playtest.StartLevelId";

        /// <summary>Open every island on the map, ignoring the clear-in-order and 10-pearl rules.</summary>
        public static bool UnlockAllLevels
        {
#if UNITY_EDITOR
            get => EditorPrefs.GetBool(UnlockAllKey, false);
            set => EditorPrefs.SetBool(UnlockAllKey, value);
#else
            get => false;
            set { }
#endif
        }

        /// <summary>Ask the next Play-mode start of the Play scene to open this level id (Level Checker "Chơi thử").</summary>
        public static void RequestStartLevel(string levelId)
        {
#if UNITY_EDITOR
            EditorPrefs.SetString(StartLevelKey, levelId);
#endif
        }

        /// <summary>Index of the requested level (then forgets the request), or -1.</summary>
        public static int ConsumeStartLevel(LevelDatabase database)
        {
#if UNITY_EDITOR
            string id = EditorPrefs.GetString(StartLevelKey, string.Empty);
            if (id.Length == 0) return -1;
            EditorPrefs.DeleteKey(StartLevelKey);
            return database.IndexOf(id);
#else
            return -1;
#endif
        }
    }
}
