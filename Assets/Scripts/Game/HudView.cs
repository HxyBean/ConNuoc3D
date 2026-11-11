using System;
using ConNuoc.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ConNuoc.Game
{
    /// <summary>
    /// Portrait HUD (§11): top bar (name, beats / par, pause), bottom thumb bar (Undo, Wait, Reset,
    /// Hint), toast line, win / pause panels and the auto-play "tap to stop" layer. Raises events; never
    /// touches game rules.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] TMP_Text levelName;
        [SerializeField] TMP_Text stepsText;
        [SerializeField] Button pauseButton;

        [Header("Bottom bar")]
        [SerializeField] HoldButton undoButton;
        [SerializeField] Button waitButton;
        [SerializeField] HoldButton resetButton;
        [SerializeField] Button hintButton;
        [SerializeField] TMP_Text hintLabel;
        [SerializeField] Color hintLockedColor = new Color(0.16f, 0.22f, 0.28f);
        [SerializeField] Color hintReadyColor = new Color(0.85f, 0.62f, 0.12f);

        [Header("Board")]
        [SerializeField] RectTransform boardArea;
        [SerializeField] TMP_Text toastText;

        [Header("Win panel")]
        [SerializeField] GameObject winPanel;
        [SerializeField] TMP_Text winDetails;
        [SerializeField] TMP_Text winStars;
        [SerializeField] Image[] winStarImages = new Image[3];
        [SerializeField] Button winUndoButton;
        [SerializeField] Button winRestartButton;
        [SerializeField] Button winNextButton;
        [SerializeField] Button winMapButton;
        [SerializeField] Color starOnColor = new Color(1f, 0.82f, 0.25f);
        [SerializeField] Color starOffColor = new Color(0.3f, 0.36f, 0.42f);

        [Header("Pause panel")]
        [SerializeField] GameObject pausePanel;
        [SerializeField] Button resumeButton;
        [SerializeField] Button pauseSettingsButton;
        [SerializeField] Button pauseMapButton;

        [Header("Auto-play (hint tier 3)")]
        [SerializeField] GameObject autoPlayLayer;
        [SerializeField] Button autoPlayStopButton;

        public event Action<GameAction> ActionRequested;
        public event Action PauseRequested;
        public event Action ResumeRequested;
        public event Action NextLevelRequested;
        public event Action MapRequested;
        public event Action SettingsRequested;
        public event Action AutoPlayStopRequested;

        float toastHideAt;
        float boardAreaTop = float.NaN;

        public RectTransform BoardArea => boardArea;
        public bool IsBusy => undoButton.IsHeld || resetButton.IsHeld;
        public bool IsWinShown => winPanel.activeSelf;

        void Awake()
        {
            undoButton.Fired += () => Request(GameAction.Undo);
            resetButton.Fired += () => Request(GameAction.Reset);
            resetButton.ShortTapped += () => ShowToast("Giữ nút để chơi lại");
            waitButton.onClick.AddListener(() => Request(GameAction.Wait));
            hintButton.onClick.AddListener(() => Request(GameAction.Hint));
            pauseButton.onClick.AddListener(() => PauseRequested?.Invoke());
            resumeButton.onClick.AddListener(() => ResumeRequested?.Invoke());
            pauseSettingsButton.onClick.AddListener(() => SettingsRequested?.Invoke());
            pauseMapButton.onClick.AddListener(() => MapRequested?.Invoke());
            winUndoButton.onClick.AddListener(() => Request(GameAction.Undo));
            winRestartButton.onClick.AddListener(() => Request(GameAction.Reset));
            winNextButton.onClick.AddListener(() => NextLevelRequested?.Invoke());
            winMapButton.onClick.AddListener(() => MapRequested?.Invoke());
            autoPlayStopButton.onClick.AddListener(() => AutoPlayStopRequested?.Invoke());
            winPanel.SetActive(false);
            pausePanel.SetActive(false);
            autoPlayLayer.SetActive(false);
            toastText.text = string.Empty;
        }

        public void SetLevelName(string name) => levelName.text = name;

        /// <summary>Makes room under the tide gauge for one strip per zone, so the board never jumps when a zone locks.</summary>
        public void ReserveZoneStrips(int zoneCount)
        {
            if (float.IsNaN(boardAreaTop)) boardAreaTop = boardArea.offsetMax.y;
            boardArea.offsetMax = new Vector2(boardArea.offsetMax.x, boardAreaTop - zoneCount * TideGaugeView.ZoneStripHeight);
        }

        public void SetSteps(int steps, int par) => stepsText.text = $"Nhịp {steps} / par {par}";

        /// <summary>Dim until hints open; then gold, showing the tier already opened.</summary>
        public void SetHintState(bool available, int tier)
        {
            ((Image)hintButton.targetGraphic).color = available ? hintReadyColor : hintLockedColor;
            hintLabel.text = tier > 0 ? $"Gợi ý {tier}/3" : "Gợi ý";
        }

        public void ShowToast(string message, float seconds = 1.6f)
        {
            toastText.text = message;
            toastHideAt = Time.unscaledTime + seconds;
        }

        public void ShowWin(int steps, int par, bool hasNextLevel)
        {
            int stars = StarRating.For(steps, par);
            winDetails.text = $"Tới hải đăng sau {steps} nhịp (par {par})";
            winStars.text = stars == 3 ? "Bằng par!" : stars == 2 ? $"Còn {steps - par} nhịp nữa là bằng par" : $"Par là {par} nhịp";
            for (int i = 0; i < winStarImages.Length; i++) winStarImages[i].color = i < stars ? starOnColor : starOffColor;
            winNextButton.gameObject.SetActive(hasNextLevel);
            winPanel.SetActive(true);
        }

        public void HideWin() => winPanel.SetActive(false);

        public void ShowPause(bool visible) => pausePanel.SetActive(visible);

        public void ShowAutoPlay(bool visible) => autoPlayLayer.SetActive(visible);

        void Update()
        {
            if (toastText.text.Length > 0 && Time.unscaledTime >= toastHideAt) toastText.text = string.Empty;
        }

        void Request(GameAction action) => ActionRequested?.Invoke(action);
    }
}
