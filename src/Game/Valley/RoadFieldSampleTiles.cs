#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>
/// A fixed set of road tiles to see the shader of the roads before the game has any (story 023b-2): with
/// <c>--road-field-sample</c> on the command line, writes them near the centre of the map and prints where each one is.
/// Only in editor and Debug builds; its sizes are those of the sample, not of the game.
/// </summary>
internal static partial class RoadFieldSampleTiles
{
    private const string Argument = "--road-field-sample";
    private const int RoadWidthMm = 3000;
    private const int PathWidthMm = 1500;
    // Side of the square of one substrate that a sample of its own needs, and how far from the centre it is looked for.
    private const int PatchSideCells = 8;
    private const int MillimetresPerMetre = 1000;

    public static bool IsRequested() => IsOnCommandLine(Argument);

    private static bool IsOnCommandLine(string argument) =>
        Array.IndexOf(OS.GetCmdlineArgs(), argument) >= 0 || Array.IndexOf(OS.GetCmdlineUserArgs(), argument) >= 0;

    /// <returns>The chunks that got a tile.</returns>
    public static IReadOnlyList<int> Write(
        IRoadFieldTarget target, TerrainRoadSource roads, TerrainHeightLayout layout, TerrainColourFeed colours,
        IReadOnlyList<string> substrateIds)
    {
        var sections = CentralSections(layout, roads.Field.ChunkSideMm);
        AddOnePerSubstrate(sections, layout, colours.Substrate, substrateIds);
        var written = WriteTiles(target, roads.Field, layout, sections);
        target.CommitTiles();
        GD.Print($"road field sample: {sections.Count} sections, {written.Count} tiles");
        return written;
    }

    // Everything is placed from a corner of chunks next to the centre of the map, so that the diagonal crosses borders.
    private static List<RoadFieldSection> CentralSections(TerrainHeightLayout layout, int chunkMm)
    {
        var x = layout.WidthCells / layout.ChunkSideCells / 2 * chunkMm;
        var z = layout.HeightCells / layout.ChunkSideCells / 2 * chunkMm;
        Print("corner of chunks", x, z);
        // The north edge of the straight road falls at z + 10.25 m, between two samples.
        var straightZ = z + 10250 + (RoadWidthMm / 2);
        Print("straight built road, north edge", x, z + 10250);

        return
        [
            RoadFieldSection.Straight(1, RoadWidthMm, RoadFieldKind.Built, (x - 24000, straightZ), (x + 24000, straightZ)),
            RoadFieldSection.Straight(2, RoadWidthMm, RoadFieldKind.Built, (x - 20000, z - 30000), (x + 20000, z - 2000)),
            RoadFieldSection.Straight(3, PathWidthMm, RoadFieldKind.Built, (x - 16000, z + 24000), (x, z + 32000)),
            RoadFieldSection.Straight(4, PathWidthMm, RoadFieldKind.Built, (x, z + 32000), (x + 16000, z + 24000)),
            RoadFieldSection.Straight(5, PathWidthMm, RoadFieldKind.Built, (x, z + 32000), (x, z + 48000)),
            RoadFieldSection.Straight(6, RoadWidthMm, RoadFieldKind.InWorks, (x + 24000, straightZ), (x + 48000, straightZ)),
            // Clay is only a narrow ring round a pond in the development seed: no patch holds a sample of its own, so
            // a built road and one in works cross its dry part.
            RoadFieldSection.Straight(7, RoadWidthMm, RoadFieldKind.Built, (x + 45500, z + 81700), (x + 58400, z + 91100)),
            RoadFieldSection.Straight(8, RoadWidthMm, RoadFieldKind.InWorks, (x + 49000, z + 76800), (x + 61900, z + 86200)),
        ];
    }

    // A built road and, next to it, one in works over the nearest patch of each substrate.
    private static void AddOnePerSubstrate(
        List<RoadFieldSection> sections, TerrainHeightLayout layout, MirrorLayer<byte> substrate, IReadOnlyList<string> ids)
    {
        for (var id = 0; id < ids.Count; id++)
        {
            if (NearestPatch(layout, substrate, id) is not { } cell)
            {
                GD.Print($"road field sample: no patch of {ids[id]}");
                continue;
            }

            var cellMm = (int)Math.Round((double)layout.CellSideMetres * MillimetresPerMetre);
            var x = cell.X * cellMm;
            var z = cell.Z * cellMm;
            var length = PatchSideCells * cellMm;
            var built = z + (length / 4);
            var inWorks = z + (length * 3 / 4);
            sections.Add(RoadFieldSection.Straight(100 + (2 * id), RoadWidthMm, RoadFieldKind.Built, (x, built), (x + length, built)));
            sections.Add(RoadFieldSection.Straight(101 + (2 * id), RoadWidthMm, RoadFieldKind.InWorks, (x, inWorks), (x + length, inWorks)));
            Print($"patch of {ids[id]}, centre", x + (length / 2), z + (length / 2));
        }
    }

