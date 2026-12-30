using System;
using System.Collections.Generic;
using System.IO;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    [Serializable]
    public sealed class LevelProgress
    {
        public string id;
        public bool cleared;
        public int bestStars;
        public int bestSteps;

        /// <summary>Indices (into LevelData.Pearls) of pearls brought home in a winning run.</summary>
        public List<int> pearls = new List<int>();
    }

    [Serializable]
    public sealed class SettingsData
    {
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
    }

    /// <summary>Everything saved between sessions (§10): cleared levels, stars, pearls, settings.</summary>
    [Serializable]
    public sealed class ProgressData
    {
        public const int CurrentVersion = 1;
        public const int PearlsForBonus = 10;

        public int version = CurrentVersion;
        public List<LevelProgress> levels = new List<LevelProgress>();
        public SettingsData settings = new SettingsData();

        public LevelProgress Find(string id) => levels.Find(l => l.id == id);

        public bool IsCleared(string id) => Find(id)?.cleared ?? false;
        public int StarsFor(string id) => Find(id)?.bestStars ?? 0;

        public int TotalPearls
        {
            get
            {
                int total = 0;
                foreach (var level in levels) total += level.pearls.Count;
                return total;
            }
        }

        /// <summary>
        /// A win keeps the best stars and steps, and adds the pearls carried in this run (pearls only count
        /// once the level is won — owner decision).
        /// </summary>
        public void RecordWin(string id, int steps, int par, IReadOnlyList<bool> pearlsCollected)
        {
            var level = Find(id);
            if (level == null)
            {
                level = new LevelProgress { id = id, bestSteps = int.MaxValue };
                levels.Add(level);
            }
            level.cleared = true;
            level.bestStars = Math.Max(level.bestStars, StarRating.For(steps, par));
            level.bestSteps = Math.Min(level.bestSteps <= 0 ? int.MaxValue : level.bestSteps, steps);
            for (int i = 0; i < pearlsCollected.Count; i++)
                if (pearlsCollected[i] && !level.pearls.Contains(i)) level.pearls.Add(i);
        }
    }

    /// <summary>
    /// Reads and writes <see cref="ProgressData"/> as JSON. Writes go to a temp file that then replaces the
    /// real one, so a kill mid-write never leaves a half-written file (§10). A missing or unreadable file
    /// gives fresh progress instead of an error.
    /// </summary>
    public static class ProgressStore
    {
        public const string FileName = "progress.json";

        public static ProgressData Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return new ProgressData();
                var data = JsonUtility.FromJson<ProgressData>(File.ReadAllText(path));
                return data ?? new ProgressData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ConNuoc] Could not read {path}, starting fresh: {e.Message}");
                return new ProgressData();
            }
        }

        public static void Save(ProgressData data, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(temp, path, null);
                    return;
                }
                catch (PlatformNotSupportedException)
                {
                    File.Delete(path);
                }
            }
            File.Move(temp, path);
        }
    }

    /// <summary>
    /// The one shared progress instance for all scenes, loaded lazily from Application.persistentDataPath.
    /// Tests point it at a temp folder with <see cref="UsePath"/>.
    /// </summary>
    public static class ProgressService
    {
        static string pathOverride;
        static ProgressData current;

        public static string Path => pathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, ProgressStore.FileName);

        public static ProgressData Current
        {
            get
            {
                if (current == null)
                {
                    current = ProgressStore.Load(Path);
                    ApplySettings();
                }
                return current;
            }
        }

        public static void Save() => ProgressStore.Save(Current, Path);

        /// <summary>Switch to another file (tests) and forget the loaded data.</summary>
        public static void UsePath(string path)
        {
            pathOverride = path;
            current = null;
        }

        /// <summary>Push the saved settings to the systems that use them.</summary>
        public static void ApplySettings()
        {
            var settings = Current.settings;
            Haptics.Enabled = settings.haptics;
            GameAudio.SoundEnabled = settings.sound;
            GameAudio.MusicEnabled = settings.music;
        }
    }

    /// <summary>
    /// Sound and music switches. There is no audio in the project yet; future SFX and music players must
    /// check these flags (and listen to <see cref="Changed"/>).
    /// </summary>
    public static class GameAudio
    {
        static bool sound = true;
        static bool music = true;

        public static event Action Changed;

        public static bool SoundEnabled
        {
            get => sound;
            set { sound = value; Changed?.Invoke(); }
        }

        public static bool MusicEnabled
        {
            get => music;
            set { music = value; Changed?.Invoke(); }
        }
    }
}
