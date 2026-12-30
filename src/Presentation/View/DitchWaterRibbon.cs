using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>A vertex of the ribbon of water of a ditch.</summary>
/// <param name="Point">On the map; the height is the level of the water, which is not of the mesh.</param>
/// <param name="CellFrom">The cell of the chain it lies after, by its index on the map.</param>
/// <param name="CellTo">The next cell of the chain.</param>
/// <param name="Weight">How far it lies from the first towards the second, from 0 to 1.</param>
/// <param name="Draws">False where the ribbon of another ditch draws the water of that place.</param>
public readonly record struct DitchRibbonVertex(WorldPoint Point, int CellFrom, int CellTo, float Weight, bool Draws);

/// <summary>
/// The mesh of the water of the ditches in one chunk. Each stretch has four vertices of its own, left and right of its
/// start and then of its end, and two triangles, clockwise seen from above.
/// </summary>
public sealed record DitchWaterRibbon(IReadOnlyList<DitchRibbonVertex> Vertices, IReadOnlyList<int> Indices);

/// <summary>A stretch of the ribbon of one ditch, between two sections, and the chunk that holds it.</summary>
internal readonly record struct DitchRibbonStretch(
    int Chunk, DitchRibbonVertex LeftFrom, DitchRibbonVertex RightFrom, DitchRibbonVertex LeftTo,
    DitchRibbonVertex RightTo);

/// <summary>
/// Cuts the ribbon of a ditch in stretches. It is a little wider than the mouth, where the bank meets the ground, so
/// that the shape of the ditch trims the water and the mesh does not.
/// </summary>
internal sealed class DitchRibbonCutter(DugFieldSettings settings, TerrainHeightSampler ground)
{
    // Technical values, not of the design: how often the width follows the ground, and how close two sections may lie.
    private const double SectionStepMm = 1_000;
    private const double SameSectionMm = 1;

    // Unit conversions.
    private const double MmPerMetre = 1_000;

    private readonly DugBank _bank = DugBank.Of(settings);
    private readonly TerrainHeightLayout _layout = ground.Layout;

    private double CellMm => _layout.CellSideMetres * MmPerMetre;

    private double ChunkMm => _layout.ChunkSideCells * CellMm;

    /// <param name="line">The ditch to cut.</param>
    /// <param name="first">The ditches that draw where they cross it: those of a lower id.</param>
    public IEnumerable<DitchRibbonStretch> Cut(DitchRibbonLine line, IReadOnlyList<DitchRibbonLine> first)
    {
        var (start, end) = Reach(line);
        if (end - start <= SameSectionMm)
        {
            yield break;
        }

        var near = first.Where(line.Meets).ToList();
        var sections = Edges(line, Lengths(line, near, start, end));
        for (var i = 1; i < sections.Count; i++)
        {
            yield return Stretch(line, near, sections[i - 1], sections[i]);
        }
    }

    /// <summary>Whether any stretch of a ditch can lie in one of some chunks.</summary>
    public bool Reaches(DitchRibbonLine line, IEnumerable<int> chunks)
    {
        // The chunks of two opposite corners of the box of its trace.
        var (first, last) = (ChunkAt(line.West, line.North), ChunkAt(line.East, line.South));
        var across = _layout.WidthCells / _layout.ChunkSideCells;

        return chunks.Any(chunk =>
            chunk % across >= first % across && chunk % across <= last % across
            && chunk / across >= first / across && chunk / across <= last / across);
    }

    private DitchRibbonStretch Stretch(DitchRibbonLine line, List<DitchRibbonLine> near, Section from, Section to)
    {
        var faces = line.Ditch.Faces.Count;
        var middle = (from.Along + to.Along) / 2;
        var (x, z) = line.At(middle);
        var face = Math.Clamp((int)(middle * faces / line.LengthMm), 0, faces - 1);
        var draws = !near.Exists(other => other.Covers(x, z));

        DitchRibbonVertex Vertex(WorldPoint point, double along) => new(
            point, line.Ditch.Cells[face].Value, line.Ditch.Cells[face + 1].Value,
            (float)Math.Clamp((along * faces / line.LengthMm) - face, 0, 1), draws);

        return new(
            ChunkAt(x, z),
            Vertex(from.Left, from.Along), Vertex(from.Right, from.Along),
            Vertex(to.Left, to.Along), Vertex(to.Right, to.Along));
    }

