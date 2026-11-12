using System.Linq;
using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.Tests
{
    /// <summary>
    /// Locks in the design intent of the shipped levels: par, and that each level's new mechanic is really
    /// needed. If a rule change breaks a level's idea, these fail before a player notices.
    /// </summary>
    public class LevelDesignTests
    {
        static string Text(string id) =>
            AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Levels/{id}.txt").text;

        static LevelData Load(string id) => LevelParser.Parse(Text(id), id);

        /// <summary>
        /// The same level with every object line that starts with one of the prefixes removed. A removed lever's
        /// tile becomes a wall: in the real level it was never walkable, so it must not open a shortcut.
        /// </summary>
        static LevelData Without(string id, params string[] prefixes)
        {
            var lines = Text(id).Replace("\r\n", "\n").Split('\n').ToList();
            var removed = lines.Where(l => prefixes.Any(p => l.TrimStart().StartsWith(p))).ToList();
            lines.RemoveAll(removed.Contains);

            int gridStart = lines.FindIndex(l => l.Trim() == "grid:") + 1;
            foreach (var gate in removed.Where(l => l.TrimStart().StartsWith("gate")))
            {
                var xy = gate.Trim().Split(' ')[1].Split(',');
                int x = int.Parse(xy[0]), y = int.Parse(xy[1]);
                var cells = lines[gridStart + y].Trim().Split(' ');
                cells[x] = "#";
                lines[gridStart + y] = string.Join(" ", cells);
            }
            return LevelParser.Parse(string.Join("\n", lines), id + "_variant");
        }

        static int Par(LevelData level) => Solver.Solve(level).Par;

        [TestCase("1", 7)]
        [TestCase("4", 9)]
        [TestCase("5", 10)] // was 11 before the raft rule change (NOTES.md)
        [TestCase("6", 16)]
        [TestCase("7", 19)]
        [TestCase("8", 12)]
        [TestCase("9", 22)]
        [TestCase("10", 33)]
        [TestCase("11", 40)]
        [TestCase("12", 42)]
        public void Level_HasItsDesignedPar(string id, int par)
        {
            var level = Load(id);
            Assert.That(level.Par, Is.EqualTo(par), "par written in the file");
            Assert.That(Par(level), Is.EqualTo(par), "par found by the Solver");
        }

        [Test]
        public void Levels_GetHarderInOrder()
        {
            string[] order = { "1", "4", "5", "6", "7" };
            var pars = order.Select(id => Load(id).Par).ToArray();
            Assert.That(pars, Is.Ordered.Ascending);
        }

        [Test]
        public void SecondChapter_GetsHarderInOrder_AndSuperHardLevelsNeedAtLeast40Beats()
        {
            string[] order = { "8", "9", "10", "11", "12" };
            Assert.That(order.Select(id => Load(id).Par).ToArray(), Is.Ordered.Ascending);
            Assert.That(Load("11").Par, Is.GreaterThanOrEqualTo(40));
            Assert.That(Load("12").Par, Is.GreaterThanOrEqualTo(40));
        }

        /// <summary>Removing this object must make the level unsolvable, or cost more than the 2-star slack.</summary>
        [TestCase("8", "raft")]
        [TestCase("8", "gate 3,2")]
        [TestCase("9", "raft")]
        [TestCase("9", "gate 0,1")]
        [TestCase("9", "gate 3,5")]
        [TestCase("10", "raft")]
        [TestCase("10", "gate 0,1")]
        [TestCase("10", "gate 0,2")]
        [TestCase("11", "raft")]
        [TestCase("11", "gate 0,1")]
        [TestCase("11", "gate 6,1")]
        [TestCase("11", "gate 3,4")]
        [TestCase("12", "raft 1,0")]
        [TestCase("12", "raft 1,7")]
        [TestCase("12", "gate 0,1")]
        [TestCase("12", "gate 3,2")]
        [TestCase("12", "gate 2,6")]
        [TestCase("12", "gate 3,9")]
        public void SecondChapter_EveryObjectMatters(string id, string objectLine)
        {
            int par = Load(id).Par;
            var result = Solver.Solve(Without(id, objectLine));
            Assert.That(!result.Solved || result.Par > par + StarRating.TwoStarSlack, Is.True,
                $"without '{objectLine}' the level is solved in {result.Par} beats (par {par})");
        }

        [Test]
        public void Level08_TheLeverIsPulledAtHighTide_SoTheWalkwayBecomesWater()
        {
            var final = PlaySolution("8");
            Assert.That(final.ZoneLockLevels[0], Is.EqualTo(3));
        }

        [Test]
        public void Level10_TheSameZoneIsHeldHighForTheRaft_ThenLowForWalking()
        {
            var level = Load("10");
            int raftLegs = 0, walkSteps = 0;
            foreach (var step in SolutionSteps(level))
            {
                if (step.Events.Contains(TurnEvent.RaftMoved)) { Assert.That(step.Next.ZoneLockLevels[0], Is.EqualTo(3)); raftLegs++; }
                if (IsWalkwayTile(level, step.Next.Player, zone: 0)) { Assert.That(step.Next.ZoneLockLevels[0], Is.EqualTo(0)); walkSteps++; }
            }
            Assert.That(raftLegs, Is.GreaterThan(0));
            Assert.That(walkSteps, Is.GreaterThan(0));
        }

        [Test]
        public void Level12_ZoneCIsHighOnBothRaftsAndLowOnTheWalkway_ZoneDIsLowNearTheLighthouse()
        {
            var level = Load("12");
            int raftLegs = 0, walkSteps = 0, finalWalk = 0;
            foreach (var step in SolutionSteps(level))
            {
                if (step.Events.Contains(TurnEvent.RaftMoved)) { Assert.That(step.Next.ZoneLockLevels[0], Is.EqualTo(3)); raftLegs++; }
                if (IsWalkwayTile(level, step.Next.Player, zone: 0)) { Assert.That(step.Next.ZoneLockLevels[0], Is.EqualTo(0)); walkSteps++; }
                if (IsWalkwayTile(level, step.Next.Player, zone: 1)) { Assert.That(step.Next.ZoneLockLevels[1], Is.LessThanOrEqualTo(1)); finalWalk++; }
            }
            Assert.That(raftLegs, Is.GreaterThanOrEqualTo(10), "two raft journeys");
            Assert.That(walkSteps, Is.GreaterThan(0));
            Assert.That(finalWalk, Is.EqualTo(4));
        }

        static GameState PlaySolution(string id)
        {
            var level = Load(id);
            GameState last = GameState.Initial(level);
            foreach (var step in SolutionSteps(level)) last = step.Next;
            Assert.That(last.Won, Is.True);
            return last;
        }

        static System.Collections.Generic.IEnumerable<StepResult> SolutionSteps(LevelData level)
        {
            var state = GameState.Initial(level);
            foreach (var action in Solver.Solve(level).Solution)
            {
                var step = TideRules.Step(state, level, action);
                state = step.Next;
                yield return step;
            }
        }

        /// <summary>A tile of the zone that Mây walks on (height 1 or 2), as opposed to the raft canal's h0 tiles.</summary>
        static bool IsWalkwayTile(LevelData level, GridPos tile, int zone) =>
            level.ZoneIndexAt(tile) == zone && level.HeightAt(tile) >= 1 && !InCanal(level, tile);

        // The canal is the part of the zone where a raft ever travels in the solution.
        static readonly System.Collections.Generic.Dictionary<LevelData, System.Collections.Generic.HashSet<GridPos>> canals =
            new System.Collections.Generic.Dictionary<LevelData, System.Collections.Generic.HashSet<GridPos>>();

        static bool InCanal(LevelData level, GridPos tile)
        {
            if (!canals.TryGetValue(level, out var canal))
            {
                canal = new System.Collections.Generic.HashSet<GridPos>(level.Rafts);
                foreach (var step in SolutionSteps(level))
                    foreach (var raft in step.Next.Rafts) canal.Add(raft);
                canals[level] = canal;
            }
            return canal.Contains(tile);
        }

        // ---- pearls (placed 2026-11-12, NOTES.md stage 8) ----

        static readonly string[] RegularLevels = { "1", "4", "5", "6", "7", "8", "9", "10", "11", "12" };

        [Test]
        public void RegularLevels_HoldAtLeastTheTenPearlsThatOpenTheBonusLevels()
        {
            int pearls = RegularLevels.Sum(id => Load(id).Pearls.Count);
            Assert.That(pearls, Is.GreaterThanOrEqualTo(ProgressData.PearlsForBonus));
        }

        [TestCase("5")]
        [TestCase("6")]
        [TestCase("7")]
        [TestCase("8")]
        [TestCase("9")]
        [TestCase("10")]
        [TestCase("11")]
        [TestCase("12")]
        public void EveryPearlOfALevel_CanBeTakenInOneWin_WithoutChangingPar(string id)
        {
            var level = Load(id);
            Assert.That(level.Pearls.Count, Is.GreaterThan(0), "pearls placed");
            Assert.That(Par(level), Is.EqualTo(level.Par), "pearls never change par");
            Assert.That(BeatsToWinWithAllPearls(level), Is.GreaterThanOrEqualTo(level.Par), "all pearls reachable in one winning run");
        }

        /// <summary>BFS like the Solver, but the goal is a win with every pearl collected; -1 when impossible.</summary>
        static int BeatsToWinWithAllPearls(LevelData level)
        {
            var start = GameState.Initial(level);
            var seen = new System.Collections.Generic.HashSet<GameState>(GameState.SameSituation) { start };
            var frontier = new System.Collections.Generic.Queue<GameState>();
            frontier.Enqueue(start);
            var actions = new[] { GameAction.Up, GameAction.Down, GameAction.Left, GameAction.Right, GameAction.Wait };
            while (frontier.Count > 0)
            {
                var state = frontier.Dequeue();
                foreach (var action in actions)
                {
                    var result = TideRules.Step(state, level, action);
                    if (!result.SpentBeat) continue;
                    if (result.Next.Won)
                    {
                        if (result.Next.PearlsCollected.All(p => p)) return result.Next.Steps;
                        continue;
                    }
                    if (seen.Add(result.Next)) frontier.Enqueue(result.Next);
                }
            }
            return -1;
        }

        [Test]
        public void Intro_HasNoObjects()
        {
            var level = Load("1");
            Assert.That(level.Rafts.Count + level.Gates.Count + level.Pearls.Count, Is.EqualTo(0));
        }

        [Test]
        public void RaftLevel_CannotBeWonWithoutTheRaft()
        {
            Assert.That(Solver.Solve(Without("5", "raft")).Solved, Is.False);
        }

        [TestCase("gate 1,2", "zone A")]
        [TestCase("gate 6,1", "zone B")]
        public void GateLevel_NeedsBothGates(string gateLine, string zoneLine)
        {
            Assert.That(Solver.Solve(Without("6", gateLine, zoneLine)).Solved, Is.False);
        }

        [Test]
        public void ComboLevel_NeedsTheRaftAndTheWalkingGate()
        {
            Assert.That(Solver.Solve(Without("7", "raft")).Solved, Is.False);
            Assert.That(Solver.Solve(Without("7", "gate 1,2", "zone A")).Solved, Is.False);
        }

        [Test]
        public void ComboLevel_LockingTheRaftZoneHigh_IsNeededForTwoStars()
        {
            var level = Load("7");
            int withoutGateB = Par(Without("7", "gate 5,2", "zone B"));
            Assert.That(withoutGateB, Is.GreaterThan(level.Par + StarRating.TwoStarSlack),
                "skipping gate B must cost more than the 2-star slack");
        }

        [Test]
        public void ComboLevel_TheSolutionLocksZoneBAtHighTide()
        {
            var level = Load("7");
            var state = GameState.Initial(level);
            foreach (var action in Solver.Solve(level).Solution) state = TideRules.Step(state, level, action).Next;
            Assert.That(state.Won, Is.True);
            Assert.That(state.ZoneLockLevels[0], Is.EqualTo(0), "walking zone A held low");
            Assert.That(state.ZoneLockLevels[1], Is.EqualTo(3), "raft zone B held high");
        }
    }
}
