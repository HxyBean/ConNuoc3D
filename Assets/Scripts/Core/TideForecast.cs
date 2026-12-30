namespace ConNuoc.Core
{
    /// <summary>
    /// What the water will do over one tile in the coming beats, for the tide gauge and the
    /// long-press preview (§9). Index 0 is now, index i is after i more Move/Wait actions.
    /// </summary>
    public static class TideForecast
    {
        public const int PreviewBeats = 6;

        /// <summary>Shared tide levels for now and the next <paramref name="beats"/> beats.</summary>
        public static int[] SharedLevels(GameState state, int beats = PreviewBeats)
        {
            var levels = new int[beats + 1];
            var phase = state.Tide;
            for (int i = 0; i <= beats; i++)
            {
                levels[i] = phase.Level;
                phase = phase.Next();
            }
            return levels;
        }

        /// <summary>Water level over <paramref name="tile"/> now and for the next beats (a locked zone stays put).</summary>
        public static int[] LevelsAt(GameState state, LevelData level, GridPos tile, int beats = PreviewBeats)
        {
            var levels = SharedLevels(state, beats);
            int zone = level.ZoneIndexAt(tile);
            if (zone != LevelData.NoZone && state.IsZoneLocked(zone))
                for (int i = 0; i < levels.Length; i++) levels[i] = state.ZoneLockLevels[zone];
            return levels;
        }

        /// <summary>For a raft left on <paramref name="tile"/>: floating (true) or grounded (false) now and for the next beats.</summary>
        public static bool[] RaftFloatingAt(GameState state, LevelData level, GridPos tile, int beats = PreviewBeats)
        {
            var levels = LevelsAt(state, level, tile, beats);
            var floating = new bool[levels.Length];
            int height = level.HeightAt(tile);
            for (int i = 0; i < levels.Length; i++) floating[i] = TideRules.IsRaftFloating(height, levels[i]);
            return floating;
        }

        /// <summary>Dry (true) or flooded (false) for now and the next beats.</summary>
        public static bool[] DryAt(GameState state, LevelData level, GridPos tile, int beats = PreviewBeats)
        {
            var levels = LevelsAt(state, level, tile, beats);
            var dry = new bool[levels.Length];
            bool wall = level.IsWall(tile);
            int height = level.HeightAt(tile);
            for (int i = 0; i < levels.Length; i++) dry[i] = wall || TideRules.IsDry(height, levels[i]);
            return dry;
        }
    }
}
