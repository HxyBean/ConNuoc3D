using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ConNuoc.Core
{
    /// <summary>
    /// Immutable snapshot of everything that changes during a level. "With" methods return a new
    /// state; unchanged arrays are shared between snapshots, so cloning is cheap.
    /// </summary>
    public sealed class GameState : IEquatable<GameState>
    {
        public const int ZoneUnlocked = -1;

        readonly GridPos[] rafts;
        readonly int[] zoneLockLevels;
        readonly bool[] pearlsCollected;

        public GridPos Player { get; }
        public TidePhase Tide { get; }

        /// <summary>Tide beats spent so far (accepted Move/Wait turns).</summary>
        public int Steps { get; }

        public bool Won { get; }

        /// <summary>Current raft positions, same order as <see cref="LevelData.Rafts"/>.</summary>
        public IReadOnlyList<GridPos> Rafts => rafts;

        /// <summary>Per zone: the locked water level, or <see cref="ZoneUnlocked"/>.</summary>
        public IReadOnlyList<int> ZoneLockLevels => zoneLockLevels;

        /// <summary>Per pearl in <see cref="LevelData.Pearls"/>: picked up or not.</summary>
        public IReadOnlyList<bool> PearlsCollected => pearlsCollected;

        GameState(GridPos player, TidePhase tide, int steps, bool won,
            GridPos[] rafts, int[] zoneLockLevels, bool[] pearlsCollected)
        {
            Player = player;
            Tide = tide;
            Steps = steps;
            Won = won;
            this.rafts = rafts;
            this.zoneLockLevels = zoneLockLevels;
            this.pearlsCollected = pearlsCollected;
        }

        public static GameState Initial(LevelData level)
        {
            var locks = Enumerable.Repeat(ZoneUnlocked, level.Zones.Count).ToArray();
            return new GameState(level.Start, level.StartPhase, 0, false,
                level.Rafts.ToArray(), locks, new bool[level.Pearls.Count]);
        }

        public bool IsZoneLocked(int zoneIndex) => zoneLockLevels[zoneIndex] != ZoneUnlocked;

        public int PearlCount => pearlsCollected.Count(collected => collected);

        public const int NoRaft = -1;

        /// <summary>Index of the raft on <paramref name="tile"/>, or <see cref="NoRaft"/>. One raft per tile (§6).</summary>
        public int RaftAt(GridPos tile) => Array.IndexOf(rafts, tile);

        /// <summary>Mây stands on a raft whenever she is on a raft's tile (§6).</summary>
        public bool IsOnRaft => RaftAt(Player) != NoRaft;

        public GameState WithPlayer(GridPos player) =>
            new GameState(player, Tide, Steps, Won, rafts, zoneLockLevels, pearlsCollected);

        public GameState WithTide(TidePhase tide) =>
            new GameState(Player, tide, Steps, Won, rafts, zoneLockLevels, pearlsCollected);

        public GameState WithStepTaken() =>
            new GameState(Player, Tide, Steps + 1, Won, rafts, zoneLockLevels, pearlsCollected);

        public GameState WithWon() =>
            new GameState(Player, Tide, Steps, true, rafts, zoneLockLevels, pearlsCollected);

        public GameState WithRaftAt(int raftIndex, GridPos pos)
        {
            var copy = (GridPos[])rafts.Clone();
            copy[raftIndex] = pos;
            return new GameState(Player, Tide, Steps, Won, copy, zoneLockLevels, pearlsCollected);
        }

        public GameState WithZoneLock(int zoneIndex, int lockLevel)
        {
            var copy = (int[])zoneLockLevels.Clone();
            copy[zoneIndex] = lockLevel;
            return new GameState(Player, Tide, Steps, Won, rafts, copy, pearlsCollected);
        }

        public GameState WithPearlCollected(int pearlIndex)
        {
            var copy = (bool[])pearlsCollected.Clone();
            copy[pearlIndex] = true;
            return new GameState(Player, Tide, Steps, Won, rafts, zoneLockLevels, copy);
        }

        public bool Equals(GameState other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null) return false;
            return Player == other.Player && Tide == other.Tide && Steps == other.Steps && Won == other.Won
                   && rafts.SequenceEqual(other.rafts)
                   && zoneLockLevels.SequenceEqual(other.zoneLockLevels)
                   && pearlsCollected.SequenceEqual(other.pearlsCollected);
        }

        public override bool Equals(object obj) => obj is GameState other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Player);
            hash.Add(Tide);
            hash.Add(Steps);
            hash.Add(Won);
            foreach (var r in rafts) hash.Add(r);
            foreach (var z in zoneLockLevels) hash.Add(z);
            foreach (var p in pearlsCollected) hash.Add(p);
            return hash.ToHashCode();
        }

        /// <summary>
        /// Compares everything except <see cref="Steps"/>: two states are "the same situation" when
        /// the board looks identical, however many beats it took to get there. Used by the Solver.
        /// </summary>
        public static readonly IEqualityComparer<GameState> SameSituation = new SituationComparer();

        sealed class SituationComparer : IEqualityComparer<GameState>
        {
            public bool Equals(GameState a, GameState b)
            {
                if (ReferenceEquals(a, b)) return true;
                if (a is null || b is null) return false;
                return a.Player == b.Player && a.Tide == b.Tide && a.Won == b.Won
                       && a.rafts.SequenceEqual(b.rafts)
                       && a.zoneLockLevels.SequenceEqual(b.zoneLockLevels)
                       && a.pearlsCollected.SequenceEqual(b.pearlsCollected);
            }

            public int GetHashCode(GameState s)
            {
                var hash = new HashCode();
                hash.Add(s.Player);
                hash.Add(s.Tide);
                hash.Add(s.Won);
                foreach (var r in s.rafts) hash.Add(r);
                foreach (var z in s.zoneLockLevels) hash.Add(z);
                foreach (var p in s.pearlsCollected) hash.Add(p);
                return hash.ToHashCode();
            }
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append($"player {Player}, tide {Tide}, steps {Steps}");
            if (Won) sb.Append(", won");
            if (rafts.Length > 0) sb.Append($", rafts [{string.Join(" ", rafts)}]");
            return sb.ToString();
        }
    }
}