    private static (int X, int Z)? NearestPatch(TerrainHeightLayout layout, MirrorLayer<byte> substrate, int id)
    {
        (int X, int Z)? best = null;
        var bestDistance = long.MaxValue;
        for (var z = 0; z + PatchSideCells <= layout.HeightCells; z += PatchSideCells)
        {
            for (var x = 0; x + PatchSideCells <= layout.WidthCells; x += PatchSideCells)
            {
                long dx = x - (layout.WidthCells / 2), dz = z - (layout.HeightCells / 2);
                var distance = (dx * dx) + (dz * dz);
                if (distance < bestDistance && IsAll(layout, substrate, (x, z), id))
                {
                    (best, bestDistance) = ((x, z), distance);
                }
            }
        }

        return best;
    }

    private static bool IsAll(TerrainHeightLayout layout, MirrorLayer<byte> substrate, (int X, int Z) corner, int id)
    {
        var chunksX = layout.WidthCells / layout.ChunkSideCells;
        for (var z = corner.Z; z < corner.Z + PatchSideCells; z++)
        {
            for (var x = corner.X; x < corner.X + PatchSideCells; x++)
            {
                var side = layout.ChunkSideCells;
                var chunk = substrate.Chunk((z / side * chunksX) + (x / side));
                if (chunk[(z % side * side) + (x % side)] != id)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static List<int> WriteTiles(
        IRoadFieldTarget target, RoadFieldSettings field, TerrainHeightLayout layout, List<RoadFieldSection> sections)
    {
        var chunksX = layout.WidthCells / layout.ChunkSideCells;
        var chunksZ = layout.HeightCells / layout.ChunkSideCells;
        var written = new List<int>();
        for (var z = 0; z < chunksZ; z++)
        {
            for (var x = 0; x < chunksX; x++)
            {
                if (RoadFieldTile.Generate(field, x, z, sections) is { } tile)
                {
                    target.WriteTile((z * chunksX) + x, tile);
                    written.Add((z * chunksX) + x);
                }
            }
        }

        return written;
    }

    private static void Print(string what, int xMm, int zMm) => GD.Print(string.Create(
        CultureInfo.InvariantCulture, $"road field sample: {what} at x {xMm / (double)MillimetresPerMetre} m, z {zMm / (double)MillimetresPerMetre} m"));

    /// <summary>
    /// With <c>--road-field-sample-gpu</c> too: prints the GPU time of the whole frame from the first camera of the
    /// game (at its initial distance) with the tiles and again without them, then quits (CA-H023b2-8).
    /// </summary>
    public sealed partial class GpuMeter : Node
    {
        private const string MeterArgument = "--road-field-sample-gpu";
        private const int WarmUpFrames = 600;
        private const int MeasuredFrames = 600;

        private readonly double[] _times = new double[MeasuredFrames];
        private IRoadFieldTarget? _target;
        private IReadOnlyList<int> _chunks = [];
        private Rid _viewport;
        private int _frame;

        public static bool IsRequested() => IsOnCommandLine(MeterArgument);

        public void Attach(IRoadFieldTarget target, IReadOnlyList<int> chunks) => (_target, _chunks) = (target, chunks);

        public override void _Ready()
        {
            _viewport = GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(_viewport, true);
        }

        public override void _Process(double delta)
        {
            var sample = _frame++ - WarmUpFrames;
            if (sample < 0)
            {
                return;
            }

            _times[sample] = RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport);
            if (sample < MeasuredFrames - 1)
            {
                return;
            }

            Report();
            if (_chunks.Count == 0)
            {
                GetTree().Quit();
                return;
            }

            foreach (var chunk in _chunks)
            {
                _target!.RemoveTile(chunk);
            }

            _target!.CommitTiles();
            _chunks = [];
            _frame = 0;
        }

        private void Report()
        {
            Array.Sort(_times);
            var label = _chunks.Count > 0 ? "with roads" : "without roads";
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"road field sample: GPU {label}: median {_times[MeasuredFrames / 2]:F3} ms, p99 {_times[MeasuredFrames * 99 / 100]:F3} ms at {GetViewport().GetVisibleRect().Size}"));
        }
    }
}
#endif
