using System.Collections.Generic;
using ConNuoc.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ConNuoc.Game
{
    /// <summary>
    /// Vertical scrolling map of islands, one per level, from the bottom up, sized for portrait thumbs.
    /// Regular levels open one after another; bonus islands open at 10 pearls (owner decision, §8).
    /// Android Back goes back to the title Menu scene (§9: "ở menu: quay về màn trước"; 3D remake, NOTES.md).
    /// </summary>
    public sealed class LevelSelectView : MonoBehaviour
    {
        public const string PlayScene = "Play";
        public const float IslandSize = 260f;
        public const float Spacing = 430f;
        const float Padding = 220f;
        const float Swing = 230f;
        const float BonusGap = 180f;

        [SerializeField] LevelDatabase database;
        [SerializeField] ScrollRect scroll;
        [SerializeField] RectTransform content;
        [SerializeField] TMP_Text pearlsText;
        [SerializeField] TMP_Text toastText;
        [SerializeField] Button settingsButton;
        [SerializeField] SettingsView settings;
        [SerializeField] GameObject quitDialog;
        [SerializeField] Button quitYesButton;
        [SerializeField] Button quitNoButton;

        [Header("Look")]
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Sprite islandSprite;
        [SerializeField] Sprite starSprite;
        [SerializeField] Sprite dotSprite;
        [SerializeField] Color openColor = new Color(0.86f, 0.74f, 0.47f);
        [SerializeField] Color clearedColor = new Color(0.50f, 0.74f, 0.36f);
        [SerializeField] Color lockedColor = new Color(0.33f, 0.38f, 0.44f);
        [SerializeField] Color bonusColor = new Color(0.62f, 0.45f, 0.86f);
        [SerializeField] Color starOnColor = new Color(1f, 0.82f, 0.25f);
        [SerializeField] Color starOffColor = new Color(0.22f, 0.28f, 0.34f);

        readonly List<RectTransform> islands = new List<RectTransform>();
        float toastHideAt;

        public IReadOnlyList<RectTransform> Islands => islands;

        void Start()
        {
            ProgressService.ApplySettings();
            settingsButton.onClick.AddListener(settings.Open);
            quitYesButton.onClick.AddListener(Application.Quit);
            quitNoButton.onClick.AddListener(() => quitDialog.SetActive(false));
            quitDialog.SetActive(false);
            toastText.text = string.Empty;
            Build();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();
            if (toastText.text.Length > 0 && Time.unscaledTime >= toastHideAt) toastText.text = string.Empty;
        }

        public void Build()
        {
            foreach (Transform child in content) Destroy(child.gameObject);
            islands.Clear();
            var progress = ProgressService.Current;
            pearlsText.text = $"Ngọc: {progress.TotalPearls}/{ProgressData.PearlsForBonus}";
            if (PlaytestOptions.UnlockAllLevels) pearlsText.text += "  (playtest: mở hết)";

            content.sizeDelta = new Vector2(0f, ContentHeight());
            for (int i = 0; i < database.Count; i++)
            {
                if (i > 0) AddPathDots(PositionOf(i - 1), PositionOf(i));
                islands.Add(AddIsland(i, progress));
            }
            if (database.Count > database.RegularCount) AddBonusHeader();
            ScrollTo(LastOpenIndex(progress));
        }

        void OnBack()
        {
            if (settings.IsOpen) settings.Close();
            else if (quitDialog.activeSelf) quitDialog.SetActive(false);
            else if (BackButton.Resolve(AppScreen.Map) == BackResult.GoBack) SceneManager.LoadScene(MenuView.MenuScene);
        }

        // ---- layout ----

        float ContentHeight()
        {
            float bonus = database.Count > database.RegularCount ? BonusGap : 0f;
            return 2f * Padding + Mathf.Max(0, database.Count - 1) * Spacing + bonus;
        }

        /// <summary>Island centre in content space: bottom-up, swinging left and right like a path.</summary>
        Vector2 PositionOf(int index)
        {
            float bonusOffset = database.IsBonus(index) ? BonusGap : 0f;
            return new Vector2(Mathf.Sin(index * 1.15f) * Swing, Padding + index * Spacing + bonusOffset);
        }

        // The editor's playtest switch opens everything; the database keeps the real rules.
        bool IsOpen(int index, ProgressData progress) =>
            PlaytestOptions.UnlockAllLevels || database.IsUnlocked(index, progress);

        int LastOpenIndex(ProgressData progress)
        {
            int last = 0;
            for (int i = 0; i < database.RegularCount; i++)
                if (IsOpen(i, progress)) last = i;
            return last;
        }

        void ScrollTo(int index)
        {
            Canvas.ForceUpdateCanvases();
            float viewport = scroll.viewport.rect.height;
            float range = content.sizeDelta.y - viewport;
            scroll.verticalNormalizedPosition = range <= 0f ? 0f : Mathf.Clamp01((PositionOf(index).y - viewport / 2f) / range);
        }

        // ---- islands ----

        RectTransform AddIsland(int index, ProgressData progress)
        {
            string id = database.IdAt(index);
            bool open = IsOpen(index, progress);
            bool bonus = database.IsBonus(index);
            int stars = progress.StarsFor(id);

            var island = NewRect($"Island {index + 1}", content, PositionOf(index), new Vector2(IslandSize, IslandSize));
            var image = island.gameObject.AddComponent<Image>();
            image.sprite = islandSprite;
            image.color = !open ? lockedColor : bonus ? bonusColor : stars > 0 ? clearedColor : openColor;
            var button = island.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            int captured = index;
            button.onClick.AddListener(() => OnIslandTapped(captured, open));

            AddLabel(island, "Number", bonus ? $"B{index - database.RegularCount + 1}" : (index + 1).ToString(), 96, Vector2.zero, new Vector2(IslandSize, 120));
            AddLabel(island, "Name", LevelName(index), 36, new Vector2(0f, -IslandSize / 2f - 34f), new Vector2(520, 50));
            if (!open) AddLabel(island, "Lock", bonus ? $"Cần {ProgressData.PearlsForBonus} ngọc" : "Khóa", 32,
                new Vector2(0f, -70f), new Vector2(IslandSize, 44));
            else AddStars(island, stars);
            return island;
        }

        string LevelName(int index)
        {
            try { return database.Load(index).Name; }
            catch (Core.LevelParseException) { return database.IdAt(index); }
        }

        void AddStars(RectTransform island, int stars)
        {
            for (int s = 0; s < 3; s++)
            {
                var star = NewRect($"Star {s + 1}", island, new Vector2((s - 1) * 62f, -78f), new Vector2(56, 56));
                var image = star.gameObject.AddComponent<Image>();
                image.sprite = starSprite;
                image.color = s < stars ? starOnColor : starOffColor;
                image.raycastTarget = false;
            }
        }

        // Dots only in the open water between the lower island's top and the upper island's name label.
        const float ClearAboveIsland = IslandSize / 2f + 30f;
        const float ClearBelowIsland = IslandSize / 2f + 80f;

        void AddPathDots(Vector2 from, Vector2 to)
        {
            float startY = from.y + ClearAboveIsland;
            float endY = to.y - ClearBelowIsland;
            if (endY <= startY) return;
            for (int d = 0; d < 3; d++)
            {
                float y = Mathf.Lerp(startY, endY, (d + 0.5f) / 3f);
                float t = (y - from.y) / (to.y - from.y);
                var dot = NewRect("Path dot", content, Vector2.Lerp(from, to, t), new Vector2(22, 22));
                var image = dot.gameObject.AddComponent<Image>();
                image.sprite = dotSprite;
                image.color = new Color(1f, 1f, 1f, 0.35f);
                image.raycastTarget = false;
            }
        }

        void AddBonusHeader()
        {
            float y = PositionOf(database.RegularCount).y - Spacing / 2f - BonusGap / 2f + 40f;
            AddLabel(content, "Bonus Header", $"Đảo bonus: mở khi có {ProgressData.PearlsForBonus} ngọc", 38,
                new Vector2(0f, y), new Vector2(900, 60));
        }

        void OnIslandTapped(int index, bool open)
        {
            if (!open)
            {
                ShowToast(database.IsBonus(index)
                    ? $"Cần {ProgressData.PearlsForBonus} ngọc để mở (đang có {ProgressService.Current.TotalPearls})"
                    : "Qua màn trước để mở đảo này");
                return;
            }
            LevelSelection.SelectedIndex = index;
            SceneManager.LoadScene(PlayScene);
        }

        void ShowToast(string message)
        {
            toastText.text = message;
            toastHideAt = Time.unscaledTime + 2f;
        }

        // ---- UI helpers ----

        /// <summary>Children of the scroll content sit on its bottom edge; everything else is centred on its parent.</summary>
        RectTransform NewRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            bool inContent = parent == content;
            rect.anchorMin = rect.anchorMax = inContent ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        void AddLabel(RectTransform parent, string name, string text, float size, Vector2 position, Vector2 box)
        {
            var label = NewRect(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }
}
