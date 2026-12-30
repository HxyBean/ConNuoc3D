using System;
using System.Collections.Generic;

namespace ConNuoc.Core
{
    /// <summary>A lever at a tile that controls one zone (CORE_MECHANICS §7). Rules come later.</summary>
    public sealed class GateData
    {
        public GridPos Lever { get; }
        public string ZoneName { get; }
        public int ZoneIndex { get; }

        public GateData(GridPos lever, string zoneName, int zoneIndex)
        {
            Lever = lever;
            ZoneName = zoneName;
            ZoneIndex = zoneIndex;
        }
    }

    /// <summary>A named set of tiles whose water a gate can lock (§7).</summary>
    public sealed class ZoneData
    {
        public string Name { get; }
        public IReadOnlyList<GridPos> Tiles { get; }

        public ZoneData(string name, IReadOnlyList<GridPos> tiles)
        {
            Name = name;
            Tiles = tiles;
        }
    }

    /// <summary>
    /// Immutable description of one level: the static board plus where movable things start.
    /// Built by <see cref="LevelParser"/>.
    /// </summary>
    public sealed class LevelData
    {
        public const int MaxWidth = 7;
        public const int MaxHeight = 11;

        /// <summary>Height of rock '4', start 'S' and lighthouse 'H': above the highest tide, never floods.</summary>
        public const int RockHeight = 4;

        /// <summary>Height value used for wall '#': not walkable, never floods.</summary>
        public const int Wall = -1;

        public const int NoZone = -1;

        readonly int[] heights;
        readonly int[] zoneIndexByTile;

        public string Name { get; }
        public int Width { get; }
        public int Height { get; }
        public GridPos Start { get; }
        public GridPos Goal { get; }
        public TidePhase StartPhase { get; }

        /// <summary>Designer-declared par; 0 when the file gives none (the Solver computes it).</summary>
        public int Par { get; }

        public IReadOnlyList<GridPos> Rafts { get; }
        public IReadOnlyList<GridPos> Pearls { get; }
        public IReadOnlyList<GateData> Gates { get; }
        public IReadOnlyList<ZoneData> Zones { get; }

        public LevelData(
            string name, int width, int height, int[] heights,
            GridPos start, GridPos goal, TidePhase startPhase, int par,
            IReadOnlyList<GridPos> rafts, IReadOnlyList<GridPos> pearls,
            IReadOnlyList<GateData> gates, IReadOnlyList<ZoneData> zones)
        {
            if (heights.Length != width * height)
                throw new ArgumentException("Height array does not match the grid size.", nameof(heights));
            Name = name;
            Width = width;
            Height = height;
            this.heights = (int[])heights.Clone();
            Start = start;
            Goal = goal;
            StartPhase = startPhase;
            Par = par;
            Rafts = rafts ?? Array.Empty<GridPos>();
            Pearls = pearls ?? Array.Empty<GridPos>();
            Gates = gates ?? Array.Empty<GateData>();
            Zones = zones ?? Array.Empty<ZoneData>();
            zoneIndexByTile = BuildZoneLookup();
        }

        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public int HeightAt(GridPos p) => heights[Index(p)];

        public bool IsWall(GridPos p) => HeightAt(p) == Wall;

        /// <summary>Inside the grid and not a wall. Says nothing about water.</summary>
        public bool IsWalkable(GridPos p) => InBounds(p) && !IsWall(p);

        public const int NoGate = -1;

        /// <summary>Index into <see cref="Gates"/> of the lever on <paramref name="tile"/>, or <see cref="NoGate"/>.</summary>
        public int GateAt(GridPos tile)
        {
            for (int i = 0; i < Gates.Count; i++)
                if (Gates[i].Lever == tile) return i;
            return NoGate;
        }

        /// <summary>Index into <see cref="Zones"/>, or <see cref="NoZone"/>.</summary>
        public int ZoneIndexAt(GridPos p) => zoneIndexByTile[Index(p)];

        int Index(GridPos p) => p.Y * Width + p.X;

        int[] BuildZoneLookup()
        {
            var lookup = new int[heights.Length];
            for (int i = 0; i < lookup.Length; i++) lookup[i] = NoZone;
            for (int z = 0; z < Zones.Count; z++)
                foreach (var tile in Zones[z].Tiles)
                    lookup[Index(tile)] = z;
            return lookup;
        }
    }
}
