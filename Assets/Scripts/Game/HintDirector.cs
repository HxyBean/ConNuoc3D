using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// The three hint tiers, driven by the Solver (owner decisions: the Hint button opens after 2 minutes or
    /// 5 resets, each press opens the next tier, hints never change the stars).
    /// Tier 1 lights the route, tier 2 adds the key Wait / lever beat, tier 3 auto-plays the solution
    /// until any tap stops it.
    /// </summary>
    public sealed class HintDirector : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] HintOverlayView overlay;
        [SerializeField] TideGaugeView gauge;
        [SerializeField] HudView hud;

        HintTracker tracker = new HintTracker();
        HintPlan autoPlan;
        int autoIndex;

        public bool IsAutoPlaying { get; private set; }
        public int Tier => tracker.Tier;

        public void OnLevelLoaded()
        {
            StopAutoPlay();
            tracker = new HintTracker();
            overlay.Clear();
            shownTier = -1;
            UpdateHintButton();
        }

        public void OnRestarted() => tracker.RecordReset();

        /// <summary>Hint button pressed.</summary>
        public void Request()
        {
            int tier = tracker.Advance();
            if (tier == 0)
            {
                hud.ShowToast(LockedMessage(), 2.5f);
                return;
            }
            var plan = HintPlanner.Plan(game.Session.Level, game.Session.State);
            if (!plan.Solvable)
            {
                hud.ShowToast("Màn này không có lời giải");
                return;
            }
            ShowTiers(plan, tier, announce: true);
            if (tier == HintTracker.MaxTier) StartAutoPlay(plan);
        }

        /// <summary>After every change of state, keep the open tiers in step with where Mây is now.</summary>
        public void Refresh()
        {
            if (tracker.Tier == 0 || IsAutoPlaying || game.Session.State.Won)
            {
                if (game.Session.State.Won) overlay.Clear();
                return;
            }
            var plan = HintPlanner.Plan(game.Session.Level, game.Session.State);
            if (plan.Solvable) ShowTiers(plan, Mathf.Min(tracker.Tier, 2), announce: false);
        }

        public void StopAutoPlay()
        {
            if (!IsAutoPlaying) return;
            IsAutoPlaying = false;
            hud.ShowAutoPlay(false);
            Refresh();
        }

        void Update()
        {
            if (game.Session == null) return;
            if (!game.IsPaused && !game.Session.State.Won) tracker.AddPlayTime(Time.unscaledDeltaTime);
            UpdateHintButton();
            if (IsAutoPlaying && game.IsIdle) PlayNextAutoAction();
        }

        bool shownAvailable;
        int shownTier = -1;

        void UpdateHintButton()
        {
            if (tracker.IsAvailable == shownAvailable && tracker.Tier == shownTier) return;
            shownAvailable = tracker.IsAvailable;
            shownTier = tracker.Tier;
            hud.SetHintState(shownAvailable, shownTier);
        }

        void ShowTiers(HintPlan plan, int tier, bool announce)
        {
            overlay.ShowRoute(plan.Route);
            if (tier >= 2 && plan.KeyKind != HintKeyKind.None)
            {
                overlay.ShowKey(plan.KeyTile);
                if (!plan.FromStart) gauge.MarkHintBeat(plan.ActionsBeforeKey);
            }
            if (announce) hud.ShowToast(Message(plan, tier), 3f);
        }

        void StartAutoPlay(HintPlan plan)
        {
            autoPlan = plan;
            autoIndex = 0;
            IsAutoPlaying = true;
            hud.ShowAutoPlay(true);
            if (plan.FromStart) game.RunAutoAction(GameAction.Reset);
        }

        void PlayNextAutoAction()
        {
            if (game.Session.State.Won || autoIndex >= autoPlan.Solution.Count)
            {
                StopAutoPlay();
                return;
            }
            game.RunAutoAction(autoPlan.Solution[autoIndex++]);
        }

        string LockedMessage()
        {
            int seconds = Mathf.CeilToInt(tracker.SecondsUntilAvailable);
            return $"Gợi ý mở sau {seconds / 60}:{seconds % 60:00} hoặc {tracker.ResetsUntilAvailable} lần chơi lại";
        }

        static string Message(HintPlan plan, int tier)
        {
            string prefix = plan.FromStart ? "Hãy chơi lại từ đầu. " : "";
            if (tier == 1) return prefix + "Gợi ý 1: đi qua các ô sáng";
            if (tier == 3) return prefix + "Gợi ý 3: đang tự chơi, chạm để dừng";
            switch (plan.KeyKind)
            {
                case HintKeyKind.Wait: return prefix + $"Gợi ý 2: bấm Chờ ở ô có vòng sáng, nhịp {plan.KeyBeat}";
                case HintKeyKind.Lever: return prefix + $"Gợi ý 2: gạt cần có vòng sáng ở nhịp {plan.KeyBeat}";
                default: return prefix + "Gợi ý 2: không cần chờ, chỉ cần đi đúng các ô sáng";
            }
        }
    }
}
