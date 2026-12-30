using System.Collections.Generic;

namespace ConNuoc.Core
{
    /// <summary>
    /// Every gameplay rule lives here (CORE_MECHANICS §4–7). Pure and deterministic:
    /// same state + level + action always gives the same result.
    /// </summary>
    public static class TideRules
    {
        /// <summary>Resolves one action in the exact turn order of §4.</summary>
        public static StepResult Step(GameState state, LevelData level, GameAction action)
        {
            if (!action.AdvancesTide || state.Won) return StepResult.Ignored(state);

            var kind = Classify(state, level, action, out int gate);
            if (kind == TurnOutcome.Blocked) return StepResult.Bumped(state);     // 1. legality

            var attempt = kind == TurnOutcome.LeverPulled ? PullLever(state, level, gate)
                : kind == TurnOutcome.Moved ? MovePlayer(state, level, action.Direction)
                : state;                                                           // 2. player (+ raft) or lever
            attempt = AdvanceTide(attempt, level);                                 // 3. water
            attempt = UpdateRafts(attempt, level);                                 // 4. rafts float/ground

            var firstEvent = FirstEvent(kind);
            if (!IsSafe(attempt, level))
                return StepResult.SweptAway(state, attempt, firstEvent);          // 5. safety

            return Accept(state, attempt, level, kind, firstEvent);               // 6. win
        }

        /// <summary>
        /// Wait, Move, a Move toward an adjacent lever (a pull, §7), or a Move into a wall / off the grid (bump).
        /// The lever tile is always adjacent to Mây here, because a Move only looks one tile ahead.
        /// </summary>
        static TurnOutcome Classify(GameState state, LevelData level, GameAction action, out int gate)
        {
            gate = LevelData.NoGate;
            if (action.Kind == ActionKind.Wait) return TurnOutcome.Waited;
            var target = state.Player.Step(action.Direction);
            if (level.InBounds(target)) gate = level.GateAt(target);
            if (gate != LevelData.NoGate) return TurnOutcome.LeverPulled;
            return CanEnter(state, level, target) ? TurnOutcome.Moved : TurnOutcome.Blocked;
        }

        static TurnEvent FirstEvent(TurnOutcome kind)
        {
            switch (kind)
            {
                case TurnOutcome.LeverPulled: return TurnEvent.LeverPulled;
                case TurnOutcome.Moved: return TurnEvent.PlayerMoved;
                default: return TurnEvent.PlayerWaited;
            }
        }

        // ---- queries shared with the views and the Solver ----

        /// <summary>Water level over a tile: the zone's locked level if its gate holds it, else the shared tide.</summary>
        public static int WaterLevelAt(GameState state, LevelData level, GridPos tile)
        {
            int zone = level.ZoneIndexAt(tile);
            bool locked = zone != LevelData.NoZone && state.IsZoneLocked(zone);
            return locked ? state.ZoneLockLevels[zone] : state.Tide.Level;
        }

        /// <summary>Dry when height &gt; water level (§2). Walls never flood.</summary>
        public static bool IsDry(GameState state, LevelData level, GridPos tile) =>
            level.IsWall(tile) || IsDry(level.HeightAt(tile), WaterLevelAt(state, level, tile));

        public static bool IsDry(int tileHeight, int waterLevel) => tileHeight > waterLevel;

        /// <summary>
        /// §6: a raft on a tile of height h floats when the water there is ≥ h, i.e. whenever its tile is flooded
        /// (owner decision 2026-11-12, NOTES.md; was &gt; h). On a dry tile it is grounded and works like a step of
        /// height h + 1. Derived from the water, so step 4 needs no stored flag.
        /// </summary>
        public static bool IsRaftFloating(GameState state, LevelData level, int raftIndex)
        {
            var tile = state.Rafts[raftIndex];
            return IsRaftFloating(level.HeightAt(tile), WaterLevelAt(state, level, tile));
        }

        public static bool IsRaftFloating(int tileHeight, int waterLevel) => !IsDry(tileHeight, waterLevel);

