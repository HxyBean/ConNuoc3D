using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ConNuoc.Core
{
    /// <summary>A level file could not be read. <see cref="LineNumber"/> is 1-based, 0 for whole-file problems.</summary>
    public sealed class LevelParseException : Exception
    {
        public string SourceName { get; }
        public int LineNumber { get; }
        public string Reason { get; }

        public LevelParseException(string sourceName, int lineNumber, string reason)
            : base(lineNumber > 0 ? $"{sourceName} line {lineNumber}: {reason}" : $"{sourceName}: {reason}")
        {
            SourceName = sourceName;
            LineNumber = lineNumber;
            Reason = reason;
        }
    }

    /// <summary>
    /// Reads the text level format of CORE_MECHANICS §12:
    /// <c>name:</c>, <c>phase:</c>, optional <c>par:</c>, <c>grid:</c> rows, then <c>objects:</c> lines.
    /// </summary>
    public static class LevelParser
    {
        public static LevelData Parse(string text, string sourceName = "level") => new Reader(sourceName).Read(text);

        sealed class Reader
        {
            enum Section { Header, Grid, Objects }

            readonly string source;
            readonly HashSet<string> seenKeys = new HashSet<string>();
            Section section = Section.Header;

            string name;
            TidePhase? phase;
            int par;

            readonly List<int[]> rows = new List<int[]>();
            int gridLine;
            GridPos? start;
            GridPos? goal;

            readonly List<GridPos> rafts = new List<GridPos>();
            readonly List<GridPos> pearls = new List<GridPos>();
            readonly List<(GridPos lever, string zone, int line)> gates = new List<(GridPos, string, int)>();
            readonly List<ZoneData> zones = new List<ZoneData>();
            readonly HashSet<GridPos> zoneTiles = new HashSet<GridPos>();

            public Reader(string source) => this.source = source;

            int Width => rows.Count == 0 ? 0 : rows[0].Length;

            public LevelData Read(string text)
            {
                var lines = SplitLines(text);
                for (int i = 0; i < lines.Length; i++) ReadLine(lines[i].Trim(), i + 1);
                return Build();
            }

            static string[] SplitLines(string text) =>
                (text ?? string.Empty).TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            static string[] Tokens(string text) => text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

            LevelParseException Error(int line, string reason) => new LevelParseException(source, line, reason);

            void ReadLine(string line, int n)
            {
                if (line.Length == 0) return;
                if (section == Section.Objects) ReadObject(line, n);
                else if (section == Section.Grid && line.IndexOf(':') < 0) ReadGridRow(line, n);
                else ReadKey(line, n);
            }

            // ---- header keys ----

            void ReadKey(string line, int n)
            {
                int colon = line.IndexOf(':');
                if (colon < 0) throw Error(n, $"expected 'key: value', got \"{line}\"");
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();
                if (!seenKeys.Add(key)) throw Error(n, $"'{key}:' appears twice");
                if (section == Section.Grid) section = Section.Header; // any key closes the grid
                ApplyKey(key, value, n);
            }

            void ApplyKey(string key, string value, int n)
            {
                switch (key)
                {
                    case "name": name = RequireValue(key, value, n); break;
                    case "phase": phase = ParsePhase(value, n); break;
                    case "par": par = ParsePar(value, n); break;
                    case "grid": BeginGrid(value, n); break;
                    case "objects": BeginObjects(value, n); break;
                    default: throw Error(n, $"unknown key '{key}:' (expected name, phase, par, grid or objects)");
                }
            }

            string RequireValue(string key, string value, int n)
            {
                if (value.Length == 0) throw Error(n, $"'{key}:' needs a value");
                return value;
            }

            TidePhase ParsePhase(string value, int n)
            {
                var parts = Tokens(value);
                if (parts.Length != 2 || !TryParseInt(parts[0], out int level)
                    || level < TidePhase.Lowest || level > TidePhase.Highest)
                    throw Error(n, $"expected 'phase: <0-3> <up|down>', got \"{value}\"");
                string dir = parts[1].ToLowerInvariant();
                if (dir != "up" && dir != "down")
                    throw Error(n, $"phase direction must be 'up' or 'down', got \"{parts[1]}\"");
                return new TidePhase(level, dir == "up");
            }

            int ParsePar(string value, int n)
            {
                if (!TryParseInt(value, out int result))
                    throw Error(n, $"par must be a whole number >= 0, got \"{value}\"");
                return result;
            }

            static bool TryParseInt(string text, out int value) =>
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

            void BeginGrid(string value, int n)
            {
                if (value.Length > 0) throw Error(n, "'grid:' takes no value; put the rows on the following lines");
                section = Section.Grid;
                gridLine = n;
            }

            void BeginObjects(string value, int n)
            {
                if (value.Length > 0) throw Error(n, "'objects:' takes no value; put one object per line below it");
                if (rows.Count == 0) throw Error(n, "'objects:' must come after the grid");
                section = Section.Objects;
            }

            // ---- grid ----

            void ReadGridRow(string line, int n)
            {
                var cells = Tokens(line);
                if (cells.Length > LevelData.MaxWidth)
                    throw Error(n, $"grid row is {cells.Length} columns wide; the portrait limit is {LevelData.MaxWidth}");
                if (rows.Count == LevelData.MaxHeight)
                    throw Error(n, $"grid has more than {LevelData.MaxHeight} rows; the portrait limit is {LevelData.MaxHeight}");
                if (rows.Count > 0 && cells.Length != Width)
                    throw Error(n, $"grid row has {cells.Length} columns but the first row has {Width}");

                var row = new int[cells.Length];
                for (int x = 0; x < cells.Length; x++) row[x] = ReadCell(cells[x], new GridPos(x, rows.Count), n);
                rows.Add(row);
            }

            int ReadCell(string cell, GridPos pos, int n)
            {
                if (cell.Length != 1)
                    throw Error(n, $"column {pos.X + 1}: \"{cell}\" is not a tile (tiles are single characters separated by spaces)");
                char c = cell[0];
                if (c >= '0' && c <= '4') return c - '0';
                switch (c)
                {
                    case '#': return LevelData.Wall;
                    case 'S': start = PlaceOnce(start, pos, 'S', n); return LevelData.RockHeight;
                    case 'H': goal = PlaceOnce(goal, pos, 'H', n); return LevelData.RockHeight;
                    default: throw Error(n, $"column {pos.X + 1}: unknown tile '{c}' (use 0-4, #, S or H)");
                }
            }

            GridPos PlaceOnce(GridPos? existing, GridPos pos, char symbol, int n)
            {
                if (existing.HasValue) throw Error(n, $"second '{symbol}' at {pos}; the first is at {existing.Value}");
                return pos;
            }

            // ---- objects ----

            void ReadObject(string line, int n)
            {
                var parts = Tokens(line);
                switch (parts[0].ToLowerInvariant())
                {
                    case "raft": AddUnique(rafts, ReadSingleTile(parts, "raft x,y", n), "raft", n); break;
                    case "pearl": AddUnique(pearls, ReadSingleTile(parts, "pearl x,y", n), "pearl", n); break;
                    case "gate": ReadGate(parts, n); break;
                    case "zone": ReadZone(line, n); break;
                    default: throw Error(n, $"unknown object '{parts[0]}' (expected raft, gate, zone or pearl)");
                }
            }

            GridPos ReadSingleTile(string[] parts, string usage, int n)
            {
                if (parts.Length != 2) throw Error(n, $"expected '{usage}'");
                return ReadTile(parts[1], n);
            }

            void AddUnique(List<GridPos> list, GridPos pos, string what, int n)
            {
                if (list.Contains(pos)) throw Error(n, $"two {what}s on tile {pos}");
                list.Add(pos);
            }

            void ReadGate(string[] parts, int n)
            {
                if (parts.Length != 4 || parts[2].ToLowerInvariant() != "zone")
                    throw Error(n, "expected 'gate x,y zone A'");
                var lever = ReadTile(parts[1], n);
                if (gates.Any(g => g.lever == lever)) throw Error(n, $"two gates on tile {lever}");
                gates.Add((lever, parts[3], n));
            }

            void ReadZone(string line, int n)
            {
                int colon = line.IndexOf(':');
                var head = Tokens(colon < 0 ? line : line.Substring(0, colon));
                if (colon < 0 || head.Length != 2) throw Error(n, "expected 'zone A: x1,y1 x2,y2 ...'");
                string zoneName = head[1];
                if (zones.Any(z => z.Name == zoneName)) throw Error(n, $"zone {zoneName} is defined twice");

                var tiles = Tokens(line.Substring(colon + 1)).Select(t => ReadZoneTile(t, zoneName, n)).ToList();
                if (tiles.Count == 0) throw Error(n, $"zone {zoneName} lists no tiles");
                zones.Add(new ZoneData(zoneName, tiles));
            }

            GridPos ReadZoneTile(string token, string zoneName, int n)
            {
                var tile = ReadTile(token, n);
                if (!zoneTiles.Add(tile)) throw Error(n, $"tile {tile} in zone {zoneName} already belongs to a zone");
                return tile;
            }

            GridPos ReadTile(string token, int n)
            {
                var xy = token.Split(',');
                if (xy.Length != 2 || !TryParseInt(xy[0], out int x) || !TryParseInt(xy[1], out int y))
                    throw Error(n, $"\"{token}\" is not a tile coordinate 'x,y'");
                var pos = new GridPos(x, y);
                if (x >= Width || y >= rows.Count)
                    throw Error(n, $"tile {pos} is outside the {Width}x{rows.Count} grid");
                if (rows[y][x] == LevelData.Wall) throw Error(n, $"tile {pos} is a wall '#'");
                return pos;
            }

            // ---- result ----

            LevelData Build()
            {
                if (name == null) throw Error(0, "missing 'name:'");
                if (phase == null) throw Error(0, "missing 'phase:'");
                if (rows.Count == 0) throw Error(gridLine, "the grid has no rows");
                if (start == null) throw Error(gridLine, "the grid has no start tile 'S'");
                if (goal == null) throw Error(gridLine, "the grid has no lighthouse tile 'H'");

                var gateData = gates.Select(g => new GateData(g.lever, g.zone, ZoneIndexOf(g.zone, g.line))).ToList();
                var heights = rows.SelectMany(r => r).ToArray();
                return new LevelData(name, Width, rows.Count, heights, start.Value, goal.Value, phase.Value, par,
                    rafts, pearls, gateData, zones);
            }

            int ZoneIndexOf(string zoneName, int n)
            {
                int index = zones.FindIndex(z => z.Name == zoneName);
                if (index < 0) throw Error(n, $"gate controls zone {zoneName}, but no 'zone {zoneName}:' line defines it");
                return index;
            }
        }
    }
}
