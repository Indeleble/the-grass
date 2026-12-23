using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The hash of what a player saw of the orders to confirm (ADR-0016 D7). The preview computes it over
/// a capture and the owner over the state, with this same function.</summary>
/// <remarks>It holds what rule 4 of the trace tools asks to revalidate: reason, work, cells, materials and
/// walls. Not the preparation of automatic stockpiles, which depends on the stocks.</remarks>
public static class WorkOrderFingerprint
{
    /// <param name="parts">The evaluations of the orders, in the order of the command.</param>
    /// <param name="terrain">The one the evaluations were made on.</param>
    public static PlanFingerprint Of(
        IReadOnlyList<WorkOrderEvaluation> parts, ITerrainReader terrain, IReadOnlyList<Substrate> substrates)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var writer = new CanonicalWriter();
        writer.WriteCount(parts.Count);
        foreach (var part in parts)
        {
            writer.Write(part.Reason.Id);
            writer.Write(part.Work.Milliseconds - part.StockpilePreparation.Milliseconds);
            WriteFootprint(writer, part.Footprint);
            WriteVolumes(writer, part.Segments, terrain, substrates);
            WriteWalls(writer, part.Walls);
        }

        return new PlanFingerprint(writer.ComputeHash());
    }

    private static void WriteFootprint(CanonicalWriter writer, IReadOnlyList<CellIndex> footprint)
    {
        writer.WriteCount(footprint.Count);
        foreach (var cell in footprint)
        {
            writer.Write(cell.Value);
        }
    }

    // The work counts every cut as earth, so only the volumes tell one material from another (ADR-0016 D8).
    private static void WriteVolumes(
        CanonicalWriter writer,
        IReadOnlyList<SegmentDefinition> segments,
        ITerrainReader terrain,
        IReadOnlyList<Substrate> substrates)
    {
        var soil = new SortedDictionary<byte, long>();
        long rock = 0;
        long fill = 0;
        foreach (var segment in segments.Where(segment => segment.Task is SegmentTask.Cut or SegmentTask.Fill))
        {
            var volumes = SegmentVolumes.Of(terrain, substrates, segment.Cells.AsSpan());
            foreach (var material in volumes.Soil)
            {
                soil[material.Substrate] =
                    soil.GetValueOrDefault(material.Substrate) + material.Volume.CubicCentimetres;
            }

            rock += volumes.Rock.CubicCentimetres;
            fill += volumes.Fill.CubicCentimetres;
        }

        writer.WriteCount(soil.Count);
        foreach (var (substrate, cubicCentimetres) in soil)
        {
            writer.Write(substrate);
            writer.Write(cubicCentimetres);
        }

        writer.Write(rock);
        writer.Write(fill);
    }

    private static void WriteWalls(CanonicalWriter writer, IReadOnlyList<PlannedWall> walls)
    {
        writer.WriteCount(walls.Count);
        foreach (var wall in walls)
        {
            writer.Write(wall.Material);
            writer.WriteCount(wall.Sections.Length);
            foreach (var (cell, baseLevel, crown) in wall.Sections)
            {
                writer.Write(cell.Value);
                writer.Write(baseLevel.Units);
                writer.Write(crown.Units);
            }
        }
    }
}
