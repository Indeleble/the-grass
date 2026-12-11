using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The hash of everything the generation exposes, in a fixed order (ADR-0009 D11). Content is written by the
/// ordinal of its text ID, so the order the data were loaded in does not change it.
/// </summary>
internal static class ValleyHash
{
    public static ulong Of(ValleyContent content)
    {
        var writer = new CanonicalWriter();
        writer.Write(GeneratedMap.GeneratorVersion);
        WriteGround(writer, content);
        WriteWater(writer, content.Water);
        WriteSkeleton(writer, content.Skeleton);
        WritePlants(writer, content);
        writer.WriteCount(content.Relief.Corrections.Count);
        foreach (var row in content.Relief.Corrections)
        {
            writer.Write(row.Cell);
            writer.Write(row.Delta);
            writer.Write((byte)row.Kind);
        }

        return writer.ComputeHash();
    }

    // Heights, forms of the valley and the base of the column.
    private static void WriteGround(CanonicalWriter writer, ValleyContent content)
    {
        var (relief, column) = (content.Relief, content.Column);
        writer.Write(relief.SideCells);
        WriteAll(writer, relief.Heights);
        writer.Write(MemoryMarshal.AsBytes(relief.Forms.AsSpan()));

        var ordinals = Ordinals(writer, column.SubstrateIds);
        foreach (var layer in new[] { column.TopLayer, column.Bottom })
        {
            foreach (var substrate in layer)
            {
                writer.Write((byte)ordinals[substrate]);
            }
        }

        WriteAll(writer, column.BottomTop);
        WriteAll(writer, column.Reference);
    }

    private static void WriteWater(CanonicalWriter writer, StaticWaterMap water)
    {
        foreach (var cells in new[]
        {
            water.Channel, water.Wadis, water.Meanders, water.Pond, water.Entries, water.Exits,
        })
        {
            writer.WriteCount(cells.Length);
            WriteAll(writer, cells);
        }
    }

    // The lines from upstream down, the outcrops and the start point.
    private static void WriteSkeleton(CanonicalWriter writer, MapSkeleton skeleton)
    {
        WriteLine(writer, skeleton.Axis.Line);
        WriteLine(writer, skeleton.Channel.Line);
        writer.WriteCount(skeleton.Wadis.Streams.Count);
        foreach (var stream in skeleton.Wadis.Streams)
        {
            WriteLine(writer, stream.Line);
        }

        writer.WriteCount(skeleton.Outcrops.Count);
        foreach (var outcrop in skeleton.Outcrops)
        {
            writer.Write(outcrop.Volume.CubicCentimetres);
            writer.WriteCount(outcrop.Cells.Count);
            foreach (var (cell, baseHeight) in outcrop.Cells)
            {
                writer.Write(cell);
                writer.Write(baseHeight);
            }
        }

        writer.Write(skeleton.Start.Column);
        writer.Write(skeleton.Start.Row);
        writer.Write(skeleton.Start.OutcropSite.X);
        writer.Write(skeleton.Start.OutcropSite.Z);
    }

    private static void WritePlants(CanonicalWriter writer, ValleyContent content)
    {
        var ordinals = Ordinals(writer, content.SpeciesIds);
        writer.WriteCount(content.Plants.Count);
        foreach (var plant in content.Plants)
        {
            writer.Write(plant.Cell);
            writer.Write(ordinals[plant.Species]);
            writer.Write(plant.AgeYears);
            writer.Write((byte)plant.Set);
        }
    }

    // Writes the IDs in ordinal order and gives, for each index, the place of its ID in that order.
    private static int[] Ordinals(CanonicalWriter writer, IReadOnlyList<string> ids)
    {
        var sorted = ids.Order(StringComparer.Ordinal).ToList();
        writer.WriteCount(sorted.Count);
        sorted.ForEach(writer.Write);
        return [.. ids.Select(id => sorted.IndexOf(id))];
    }

    private static void WriteLine(CanonicalWriter writer, Polyline line)
    {
        writer.WriteCount(line.Count);
        for (var i = 0; i < line.Count; i++)
        {
            writer.Write(line[i].X);
            writer.Write(line[i].Z);
        }
    }

    private static void WriteAll(CanonicalWriter writer, int[] values)
    {
        foreach (var value in values)
        {
            writer.Write(value);
        }
    }
}
