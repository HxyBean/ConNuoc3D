using ConNuoc.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConNuoc.Game
{
    /// <summary>
    /// Dev only: loads one level and drives the 3D views with the keyboard before GameController
    /// and the HUD exist. Same turn pacing as GameController (TurnQueue, §9). Disabled at step 6.3.
    /// </summary>
    public class BoardSandbox : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] LevelDatabase database;
        [Tooltip("Level file name without .txt, e.g. 04_hai_loi or 12_hai_dang_cuoi.")]
        [SerializeField] string levelId = "04_hai_loi";
        [SerializeField] BoardView board;
        [SerializeField] WaterView water;
        [SerializeField] RaftView rafts;
        [SerializeField] PlayerView player;
        [Header("Optional (stage 5): HUD preview before GameController exists")]
        [SerializeField] TideGaugeView gauge;
        [SerializeField] HudView hud;

        // ---- State ----
        LevelSession session;
        readonly TurnQueue queue = new TurnQueue();
        float animationEndsAt;
        bool sweptPlaying;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start() => Load(levelId);

        // Update is called once per frame
        void Update()
        {
            if (session == null) return;
            ReadKeys();
            if (queue.IsAnimating && Time.unscaledTime >= animationEndsAt) OnAnimationFinished();
        }

        // ---- Public API ----

        /// <summary>While tuning in Play Mode: right-click the component header → Rebuild (reloads levelId, re-reads BoardStyle).</summary>
        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            if (Application.isPlaying) Load(levelId);
        }

        // ---- Helpers ----
        void Load(string id)
        {
            if (!HasReferences()) return;
            int index = database.IndexOf(id);
            if (index < 0)
            {
                Debug.LogError($"[ConNuoc] Sandbox: no level '{id}' in {database.name}. Run Tools > Con Nuoc > Refresh Level List?", this);
                return;
            }
            session = new LevelSession(database.Load(index));
            queue.Clear();
            sweptPlaying = false;
            board.Build(session.Level);
            water.Build(session.Level);
            rafts.Build(session.Level);
            BindHud();
            SnapViews();
            LogBeat("start");
        }

        /// <summary>Names the empty Inspector slot instead of failing with a NullReferenceException.</summary>
        bool HasReferences()
        {
            string missing = database == null ? "Database" : board == null ? "Board" : water == null ? "Water"
                : rafts == null ? "Rafts" : player == null ? "Player" : null;
            if (missing != null) Debug.LogError($"[ConNuoc] Sandbox: drag a reference into '{missing}' in the Inspector.", this);
            return missing == null;
        }

        void ReadKeys()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) Submit(GameAction.Up);
            else if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) Submit(GameAction.Down);
            else if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) Submit(GameAction.Left);
            else if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) Submit(GameAction.Right);
            else if (keys.spaceKey.wasPressedThisFrame) Submit(GameAction.Wait);
            else if (keys.zKey.wasPressedThisFrame) Submit(GameAction.Undo);
            else if (keys.rKey.wasPressedThisFrame) Submit(GameAction.Reset);
        }

        void Submit(GameAction action)
        {
            switch (queue.Submit(action))
            {
                case QueueDecision.RunNow: Execute(action); break;
                case QueueDecision.RunNowInterrupting:
                    FinishAnimationsNow();
                    Execute(action);
                    break;
            }
        }

        void Execute(GameAction action)
        {
            var result = session.Apply(action);
            switch (result.Outcome)
            {
                case TurnOutcome.Moved:
                case TurnOutcome.Waited:
                case TurnOutcome.LeverPulled: PlayTurn(result, action); break;
                case TurnOutcome.Swept: PlaySwept(result); break;
                case TurnOutcome.Blocked: player.AnimateBump(session.State, action.Direction); break;
                case TurnOutcome.Undone:
                case TurnOutcome.Restarted: SnapViews(); break;
            }
            ShowHud(result.Swept ? result.Attempted : session.State);
            LogBeat(result.Outcome.ToString());
        }

        void PlayTurn(StepResult result, GameAction action)
        {
            if (result.Outcome == TurnOutcome.LeverPulled) player.AnimateBump(result.Next, action.Direction);
            else player.AnimateMove(result.Previous, result.Next);
            water.Show(result.Next, animate: true);
            rafts.Show(result.Next, animate: true);
            queue.BeginTurnAnimation();
            animationEndsAt = Time.unscaledTime + PlayerView.MoveSeconds;
        }

        /// <summary>Owner decision (a): the water also goes to the "would-be" level, then back (NOTES.md, step 0.5).</summary>
        void PlaySwept(StepResult result)
        {
            player.AnimateSwept(result.Previous, result.Attempted);
            water.Show(result.Attempted, animate: true);
            rafts.Show(result.Attempted, animate: true);
            queue.BeginSweptAnimation();
            sweptPlaying = true;
            animationEndsAt = Time.unscaledTime + PlayerView.SweptSeconds;
        }

        void OnAnimationFinished()
        {
            if (sweptPlaying) RestoreAfterSwept();
            if (session.State.Won)
            {
                queue.Clear();
                Debug.Log($"[Sandbox] WON in {session.State.Steps} beats (par {session.Level.Par}).");
                return;
            }
            if (queue.Finish(out var next)) Execute(next);
        }

        void RestoreAfterSwept()
        {
            sweptPlaying = false;
            ShowHud(session.State);
            water.Show(session.State, animate: true);
            rafts.Show(session.State, animate: true);
        }

        void FinishAnimationsNow()
        {
            player.FinishNow();
            water.FinishNow();
            rafts.FinishNow();
            sweptPlaying = false;
            queue.Clear();
        }

        /// <summary>Undo / Reset jump straight to the result (§9).</summary>
        void SnapViews()
        {
            water.Show(session.State, animate: false);
            rafts.Show(session.State, animate: false);
            player.Place(session.State);
            ShowHud(session.State);
        }

        void BindHud()
        {
            if (gauge != null) gauge.BindLevel(session.Level, board.Style);
            if (hud == null) return;
            hud.SetLevelName(session.Level.Name);
            hud.ReserveZoneStrips(session.Level.Zones.Count);
        }

        void ShowHud(GameState state)
        {
            if (gauge != null) gauge.Show(state);
            if (hud != null) hud.SetSteps(session.State.Steps, session.Level.Par);
        }

        void LogBeat(string what)
        {
            var state = session.State;
            string onRaft = state.IsOnRaft ? " on a raft" : "";
            Debug.Log($"[Sandbox] {what}: beat {state.Steps}, water {state.Tide.Level} ({(state.Tide.Rising ? "rising" : "falling")}), Mây at {state.Player.X},{state.Player.Y}{onRaft}");
        }
    }
}