        // ---- turn steps ----

        // §4.1: no walls, no leaving the grid. A tile holding another raft is NOT blocked: Mây steps onto
        // that raft and her own raft stays behind (owner decision, see NOTES.md).
        // A Move toward a lever never gets here: Classify turns it into a pull (§7).
        static bool CanEnter(GameState state, LevelData level, GridPos target) => level.IsWalkable(target);

        // §4.2 + §6: Mây moves; the raft under her follows only if it floats, the target is flooded and
        // has no raft. Floating/flooded are judged with the water as it is before this beat's change.
        static GameState MovePlayer(GameState state, LevelData level, Direction direction)
        {
            var target = state.Player.Step(direction);
            var moved = state.WithPlayer(target);
            int raft = state.RaftAt(state.Player);
            return raft != GameState.NoRaft && RaftFollows(state, level, raft, target)
                ? moved.WithRaftAt(raft, target)
                : moved;
        }

        static bool RaftFollows(GameState state, LevelData level, int raft, GridPos target) =>
            IsRaftFloating(state, level, raft)          // a grounded raft never moves
            && !IsDry(state, level, target)             // a raft never enters a dry tile: Mây steps off
            && state.RaftAt(target) == GameState.NoRaft; // one raft per tile: Mây changes rafts

        // §4.2 for a pull (§7): Mây stays put. 1st pull: the zone holds the level it has now.
        // 2nd pull: the zone rejoins the shared cycle at once, so step 3 of this same beat already moves it
        // (owner decision, see NOTES.md).
        static GameState PullLever(GameState state, LevelData level, int gate)
        {
            int zone = level.Gates[gate].ZoneIndex;
            return state.IsZoneLocked(zone)
                ? state.WithZoneLock(zone, GameState.ZoneUnlocked)
                : state.WithZoneLock(zone, state.Tide.Level);
        }

        // §4.3. Locked zones keep their level automatically: WaterLevelAt reads ZoneLockLevels.
        static GameState AdvanceTide(GameState state, LevelData level) => state.WithTide(state.Tide.Next());

        // §4.4: floating vs grounded follows from the new water level (see IsRaftFloating); nothing to store.
        static GameState UpdateRafts(GameState state, LevelData level) => state;

        // §4.5: on a dry tile or on a raft (floating, or grounded = a step of height h + 1).
        static bool IsSafe(GameState state, LevelData level) =>
            state.IsOnRaft || IsDry(state, level, state.Player);

        // §4.6 plus pearls (§8): an accepted turn that ends with Mây on a pearl's tile picks it up, also when
        // she stands on a raft there. Swept turns never pick up (owner decision, see NOTES.md).
        static StepResult Accept(GameState previous, GameState attempt, LevelData level, TurnOutcome outcome,
            TurnEvent firstEvent)
        {
            var next = attempt.WithStepTaken();
            var events = new List<TurnEvent> { firstEvent };
            if (RaftsMoved(previous, next)) events.Add(TurnEvent.RaftMoved);
            events.Add(TurnEvent.TideChanged);
            int pearl = PearlAt(level, next, next.Player);
            if (pearl >= 0)
            {
                next = next.WithPearlCollected(pearl);
                events.Add(TurnEvent.PearlCollected);
            }
            if (next.Player == level.Goal)
            {
                next = next.WithWon();
                events.Add(TurnEvent.Won);
            }

            return StepResult.Accepted(outcome, previous, next, events);
        }

        /// <summary>Index of an uncollected pearl on <paramref name="tile"/>, or -1.</summary>
        static int PearlAt(LevelData level, GameState state, GridPos tile)
        {
            for (int i = 0; i < level.Pearls.Count; i++)
                if (level.Pearls[i] == tile && !state.PearlsCollected[i]) return i;
            return -1;
        }

        static bool RaftsMoved(GameState a, GameState b)
        {
            for (int i = 0; i < a.Rafts.Count; i++)
                if (a.Rafts[i] != b.Rafts[i]) return true;
            return false;
        }
    }
}
