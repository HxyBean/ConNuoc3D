using ConNuoc.Core;
using NUnit.Framework;

namespace ConNuoc.Tests
{
    /// <summary>CORE_MECHANICS §2 (tiles, size limits) and §12 (file format).</summary>
    public class LevelParserTests
    {
        const string Header = "name: Test\nphase: 0 up\ngrid:\n"; // grid rows start on line 4

        static LevelParseException ParseFails(string text) =>
            Assert.Throws<LevelParseException>(() => LevelParser.Parse(text, "test"));

        static string Rows(int count, string row)
        {
            var rows = new string[count];
            for (int i = 0; i < count; i++) rows[i] = row;
            return string.Join("\n", rows);
        }

        // ---- Level 04 file ----

        [Test]
        public void Level04_HeaderValues()
        {
            var level = TestLevels.Level04();
            Assert.That(level.Name, Is.EqualTo("Hai lối"));
            Assert.That(level.StartPhase, Is.EqualTo(new TidePhase(0, true)));
            Assert.That(level.Par, Is.EqualTo(9));
            Assert.That(level.Width, Is.EqualTo(7));
            Assert.That(level.Height, Is.EqualTo(5));
        }

        [Test]
        public void Level04_StartGoalAndHeights()
        {
            var level = TestLevels.Level04();
            Assert.That(level.Start, Is.EqualTo(new GridPos(1, 1)));
            Assert.That(level.Goal, Is.EqualTo(new GridPos(5, 1)));
            Assert.That(level.HeightAt(new GridPos(2, 1)), Is.EqualTo(3));
            Assert.That(level.HeightAt(new GridPos(3, 1)), Is.EqualTo(1));
            Assert.That(level.HeightAt(new GridPos(3, 3)), Is.EqualTo(2));
            Assert.That(level.HeightAt(new GridPos(1, 2)), Is.EqualTo(4));
            Assert.That(level.IsWall(new GridPos(0, 0)), Is.True);
            Assert.That(level.IsWall(new GridPos(2, 2)), Is.True);
        }

        [Test]
        public void Level04_HasNoObjects()
        {
            var level = TestLevels.Level04();
            Assert.That(level.Rafts, Is.Empty);
            Assert.That(level.Gates, Is.Empty);
            Assert.That(level.Zones, Is.Empty);
            Assert.That(level.Pearls, Is.Empty);
        }

        // ---- §2 tiles ----

        [Test]
        public void StartAndLighthouse_HaveRockHeight()
        {
            var level = TestLevels.Grid("0 up", "S 0 H");
            Assert.That(level.HeightAt(level.Start), Is.EqualTo(LevelData.RockHeight));
            Assert.That(level.HeightAt(level.Goal), Is.EqualTo(LevelData.RockHeight));
        }

        [Test]
        public void AllTileSymbols_AreRead()
        {
            var level = TestLevels.Grid("0 up", "S 0 1 2 3 4 #", "H 0 0 0 0 0 0");
            int[] expected = { LevelData.RockHeight, 0, 1, 2, 3, 4, LevelData.Wall };
            for (int x = 0; x < expected.Length; x++)
                Assert.That(level.HeightAt(new GridPos(x, 0)), Is.EqualTo(expected[x]), $"column {x}");
        }

        [Test]
        public void Origin_IsTopLeft_XRight_YDown()
        {
            var level = TestLevels.Grid("0 up", "S 1", "2 H");
            Assert.That(level.Start, Is.EqualTo(new GridPos(0, 0)));
            Assert.That(level.HeightAt(new GridPos(1, 0)), Is.EqualTo(1));
            Assert.That(level.HeightAt(new GridPos(0, 1)), Is.EqualTo(2));
            Assert.That(level.Goal, Is.EqualTo(new GridPos(1, 1)));
        }

        // ---- size limits ----

        [Test]
        public void Accepts_SevenColumnsByElevenRows()
        {
            var text = Header + "S 0 0 0 0 0 H\n" + Rows(10, "0 0 0 0 0 0 0");
            var level = LevelParser.Parse(text, "test");
            Assert.That(level.Width, Is.EqualTo(LevelData.MaxWidth));
            Assert.That(level.Height, Is.EqualTo(LevelData.MaxHeight));
        }

        [Test]
        public void Rejects_EightColumns_WithLineNumber()
        {
            var text = Header + "S 0 0 0 0 0 H\n0 0 0 0 0 0 0 0\n";
            var error = ParseFails(text);
            Assert.That(error.LineNumber, Is.EqualTo(5));
            Assert.That(error.Message, Does.Contain("line 5"));
            Assert.That(error.Message, Does.Contain("8 columns"));
        }

        [Test]
        public void Rejects_EightColumns_InFirstRow()
        {
            var error = ParseFails(Header + "S 0 0 0 0 0 0 H\n");
            Assert.That(error.LineNumber, Is.EqualTo(4));
        }

        [Test]
        public void Rejects_TwelveRows_WithLineNumber()
        {
            var text = Header + "S 0 H\n" + Rows(11, "0 0 0");
            var error = ParseFails(text);
            Assert.That(error.LineNumber, Is.EqualTo(15)); // 12th grid row
            Assert.That(error.Message, Does.Contain("line 15"));
            Assert.That(error.Message, Does.Contain("11"));
        }