    // In a mouth, where the bed lies over the ground of the cell outside, the water stops at the face of the bank.
    private (double Start, double End) Reach(DitchRibbonLine line)
    {
        var (faces, cells) = (line.Ditch.Faces, line.Ditch.Cells);
        var start = faces[0].BedElevationUnits > GroundOfCell(cells[0].Value)
            ? line.LengthInSquare(cells[0].Value, _layout.WidthCells, CellMm, fromTheEnd: false)
            : 0;
        var end = faces[^1].BedElevationUnits > GroundOfCell(cells[^1].Value)
            ? line.LengthMm - line.LengthInSquare(cells[^1].Value, _layout.WidthCells, CellMm, fromTheEnd: true)
            : line.LengthMm;

        return (start, end);
    }

    // The bends of the trace, the cells of the chain, the borders of the chunks and of the ditches that draw first.
    private List<double> Lengths(DitchRibbonLine line, List<DitchRibbonLine> near, double start, double end)
    {
        var faces = line.Ditch.Faces.Count;
        var wanted = line.Bends()
            .Concat(Enumerable.Range(1, faces - 1).Select(k => k * line.LengthMm / faces))
            .Concat(line.Borders(ChunkMm))
            .Concat(near.SelectMany(line.BordersOf))
            .Where(along => along > start + SameSectionMm && along < end - SameSectionMm)
            .Append(end)
            .Order();

        var sections = new List<double> { start };
        foreach (var along in wanted)
        {
            var from = sections[^1];
            if (along - from <= SameSectionMm)
            {
                continue;
            }

            var steps = (int)Math.Ceiling((along - from) / SectionStepMm);
            sections.AddRange(
                Enumerable.Range(1, steps).Select(step => double.Lerp(from, along, step / (double)steps)));
        }

        return sections;
    }

    private List<Section> Edges(DitchRibbonLine line, List<double> lengths)
    {
        var bed = new DitchShape(line.Ditch, null, null);
        var sections = new List<Section>(lengths.Count);
        foreach (var along in lengths)
        {
            var section = SectionAt(line, along, bed.BedUnits(along));
            if (sections.Count > 0)
            {
                // On the inner side of a bend tighter than the ribbon is wide the edge would go back: it stays.
                var heading = line.HeadingAt((sections[^1].Along + along) / 2);
                section = section with
                {
                    Left = Onwards(sections[^1].Left, section.Left, heading),
                    Right = Onwards(sections[^1].Right, section.Right, heading),
                };
            }

            sections.Add(section);
        }

        return sections;
    }

    // As wide as the ground asks at the axis, or at either edge of that where a bank stands higher.
    private Section SectionAt(DitchRibbonLine line, double along, int bedUnits)
    {
        var (x, z) = line.At(along);
        var (acrossX, acrossZ) = line.AcrossAt(along);
        var half = HalfWidthMm(line, GroundUnits(x, z) - bedUnits);
        var highest = Math.Max(
            GroundUnits(x + (acrossX * half), z + (acrossZ * half)),
            GroundUnits(x - (acrossX * half), z - (acrossZ * half)));
        half = Math.Max(half, HalfWidthMm(line, highest - bedUnits));

        return new(
            along, Point(x - (acrossX * half), z - (acrossZ * half)),
            Point(x + (acrossX * half), z + (acrossZ * half)));
    }

    // Where the bank meets the ground, and one sample of the field more.
    private double HalfWidthMm(DitchRibbonLine line, double depthUnits) =>
        line.RadiusMm + Math.Max(0, (depthUnits / _bank.UnitsPerMm) - _bank.ToeInsetMm) + settings.SampleMm;

    private static WorldPoint Onwards(WorldPoint from, WorldPoint to, (double X, double Z) heading) =>
        ((to.X - from.X) * heading.X) + ((to.Z - from.Z) * heading.Z) < 0 ? from : to;

    private static WorldPoint Point(double x, double z) => new((float)(x / MmPerMetre), (float)(z / MmPerMetre));

    private double GroundUnits(double x, double z) =>
        ground.HeightAt(Point(x, z)) * (double)TerrainHeightSampler.ElevationUnitsPerMetre;

    private double GroundOfCell(int cell) => GroundUnits(
        ((cell % _layout.WidthCells) + 0.5) * CellMm, ((cell / _layout.WidthCells) + 0.5) * CellMm);

    private int ChunkAt(double x, double z)
    {
        var (across, down) = (
            _layout.WidthCells / _layout.ChunkSideCells, _layout.HeightCells / _layout.ChunkSideCells);

        return (Math.Clamp((int)(z / ChunkMm), 0, down - 1) * across) + Math.Clamp((int)(x / ChunkMm), 0, across - 1);
    }

    private readonly record struct Section(double Along, WorldPoint Left, WorldPoint Right);
}
