using System.Linq;
using ConNuoc.Core;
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

        [TestCase("01_buoc_dau", 7)]
        [TestCase("04_hai_loi", 9)]
        [TestCase("05_be_tre", 10)] // was 11 before the raft rule change (NOTES.md)
        [TestCase("06_cua_cong", 16)]
        [TestCase("07_nuoc_cao_be_xa", 19)]
        [TestCase("08_loi_di_hoa_kenh", 12)]
        [TestCase("09_giu_nuoc_cho_trieu", 22)]
        [TestCase("10_mot_cong_hai_lan", 33)]
        [TestCase("11_ba_cua_cong", 40)]
        [TestCase("12_hai_dang_cuoi", 42)]
        public void Level_HasItsDesignedPar(string id, int par)
        {
            var level = Load(id);
            Assert.That(level.Par, Is.EqualTo(par), "par written in the file");
            Assert.That(Par(level), Is.EqualTo(par), "par found by the Solver");
        }

        [Test]
        public void Levels_GetHarderInOrder()
        {
            string[] order = { "01_buoc_dau", "04_hai_loi", "05_be_tre", "06_cua_cong", "07_nuoc_cao_be_xa" };
            var pars = order.Select(id => Load(id).Par).ToArray();
            Assert.That(pars, Is.Ordered.Ascending);
        }

        [Test]
        public void SecondChapter_GetsHarderInOrder_AndSuperHardLevelsNeedAtLeast40Beats()
        {
            string[] order = { "08_loi_di_hoa_kenh", "09_giu_nuoc_cho_trieu", "10_mot_cong_hai_lan", "11_ba_cua_cong", "12_hai_dang_cuoi" };
            Assert.That(order.Select(id => Load(id).Par).ToArray(), Is.Ordered.Ascending);
            Assert.That(Load("11_ba_cua_cong").Par, Is.GreaterThanOrEqualTo(40));
            Assert.That(Load("12_hai_dang_cuoi").Par, Is.GreaterThanOrEqualTo(40));
        }

        /// <summary>Removing this object must make the level unsolvable, or cost more than the 2-star slack.</summary>
        [TestCase("08_loi_di_hoa_kenh", "raft")]
        [TestCase("08_loi_di_hoa_kenh", "gate 3,2")]
        [TestCase("09_giu_nuoc_cho_trieu", "raft")]
        [TestCase("09_giu_nuoc_cho_trieu", "gate 0,1")]
        [TestCase("09_giu_nuoc_cho_trieu", "gate 3,5")]
        [TestCase("10_mot_cong_hai_lan", "raft")]
        [TestCase("10_mot_cong_hai_lan", "gate 0,1")]
        [TestCase("10_mot_cong_hai_lan", "gate 0,2")]
        [TestCase("11_ba_cua_cong", "raft")]
        [TestCase("11_ba_cua_cong", "gate 0,1")]
        [TestCase("11_ba_cua_cong", "gate 6,1")]
        [TestCase("11_ba_cua_cong", "gate 3,4")]
        [TestCase("12_hai_dang_cuoi", "raft 1,0")]
        [TestCase("12_hai_dang_cuoi", "raft 1,7")]
        [TestCase("12_hai_dang_cuoi", "gate 0,1")]
        [TestCase("12_hai_dang_cuoi", "gate 3,2")]
        [TestCase("12_hai_dang_cuoi", "gate 2,6")]
        [TestCase("12_hai_dang_cuoi", "gate 3,9")]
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
            var final = PlaySolution("08_loi_di_hoa_kenh");
            Assert.That(final.ZoneLockLevels[0], Is.EqualTo(3));
        }

        [Test]
        public void Level10_TheSameZoneIsHeldHighForTheRaft_ThenLowForWalking()
        {
            var level = Load("10_mot_cong_hai_lan");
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
            var level = Load("12_hai_dang_cuoi");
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

        [Test]
        public void Intro_HasNoObjects()
        {
            var level = Load("01_buoc_dau");
            Assert.That(level.Rafts.Count + level.Gates.Count + level.Pearls.Count, Is.EqualTo(0));
        }

        [Test]
        public void RaftLevel_CannotBeWonWithoutTheRaft()
        {
            Assert.That(Solver.Solve(Without("05_be_tre", "raft")).Solved, Is.False);
        }

        [TestCase("gate 1,2", "zone A")]
        [TestCase("gate 6,1", "zone B")]
        public void GateLevel_NeedsBothGates(string gateLine, string zoneLine)
        {
            Assert.That(Solver.Solve(Without("06_cua_cong", gateLine, zoneLine)).Solved, Is.False);
        }

        [Test]
        public void ComboLevel_NeedsTheRaftAndTheWalkingGate()
        {
            Assert.That(Solver.Solve(Without("07_nuoc_cao_be_xa", "raft")).Solved, Is.False);
            Assert.That(Solver.Solve(Without("07_nuoc_cao_be_xa", "gate 1,2", "zone A")).Solved, Is.False);
        }

        [Test]
        public void ComboLevel_LockingTheRaftZoneHigh_IsNeededForTwoStars()
        {
            var level = Load("07_nuoc_cao_be_xa");
            int withoutGateB = Par(Without("07_nuoc_cao_be_xa", "gate 5,2", "zone B"));
            Assert.That(withoutGateB, Is.GreaterThan(level.Par + StarRating.TwoStarSlack),
                "skipping gate B must cost more than the 2-star slack");
        }

        [Test]
        public void ComboLevel_TheSolutionLocksZoneBAtHighTide()
        {
            var level = Load("07_nuoc_cao_be_xa");
            var state = GameState.Initial(level);
            foreach (var action in Solver.Solve(level).Solution) state = TideRules.Step(state, level, action).Next;
            Assert.That(state.Won, Is.True);
            Assert.That(state.ZoneLockLevels[0], Is.EqualTo(0), "walking zone A held low");
            Assert.That(state.ZoneLockLevels[1], Is.EqualTo(3), "raft zone B held high");
        }
    }
}
