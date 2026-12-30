using System;
using System.Linq;
using ConNuoc.Core;
using ConNuoc.Input;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ConNuoc.Game
{
    /// <summary>
    /// Glue between input, rules and views. Receives GameActions, paces them with a 1-slot queue
    /// during the 0.2 s turn animation, applies them through <see cref="LevelSession"/> (TideRules,
    /// undo, action log) and tells the views what to show. Holds no gameplay rules itself.
    /// </summary>
    public sealed class GameController : MonoBehaviour, IBoardPicker
    {
        public const float QuickPreviewSeconds = 1.5f;
        public const int AnimatingFrameRate = 60;
        public const int IdleFrameRate = 30;
        public const string MapScene = "LevelSelect";

        [SerializeField] LevelDatabase database;
        [SerializeField] int levelIndex;

        [Header("Scene")]
        [SerializeField] Camera worldCamera;
        [SerializeField] BoardView board;
        [SerializeField] WaterView water;
        [SerializeField] RaftView rafts;
        [SerializeField] PlayerView player;
        [SerializeField] TideGaugeView gauge;
        [SerializeField] HudView hud;
        [SerializeField] TouchInputRouter router;
        [SerializeField] HintDirector hints;
        [SerializeField] SettingsView settings;
        [Tooltip("Pause when the Editor window loses focus too (off: clicking another Editor window would pause play).")]
        [SerializeField] bool pauseOnFocusLossInEditor;

        readonly TurnQueue queue = new TurnQueue();
        float animationEndsAt;
        bool sweptPlaying;
        float quickPreviewEndsAt = -1f;
        string levelId;
        bool winRecorded;

        /// <summary>Raised after every action has been applied (outcome, previous and next state).</summary>
        public event Action<StepResult> TurnResolved;

        public LevelSession Session { get; private set; }
        public int Par { get; private set; }
        public bool IsPaused { get; private set; }

        /// <summary>No animation running and not paused: the auto-player may feed the next action.</summary>
        public bool IsIdle => !queue.IsAnimating && !IsPaused;

        GameState State => Session.State;

        // ---- IBoardPicker ----

        public GridPos PlayerTile => State.Player;

        public bool TryScreenToTile(Vector2 screenPosition, out GridPos tile) =>
            board.TryScreenToTile(screenPosition, worldCamera, out tile);

        // ---- lifecycle ----

        void Awake() => router.Bind(this);

        void OnEnable()
        {
            router.ActionRequested += Submit;
            router.BackPressed += OnBack;
            router.PreviewStarted += StartPreview;
            router.PreviewEnded += EndPreview;
            router.QuickPreviewRequested += QuickPreview;
            hud.ActionRequested += Submit;
            hud.PauseRequested += OnBack;
            hud.ResumeRequested += OnBack;
            hud.NextLevelRequested += LoadNextLevel;
            hud.MapRequested += GoToMap;
            hud.SettingsRequested += settings.Open;
            hud.AutoPlayStopRequested += hints.StopAutoPlay;
        }

        void OnDisable()
        {
            router.ActionRequested -= Submit;
            router.BackPressed -= OnBack;
            router.PreviewStarted -= StartPreview;
            router.PreviewEnded -= EndPreview;
            router.QuickPreviewRequested -= QuickPreview;
            hud.ActionRequested -= Submit;
            hud.PauseRequested -= OnBack;
            hud.ResumeRequested -= OnBack;
            hud.NextLevelRequested -= LoadNextLevel;
            hud.MapRequested -= GoToMap;
            hud.SettingsRequested -= settings.Open;
            hud.AutoPlayStopRequested -= hints.StopAutoPlay;
        }

        // 3D remake (owner, NOTES.md): no session save; switching to another app while playing opens the pause menu.
        void OnApplicationPause(bool paused)
        {
            if (paused) PauseForInterruption();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused || (Application.isEditor && !pauseOnFocusLossInEditor)) return;
            PauseForInterruption();
        }

        void Start()
        {
            if (!HasReferences()) return;
            ProgressService.ApplySettings();
            int playtest = PlaytestOptions.ConsumeStartLevel(database); // Level Checker "Chơi thử" (editor only)
            int selected = playtest >= 0 ? playtest : LevelSelection.SelectedIndex;
            LoadLevel(selected >= 0 && selected < database.Count ? selected : levelIndex);
        }

        /// <summary>3D remake: names the empty Inspector slot instead of failing later with a NullReferenceException.</summary>
        bool HasReferences()
        {
            string missing = database == null ? "Database" : worldCamera == null ? "World Camera" : board == null ? "Board"
                : water == null ? "Water" : rafts == null ? "Rafts" : player == null ? "Player" : gauge == null ? "Gauge"
                : hud == null ? "Hud" : router == null ? "Router" : hints == null ? "Hints" : settings == null ? "Settings" : null;
            if (missing != null) Debug.LogError($"[ConNuoc] Game Controller: drag a reference into '{missing}' in the Inspector.", this);
            return missing == null;
        }

        public void LoadLevel(int index)
        {
            levelIndex = index;
            LoadLevel(database.Load(index), database.IdAt(index));
        }

        /// <summary>Loads a level of the database by its id (file name), e.g. "4".</summary>
        public void LoadLevel(string id)
        {
            int index = database.IndexOf(id);
            if (index < 0) throw new ArgumentException($"No level '{id}' in the level database.", nameof(id));
            LoadLevel(index);
        }

        /// <summary>Loads any parsed level (used by tests and, later, the level editor).</summary>
        public void LoadLevel(LevelData level, string id = null)
        {
            levelId = id ?? level.Name;
            Session = new LevelSession(level);
            Par = level.Par > 0 ? level.Par : Solver.Solve(level).Par;
            board.Build(level);
            water.Build(level);
            rafts.Build(level);
            gauge.BindLevel(level, board.Style);
            hud.ReserveZoneStrips(level.Zones.Count);
            hud.SetLevelName(level.Name);
            queue.Clear();
            hints.OnLevelLoaded();
            SetPaused(false);
            SnapViews();
        }

        // ---- actions ----

        /// <summary>Player input. While hints auto-play, any input only stops the auto-play (tap to stop).</summary>
        public void Submit(GameAction action)
        {
            if (hints.IsAutoPlaying)
            {
                hints.StopAutoPlay();
                return;
            }
            Run(action);
        }

        /// <summary>Actions fed by the hint auto-player (they must not stop it).</summary>
        public void RunAutoAction(GameAction action) => Run(action);

        void Run(GameAction action)
        {
            if (IsPaused || Session == null) return;
            if (hud.IsWinShown && action.AdvancesTide) return;

            switch (queue.Submit(action))
            {
                case QueueDecision.RunNow:
                    Execute(action);
                    break;
                case QueueDecision.RunNowInterrupting:
                    FinishAnimationsNow();
                    Execute(action);
                    break;
            }
        }

        void Execute(GameAction action)
        {
            var result = Session.Apply(action);
            switch (result.Outcome)
            {
                case TurnOutcome.Moved:
                case TurnOutcome.Waited: PlayTurn(result, action); break;
                case TurnOutcome.LeverPulled:
                    PlayTurn(result, action);
                    Haptics.LeverPulled();
                    break;
                case TurnOutcome.Swept: PlaySwept(result); break;
                case TurnOutcome.Blocked: player.AnimateBump(State, action.Direction); break;
                case TurnOutcome.Undone: SnapViews(); break;
                case TurnOutcome.Restarted:
                    hints.OnRestarted();
                    SnapViews();
                    break;
                case TurnOutcome.Ignored when action.Kind == ActionKind.Hint: hints.Request(); break;
            }
            if (result.Events.Contains(TurnEvent.PearlCollected)) hud.ShowToast("Nhặt được ngọc!");
            hud.SetSteps(State.Steps, Par);
            TurnResolved?.Invoke(result);
        }

        void PlayTurn(StepResult result, GameAction action)
        {
            if (result.Outcome == TurnOutcome.LeverPulled) player.AnimateBump(result.Next, action.Direction); // tug the lever
            else player.AnimateMove(result.Previous, result.Next); // 3D: states, since the stand height depends on rafts / water
            board.ShowGates(result.Next);
            board.ShowPearls(result.Next);
            water.Show(result.Next, animate: true);
            rafts.Show(result.Next, animate: true);
            gauge.Show(result.Next);
            hints.Refresh();
            queue.BeginTurnAnimation();
            animationEndsAt = Time.unscaledTime + PlayerView.MoveSeconds;
        }

        void PlaySwept(StepResult result)
        {
            player.AnimateSwept(result.Previous, result.Attempted);
            water.Splash(result.Attempted, result.Attempted.Player); // step 8.2
            Haptics.Pulse(); // §9: a light pulse when swept (3D remake, step 6.1)
            water.Show(result.Attempted, animate: true);
            rafts.Show(result.Attempted, animate: true);
            board.ShowGates(result.Attempted);
            gauge.Show(result.Attempted);
            hud.ShowToast("Bị sóng cuốn! Nước sẽ ngập ô đó.");
            queue.BeginSweptAnimation();
            sweptPlaying = true;
            animationEndsAt = Time.unscaledTime + PlayerView.SweptSeconds;
        }

        void Update()
        {
            if (queue.IsAnimating && Time.unscaledTime >= animationEndsAt) OnAnimationFinished();
            if (quickPreviewEndsAt >= 0f && Time.unscaledTime >= quickPreviewEndsAt) EndPreview();
            UpdateFrameRate();
        }

        void OnAnimationFinished()
        {
            if (sweptPlaying) RestoreAfterSwept();
            bool hasNext = queue.Finish(out var next);
            if (State.Won)
            {
                ShowWin();
                return;
            }
            if (hasNext) Execute(next);
        }

        void RestoreAfterSwept()
        {
            sweptPlaying = false;
            water.Show(State, animate: true);
            rafts.Show(State, animate: true);
            board.ShowGates(State);
            gauge.Show(State);
            hints.Refresh();
        }

        void FinishAnimationsNow()
        {
            player.FinishNow();
            water.FinishNow();
            rafts.FinishNow();
            sweptPlaying = false;
            queue.Clear();
        }

        void SnapViews()
        {
            player.Place(State);
            water.Show(State, animate: false);
            rafts.Show(State, animate: false);
            board.ShowGates(State);
            board.ShowPearls(State);
            EndPreview();
            hud.SetSteps(State.Steps, Par);
            winRecorded = false;
            if (State.Won) ShowWin();
            else hud.HideWin();
        }

        // ---- winning and progress ----

        void ShowWin()
        {
            if (!winRecorded)
            {
                ProgressService.Current.RecordWin(levelId, State.Steps, Par, State.PearlsCollected);
                ProgressService.Save();
                winRecorded = true;
                Haptics.Pulse(); // §9: a light pulse on winning (3D remake, step 6.1)
                board.FlashLighthouse(); // step 8.2
            }
            hud.ShowWin(State.Steps, Par, NextLevelIndex() >= 0);
        }

        int NextLevelIndex() => levelId == null || database.IndexOf(levelId) < 0 ? -1 : database.NextIndex(levelIndex);

        void LoadNextLevel()
        {
            int next = NextLevelIndex();
            if (next < 0) return;
            LevelSelection.SelectedIndex = next;
            LoadLevel(next);
        }

        void GoToMap()
        {
            hints.StopAutoPlay();
            SceneManager.LoadScene(MapScene);
        }

        // ---- previews (never spend a beat) ----

        void StartPreview(GridPos tile)
        {
            quickPreviewEndsAt = -1f;
            board.ShowPreview(tile);
            gauge.ShowPreview(State, Session.Level, tile);
        }

        void QuickPreview(GridPos tile)
        {
            StartPreview(tile);
            quickPreviewEndsAt = Time.unscaledTime + QuickPreviewSeconds;
        }

        void EndPreview()
        {
            quickPreviewEndsAt = -1f;
            board.HidePreview();
            gauge.ClearPreview(State);
            hints.Refresh();
        }

        // ---- pause and menus (Android Back, §9) ----

        void OnBack()
        {
            if (settings.IsOpen)
            {
                settings.Close();
                return;
            }
            hints.StopAutoPlay();
            var result = BackButton.Resolve(IsPaused ? AppScreen.PauseMenu : AppScreen.Level);
            SetPaused(result == BackResult.OpenPause);
        }

        void PauseForInterruption()
        {
            if (Session == null || IsPaused || State.Won) return;
            hints.StopAutoPlay();
            if (settings.IsOpen) settings.Close();
            SetPaused(true);
        }

        void SetPaused(bool paused)
        {
            IsPaused = paused;
            hud.ShowPause(paused);
        }

        void UpdateFrameRate()
        {
            bool busy = queue.IsAnimating || player.IsAnimating || water.IsAnimating || rafts.IsAnimating || hud.IsBusy;
            int wanted = busy ? AnimatingFrameRate : IdleFrameRate;
            if (Application.targetFrameRate != wanted) Application.targetFrameRate = wanted;
        }
    }
}
