using System.Collections.Generic;
using System.Linq;
using ConNuoc.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.Tests
{
    /// <summary>The Level Checker's rules, the par writer, and a guard that every level file in the project is sound.</summary>
    public class LevelCheckerTests
    {
        const string Head = "name: T\nphase: 0 up\n";

        [Test]
        public void Level04_IsClean()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(TestLevels.Level04Path);
            var report = LevelChecker.Check(asset.text, asset.name);
            Assert.That(report.Issues, Is.Empty);
            Assert.That(report.SolverPar, Is.EqualTo(9));
            Assert.That(report.SolutionText, Is.EqualTo("DDRWRRRUU"));
        }

        [Test]
        public void ParseError_IsReportedWithItsLine()
        {
            var report = LevelChecker.Check(Head + "grid:\nS 0 0 0 0 0 0 H\n", "wide");
            Assert.That(report.Parsed, Is.False);
            Assert.That(report.HasErrors, Is.True);
            Assert.That(report.Issues[0].Line, Is.EqualTo(4));
            Assert.That(report.Issues[0].Message, Does.Contain("8 columns"));
        }

        [Test]
        public void UnsolvableLevel_IsAnError()
        {
            var report = LevelChecker.Check(Head + "grid:\nS # H\n", "walled");
            Assert.That(report.Solved, Is.False);
            Assert.That(report.HasErrors, Is.True);
        }

        [Test]
        public void MissingPar_IsAWarningThatNamesTheSolverPar()
        {
            var report = LevelChecker.Check(Head + "grid:\nS 4 H\n", "nopar");
            Assert.That(report.HasErrors, Is.False);
            Assert.That(report.HasWarnings, Is.True);
            Assert.That(report.Issues[0].Message, Does.Contain("2"));
        }

        [Test]
        public void WrongPar_IsAnError()
        {
            var report = LevelChecker.Check(Head + "par: 5\ngrid:\nS 4 H\n", "wrongpar");
            Assert.That(report.HasErrors, Is.True);
            Assert.That(report.SolverPar, Is.EqualTo(2));
        }

        [Test]
        public void StateLimit_IsReportedAsUnknown_NotAsUnsolvable()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(TestLevels.Level04Path);
            var report = LevelChecker.Check(asset.text, asset.name, stateLimit: 3);
            Assert.That(report.Result.HitStateLimit, Is.True);
            Assert.That(report.Issues[0].Message, Does.Contain("giới hạn"));
        }

        // ---- writing par into the file text ----

        [Test]
        public void WithPar_ReplacesAnExistingParLine()
        {
            string text = "name: T\nphase: 0 up\npar: 5\ngrid:\nS 4 H\nobjects:\n";
            Assert.That(LevelText.WithPar(text, 2), Is.EqualTo("name: T\nphase: 0 up\npar: 2\ngrid:\nS 4 H\nobjects:\n"));
        }

        [Test]
        public void WithPar_InsertsAfterThePhaseLine_AndKeepsWindowsLineEndings()
        {
            string text = "name: T\r\nphase: 0 up\r\ngrid:\r\nS 4 H\r\n";
            string result = LevelText.WithPar(text, 2);
            Assert.That(result, Is.EqualTo("name: T\r\nphase: 0 up\r\npar: 2\r\ngrid:\r\nS 4 H\r\n"));
            Assert.That(LevelParser.Parse(result).Par, Is.EqualTo(2));
        }

        // ---- guard over the real level files ----

        static IEnumerable<string> AllLevelPaths() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Levels" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".txt"));

        [Test]
        public void EveryLevelFile_ParsesIsSolvableAndHasTheRightPar()
        {
            var problems = new List<string>();
            foreach (string path in AllLevelPaths())
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                var report = LevelChecker.Check(asset.text, asset.name);
                foreach (var issue in report.Issues.Where(i => i.Severity == IssueSeverity.Error))
                    problems.Add($"{path}: {issue}");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
    }
}
