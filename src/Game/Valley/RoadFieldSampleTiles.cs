#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Game.Valley;

/// <summary>
/// A fixed set of road tiles to see the shader of the roads before the game has any (story 023b-2): with
/// <c>--road-field-sample</c> on the command line, writes them near the centre of the map and prints where each one is.
/// Only in editor and Debug builds; its sizes are those of the sample, not of the game.
/// </summary>
internal static class RoadFieldSampleTiles
{
    private const string Argument = "--road-field-sample";
    private const int RoadWidthMm = 3000;
    private const int PathWidthMm = 1500;
    // Side of the square of one substrate that a sample of its own needs, and how far from the centre it is looked for.
    private const int PatchSideCells = 8;
    private const int ChunkSideCells = 16;

    public static bool IsRequested() =>
        Array.IndexOf(OS.GetCmdlineArgs(), Argument) >= 0 || Array.IndexOf(OS.GetCmdlineUserArgs(), Argument) >= 0;

    public static void Write(
        IRoadFieldTarget target, TerrainRoadSource roads, TerrainHeightLayout layout, TerrainColourFeed colours,
        IReadOnlyList<string> substrateIds)
    {
        var sections = CentralSections(layout);
        AddOnePerSubstrate(sections, layout, colours.Substrate, substrateIds);
        var written = WriteTiles(target, roads.Field, layout, sections);
        target.CommitTiles();
        GD.Print($"road field sample: {sections.Count} sections, {written} tiles");
    }

    // Everything is placed from a corner of chunks next to the centre of the map, so that the diagonal crosses borders.
    private static List<RoadFieldSection> CentralSections(TerrainHeightLayout layout)
    {
        var chunkMm = (int)Math.Round(layout.ChunkSideCells * (double)layout.CellSideMetres * 1000);
        var x = layout.WidthCells / layout.ChunkSideCells / 2 * chunkMm;
        var z = layout.HeightCells / layout.ChunkSideCells / 2 * chunkMm;
        Print("corner of chunks", x, z);
        // The north edge of the straight road falls at z + 10.25 m, between two samples.
        var straightZ = z + 10250 + (RoadWidthMm / 2);
        Print("straight built road, north edge", x, z + 10250);

        return
        [
            Section(1, RoadWidthMm, RoadFieldKind.Built, (x - 24000, straightZ), (x + 24000, straightZ)),
            Section(2, RoadWidthMm, RoadFieldKind.Built, (x - 20000, z - 30000), (x + 20000, z - 2000)),
            Section(3, PathWidthMm, RoadFieldKind.Built, (x - 16000, z + 24000), (x, z + 32000)),
            Section(4, PathWidthMm, RoadFieldKind.Built, (x, z + 32000), (x + 16000, z + 24000)),
            Section(5, PathWidthMm, RoadFieldKind.Built, (x, z + 32000), (x, z + 48000)),
            Section(6, RoadWidthMm, RoadFieldKind.InWorks, (x + 24000, straightZ), (x + 48000, straightZ)),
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

            var cellMm = (int)Math.Round((double)layout.CellSideMetres * 1000);
            var x = cell.X * cellMm;
            var z = cell.Z * cellMm;
            var length = PatchSideCells * cellMm;
            var built = z + (length / 4);
            var inWorks = z + (length * 3 / 4);
            sections.Add(Section(100 + (2 * id), RoadWidthMm, RoadFieldKind.Built, (x, built), (x + length, built)));
            sections.Add(Section(101 + (2 * id), RoadWidthMm, RoadFieldKind.InWorks, (x, inWorks), (x + length, inWorks)));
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
                var chunk = substrate.Chunk((z / ChunkSideCells * chunksX) + (x / ChunkSideCells));
                if (chunk[(z % ChunkSideCells * ChunkSideCells) + (x % ChunkSideCells)] != id)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static int WriteTiles(
        IRoadFieldTarget target, RoadFieldSettings field, TerrainHeightLayout layout, List<RoadFieldSection> sections)
    {
        var chunksX = layout.WidthCells / layout.ChunkSideCells;
        var chunksZ = layout.HeightCells / layout.ChunkSideCells;
        var written = 0;
        for (var z = 0; z < chunksZ; z++)
        {
            for (var x = 0; x < chunksX; x++)
            {
                if (RoadFieldTile.Generate(field, x, z, sections) is { } tile)
                {
                    target.WriteTile((z * chunksX) + x, tile);
                    written++;
                }
            }
        }

        return written;
    }

    private static RoadFieldSection Section(
        long id, int widthMm, RoadFieldKind kind, (int X, int Z) start, (int X, int Z) end) =>
        new(id, widthMm, kind, [new Mm2(start.X, start.Z), new Mm2(end.X, end.Z)]);

    private static void Print(string what, int xMm, int zMm) => GD.Print(string.Create(
        CultureInfo.InvariantCulture, $"road field sample: {what} at x {xMm / 1000.0} m, z {zMm / 1000.0} m"));
}
#endif
