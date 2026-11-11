using System.Collections.Generic;
using System.Text;

namespace ConNuoc.Core
{
    public enum IssueSeverity { Warning, Error }

    public readonly struct LevelIssue
    {
        public readonly IssueSeverity Severity;
        public readonly string Message;

        /// <summary>1-based line in the level file, 0 when the issue is about the whole level.</summary>
        public readonly int Line;

        public LevelIssue(IssueSeverity severity, string message, int line = 0)
        {
            Severity = severity;
            Message = message;
            Line = line;
        }

        public override string ToString() => Line > 0 ? $"dòng {Line}: {Message}" : Message;
    }

    /// <summary>Everything the Level Checker shows for one level file.</summary>
    public sealed class LevelReport
    {
        public string Source { get; }

        /// <summary>Null when the file could not be parsed.</summary>
        public LevelData Level { get; }

        /// <summary>Null when the file could not be parsed.</summary>
        public SolverResult Result { get; }

        public IReadOnlyList<LevelIssue> Issues { get; }

        public LevelReport(string source, LevelData level, SolverResult result, IReadOnlyList<LevelIssue> issues)
        {
            Source = source;
            Level = level;
            Result = result;
            Issues = issues;
        }

        public bool Parsed => Level != null;
        public bool Solved => Result != null && Result.Solved;
        public int DeclaredPar => Level?.Par ?? 0;
        public int SolverPar => Solved ? Result.Par : -1;

        public bool HasErrors => HasAny(IssueSeverity.Error);
        public bool HasWarnings => HasAny(IssueSeverity.Warning);

        /// <summary>The Solver's shortest solution as letters (U D L R W), as in the action log.</summary>
        public string SolutionText
        {
            get
            {
                if (!Solved) return string.Empty;
                var sb = new StringBuilder();
                var log = new ActionLog();
                foreach (var action in Result.Solution) log.Append(action);
                sb.Append(log.Serialize());
                return sb.ToString();
            }
        }

        bool HasAny(IssueSeverity severity)
        {
            foreach (var issue in Issues)
                if (issue.Severity == severity) return true;
            return false;
        }
    }

    /// <summary>
    /// Checks a level file the way a designer needs: does it parse (with the line of any error, including
    /// the 7×11 portrait limit), can it be won, and does the declared par match the Solver's.
    /// Pure, so the editor window and the tests share it.
    /// </summary>
    public static class LevelChecker
    {
        public static LevelReport Check(string text, string source, int stateLimit = Solver.DefaultStateLimit)
        {
            LevelData level;
            try
            {
                level = LevelParser.Parse(text, source);
            }
            catch (LevelParseException e)
            {
                var parseIssue = new LevelIssue(IssueSeverity.Error, e.Reason, e.LineNumber);
                return new LevelReport(source, null, null, new[] { parseIssue });
            }

            var result = Solver.Solve(level, stateLimit);
            return new LevelReport(source, level, result, IssuesFor(level, result));
        }

        static List<LevelIssue> IssuesFor(LevelData level, SolverResult result)
        {
            var issues = new List<LevelIssue>();
            if (result.HitStateLimit)
                issues.Add(new LevelIssue(IssueSeverity.Error,
                    $"Solver dừng ở giới hạn {result.StatesExplored} trạng thái: chưa biết màn có giải được không"));
            else if (!result.Solved)
                issues.Add(new LevelIssue(IssueSeverity.Error, "Không giải được: không có cách nào tới hải đăng"));
            else if (level.Par <= 0)
                issues.Add(new LevelIssue(IssueSeverity.Warning, $"Chưa ghi par (Solver tìm được {result.Par})"));
            else if (level.Par != result.Par)
                issues.Add(new LevelIssue(IssueSeverity.Error,
                    $"Par ghi trong file là {level.Par} nhưng Solver tìm được {result.Par}"));
            return issues;
        }
    }

    /// <summary>Small edits to level file text that keep everything else exactly as written.</summary>
    public static class LevelText
    {
        /// <summary>Sets <c>par: N</c>: replaces an existing par line, otherwise inserts one after the phase line.</summary>
        public static string WithPar(string text, int par)
        {
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            var lines = new List<string>(text.Replace("\r\n", "\n").Split('\n'));
            string parLine = $"par: {par}";

            int existing = lines.FindIndex(l => IsKey(l, "par"));
            if (existing >= 0) lines[existing] = parLine;
            else lines.Insert(InsertAt(lines), parLine);
            return string.Join(newline, lines);
        }

        static int InsertAt(List<string> lines)
        {
            int phase = lines.FindIndex(l => IsKey(l, "phase"));
            if (phase >= 0) return phase + 1;
            int grid = lines.FindIndex(l => IsKey(l, "grid"));
            return grid >= 0 ? grid : lines.Count;
        }

        static bool IsKey(string line, string key)
        {
            string trimmed = line.Trim().TrimStart('﻿');
            int colon = trimmed.IndexOf(':');
            return colon > 0 && trimmed.Substring(0, colon).Trim().ToLowerInvariant() == key;
        }
    }
}
