using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// The level list, as TextAssets so it works on Android (no File IO / StreamingAssets, §12).
    /// Regular levels come first, then bonus levels (opened by pearls, §8). The id is the file name.
    /// </summary>
    [CreateAssetMenu(menuName = "Con Nuoc/Level Database", fileName = "LevelDatabase")]
    public sealed class LevelDatabase : ScriptableObject
    {
        [SerializeField] List<TextAsset> levels = new List<TextAsset>();
        [SerializeField] List<TextAsset> bonusLevels = new List<TextAsset>();

        public int Count => levels.Count + bonusLevels.Count;
        public int RegularCount => levels.Count;

        public bool IsBonus(int index) => index >= levels.Count;

        public string IdAt(int index) => At(index).name;

        public int IndexOf(string id)
        {
            for (int i = 0; i < Count; i++)
                if (At(i) != null && At(i).name == id) return i;
            return -1;
        }

        public LevelData Load(int index) => LevelParser.Parse(At(index).text, At(index).name);

        /// <summary>Regular levels open one after another; bonus levels open at 10 pearls (owner decision, §8).</summary>
        public bool IsUnlocked(int index, ProgressData progress)
        {
            if (IsBonus(index)) return progress.TotalPearls >= ProgressData.PearlsForBonus;
            return index == 0 || progress.IsCleared(IdAt(index - 1));
        }

        /// <summary>The level after <paramref name="index"/>, or -1 at the end of its list.</summary>
        public int NextIndex(int index)
        {
            int next = index + 1;
            if (!IsBonus(index) && next >= levels.Count) return -1;
            return next < Count ? next : -1;
        }

        public void SetLevels(IEnumerable<TextAsset> regular, IEnumerable<TextAsset> bonus)
        {
            levels.Clear();
            levels.AddRange(regular);
            bonusLevels.Clear();
            bonusLevels.AddRange(bonus);
        }

        TextAsset At(int index) => index < levels.Count ? levels[index] : bonusLevels[index - levels.Count];
    }

    /// <summary>Which level the Play scene should open (set by the level-select map).</summary>
    public static class LevelSelection
    {
        public const int None = -1;
        public static int SelectedIndex = None;
    }
}
