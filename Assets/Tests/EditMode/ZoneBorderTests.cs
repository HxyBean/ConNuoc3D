using System.Linq;
using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.Tests
{
    /// <summary>Zone borders (step 7.2): one bar on every edge of a zone tile that does not touch the same zone.</summary>
    public class ZoneBorderTests
    {
        static LevelData Level6() =>
            LevelParser.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/6.txt").text, "6");

        [Test]
        public void StraightZone_OfThreeTiles_HasEightEdges()
        {
            // zone A: 2,1 3,1 4,1 → 3 above, 3 below, 1 at each end
            Assert.AreEqual(8, ZoneBorderView.OuterEdges(Level6(), 0).Count);
        }

        [Test]
        public void LShapedZone_OfSixTiles_HasFourteenEdges()
        {
            // zone B: 5,2 5,3 5,4 4,4 3,4 2,4 → 6 × 4 sides minus 2 × 5 shared sides
            Assert.AreEqual(14, ZoneBorderView.OuterEdges(Level6(), 1).Count);
        }

        [Test]
        public void NoEdge_IsBetweenTwoTilesOfTheSameZone()
        {
            var level = Level6();
            for (int z = 0; z < level.Zones.Count; z++)
                foreach (var (tile, side) in ZoneBorderView.OuterEdges(level, z))
                {
                    var next = tile.Step(side);
                    Assert.IsFalse(level.InBounds(next) && level.ZoneIndexAt(next) == z, $"{tile} {side}");
                }
        }

        [Test]
        public void EveryLevelWithZones_HasBordersForEachZone()
        {
            foreach (var id in new[] { "6", "7", "10", "11", "12" })
            {
                var level = LevelParser.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Levels/{id}.txt").text, id);
                for (int z = 0; z < level.Zones.Count; z++)
                    Assert.That(ZoneBorderView.OuterEdges(level, z).Count(), Is.GreaterThanOrEqualTo(4), $"level {id} zone {z}");
            }
        }
    }
}