        // ---- format errors ----

        [Test]
        public void Rejects_RowsOfDifferentWidth()
        {
            Assert.That(ParseFails(Header + "S 0 H\n0 0\n").LineNumber, Is.EqualTo(5));
        }

        [Test]
        public void Rejects_UnknownTile()
        {
            var error = ParseFails(Header + "S X H\n");
            Assert.That(error.LineNumber, Is.EqualTo(4));
            Assert.That(error.Message, Does.Contain("column 2"));
        }

        [Test]
        public void Rejects_TilesWithoutSpaces()
        {
            Assert.That(ParseFails(Header + "S0H\n").LineNumber, Is.EqualTo(4));
        }

        [Test]
        public void Rejects_SecondStart()
        {
            Assert.That(ParseFails(Header + "S 0 H\nS 0 0\n").LineNumber, Is.EqualTo(5));
        }

        [Test]
        public void Rejects_MissingStart() => ParseFails(Header + "0 0 H\n");

        [Test]
        public void Rejects_MissingLighthouse() => ParseFails(Header + "S 0 0\n");

        [Test]
        public void Rejects_MissingPhase() => ParseFails("name: Test\ngrid:\nS 0 H\n");

        [Test]
        public void Rejects_MissingName() => ParseFails("phase: 0 up\ngrid:\nS 0 H\n");

        [TestCase("phase: 4 up")]
        [TestCase("phase: 1 sideways")]
        [TestCase("phase: up")]
        public void Rejects_BadPhase(string phaseLine)
        {
            var error = ParseFails($"name: Test\n{phaseLine}\ngrid:\nS 0 H\n");
            Assert.That(error.LineNumber, Is.EqualTo(2));
        }

        [Test]
        public void Rejects_UnknownKey()
        {
            Assert.That(ParseFails("name: Test\nspeed: 3\n").LineNumber, Is.EqualTo(2));
        }

        [Test]
        public void Rejects_DuplicateKey()
        {
            Assert.That(ParseFails("name: A\nname: B\n").LineNumber, Is.EqualTo(2));
        }

        // ---- accepted variations ----

        [Test]
        public void PhaseThreeUp_IsTurnedAroundToFalling()
        {
            var level = LevelParser.Parse("name: T\nphase: 3 up\ngrid:\nS 0 H\n");
            Assert.That(level.StartPhase, Is.EqualTo(new TidePhase(3, false)));
        }

        [Test]
        public void Par_IsOptional()
        {
            Assert.That(TestLevels.Grid("0 up", "S 0 H").Par, Is.EqualTo(0));
        }

        [Test]
        public void WindowsLineEndings_AndByteOrderMark_AreAccepted()
        {
            var text = "﻿name: T\r\nphase: 1 down\r\ngrid:\r\nS 0 H\r\nobjects:\r\n";
            var level = LevelParser.Parse(text);
            Assert.That(level.Width, Is.EqualTo(3));
            Assert.That(level.StartPhase, Is.EqualTo(new TidePhase(1, false)));
        }

        // ---- objects (parsed now, rules later) ----

        const string ObjectsLevel = "name: T\nphase: 0 up\ngrid:\nS 0 0 0\n0 0 # H\nobjects:\n"; // objects from line 7

        [Test]
        public void Objects_AreParsed()
        {
            var level = LevelParser.Parse(ObjectsLevel +
                "raft 1,0\npearl 2,0\nzone A: 1,1 0,1\ngate 3,0 zone A\n");
            Assert.That(level.Rafts, Is.EqualTo(new[] { new GridPos(1, 0) }));
            Assert.That(level.Pearls, Is.EqualTo(new[] { new GridPos(2, 0) }));
            Assert.That(level.Zones[0].Name, Is.EqualTo("A"));
            Assert.That(level.Zones[0].Tiles, Is.EqualTo(new[] { new GridPos(1, 1), new GridPos(0, 1) }));
            Assert.That(level.Gates[0].Lever, Is.EqualTo(new GridPos(3, 0)));
            Assert.That(level.Gates[0].ZoneIndex, Is.EqualTo(0));
            Assert.That(level.ZoneIndexAt(new GridPos(0, 1)), Is.EqualTo(0));
            Assert.That(level.ZoneIndexAt(new GridPos(1, 0)), Is.EqualTo(LevelData.NoZone));
        }

        [TestCase("raft 9,0")]
        [TestCase("raft 2,1")]
        [TestCase("raft 1,0\nraft 1,0")]
        [TestCase("gate 1,0 zone B")]
        [TestCase("zone A: 1,1\nzone B: 1,1")]
        [TestCase("boat 1,0")]
        [TestCase("pearl 1;0")]
        public void Objects_InvalidLines_AreRejected(string objects)
        {
            var error = ParseFails(ObjectsLevel + objects + "\n");
            Assert.That(error.LineNumber, Is.GreaterThanOrEqualTo(7), error.Message);
        }

        [Test]
        public void Objects_BeforeGrid_AreRejected()
        {
            Assert.That(ParseFails("name: T\nphase: 0 up\nobjects:\n").LineNumber, Is.EqualTo(3));
        }
    }
}
