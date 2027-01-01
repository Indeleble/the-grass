using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What the second channel of a road tile says about the nearest road.</summary>
public enum RoadFieldKind : byte
{
    None,
    Built,
    InWorks,
}

/// <summary>The sizes of the road field, which come from data/game/terrain_view/ (the chunk comes from the map).</summary>
public readonly record struct RoadFieldSettings(int ChunkSideMm, int CellMm, int MarginMm);

/// <summary>The ground of one chunk, its four edges included.</summary>
internal readonly record struct RoadFieldSquare(long WestMm, long NorthMm, long SideMm)
{
    /// <summary>
    /// Whether a segment comes within a distance of the square: their boxes meet, and so does the band along the
    /// segment, which leaves out the chunks that only the box of an oblique road covers. It never misses a chunk; next
    /// to an end of the segment it may accept one that lies slightly beyond the distance.
    /// </summary>
    public bool IsReachedBy(Mm2 start, Mm2 end, long distanceMm) =>
        Math.Max(start.X, end.X) + distanceMm >= WestMm && Math.Min(start.X, end.X) - distanceMm <= WestMm + SideMm
        && Math.Max(start.Z, end.Z) + distanceMm >= NorthMm && Math.Min(start.Z, end.Z) - distanceMm <= NorthMm + SideMm
        && IsReachedByBandOf(start, end, distanceMm);

    // Both sides are multiplied by the length of the segment, so that a single point needs no case of its own.
    private bool IsReachedByBandOf(Mm2 start, Mm2 end, long distanceMm)
    {
        double dx = end.X - start.X, dz = end.Z - start.Z;
        var half = SideMm / 2.0;
        var centreOffAxis = Math.Abs(((WestMm + half - start.X) * dz) - ((NorthMm + half - start.Z) * dx));

        return centreOffAxis <= (half * (Math.Abs(dx) + Math.Abs(dz))) + (distanceMm * Math.Sqrt((dx * dx) + (dz * dz)));
    }
}

/// <summary>A drawn road section, reduced to what the field needs.</summary>
public sealed record RoadFieldSection(long Id, int WidthMm, RoadFieldKind Kind, IReadOnlyList<Mm2> Axis)
{
    internal double HalfWidthMm => WidthMm / 2.0;

    /// <summary>A straight section between two points in millimetres, for whoever does not name the geometry.</summary>
    public static RoadFieldSection Straight(
        long id, int widthMm, RoadFieldKind kind, (int X, int Z) start, (int X, int Z) end) =>
        new(id, widthMm, kind, [new Mm2(start.X, start.Z), new Mm2(end.X, end.Z)]);

    /// <summary>
    /// A road on the ground is drawn: built, in works, or held by the water while it is replaced or dismantled; one
    /// that is still only confirmed, or that has ended, is not (the bridges are meshes, not part of the field).
    /// </summary>
    public static RoadFieldKind KindOf(PublishedRoadSectionState state, bool hasStarted) => state switch
    {
        PublishedRoadSectionState.Built
            or PublishedRoadSectionState.Cut
            or PublishedRoadSectionState.BeingReplaced
            or PublishedRoadSectionState.Dismantling => RoadFieldKind.Built,
        PublishedRoadSectionState.UnderConstruction => RoadFieldKind.InWorks,
        PublishedRoadSectionState.Blocked when hasStarted => RoadFieldKind.InWorks,
        _ => RoadFieldKind.None,
    };

    /// <summary>The sections of the network that the field draws: a footbridge is a mesh above the ground, so it is
    /// left out.</summary>
    public static IReadOnlyList<RoadFieldSection> DrawnIn(PublishedRoadNetwork network, int? footbridgeTypeId = null)
    {
        ArgumentNullException.ThrowIfNull(network);
        var drawn = new List<RoadFieldSection>();
        foreach (var section in network.Sections)
        {
            var kind = KindOf(section.State, section.HasStarted);
            if (kind != RoadFieldKind.None && section.TypeId != footbridgeTypeId)
            {
                drawn.Add(new(section.Id, section.WidthMm, kind, network.Axis(section.Id).ToArray()));
            }
        }

        return drawn;
    }

    /// <summary>How far from its axis the road changes the field.</summary>
    internal long ReachMm(int marginMm) => (long)Math.Ceiling(HalfWidthMm) + marginMm;

    /// <summary>The distance from a point to the edge of the road along one segment, negative inside it.</summary>
    internal double SignedDistanceMm(double x, double z, Mm2 start, Mm2 end) =>
        DistanceToSegment(x, z, start, end) - HalfWidthMm;

    internal static double DistanceToSegment(double x, double z, Mm2 start, Mm2 end)
    {
        double dx = end.X - start.X, dz = end.Z - start.Z;
        var lengthSquared = (dx * dx) + (dz * dz);
        var along = lengthSquared == 0 ? 0 : Math.Clamp((((x - start.X) * dx) + ((z - start.Z) * dz)) / lengthSquared, 0, 1);

        return Math.Sqrt(Square(x - (start.X + (along * dx))) + Square(z - (start.Z + (along * dz))));
    }

    private static double Square(double value) => value * value;
}

/// <summary>
/// The signed distance to the edge of the roads over one chunk, and which kind of road is the nearest. The samples lie
/// on the corners of the cells, edges included, so that two neighbouring tiles repeat the same samples on their border.
/// </summary>
public sealed class RoadFieldTile
{
    private readonly float[] _distances;
    private readonly RoadFieldKind[] _kinds;

    private RoadFieldTile(int samplesPerSide, int marginMm)
    {
        SamplesPerSide = samplesPerSide;
        _distances = new float[samplesPerSide * samplesPerSide];
        _kinds = new RoadFieldKind[samplesPerSide * samplesPerSide];
        Array.Fill(_distances, marginMm);
    }

    public int SamplesPerSide { get; }

    /// <summary>The distance to the edge of the nearest road, kept between minus and plus the margin.</summary>
    public float DistanceMm(int sampleX, int sampleZ) => _distances[(sampleZ * SamplesPerSide) + sampleX];

    public RoadFieldKind KindAt(int sampleX, int sampleZ) => _kinds[(sampleZ * SamplesPerSide) + sampleX];

    /// <returns>The tile, or null when no road comes within the margin of the chunk.</returns>
    /// <exception cref="ArgumentException">The chunk is not a whole number of cells, or a size is not positive.</exception>
    public static RoadFieldTile? Generate(
        RoadFieldSettings settings, int chunkX, int chunkZ, IReadOnlyList<RoadFieldSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        if (settings.CellMm <= 0 || settings.MarginMm <= 0 || settings.ChunkSideMm <= 0 || settings.ChunkSideMm % settings.CellMm != 0)
        {
            throw new ArgumentException($"A chunk of {settings.ChunkSideMm} mm, a cell of {settings.CellMm} mm and a margin of {settings.MarginMm} mm do not make a field.");
        }

        var chunk = new ChunkSamples(
            (long)chunkX * settings.ChunkSideMm, (long)chunkZ * settings.ChunkSideMm, settings.CellMm,
            (settings.ChunkSideMm / settings.CellMm) + 1);
        RoadFieldTile? tile = null;
        for (var i = 0; i < sections.Count; i++)
        {
            if (sections[i].Kind != RoadFieldKind.None)
            {
                AddSection(ref tile, sections[i], settings.MarginMm, in chunk);
            }
        }

        tile?.ClampInside(settings.MarginMm);
        return tile;
    }

    // Each segment only visits the samples it can change: a tile costs what the road inside it does, not what the whole
    // road does.
    private static void AddSection(ref RoadFieldTile? tile, RoadFieldSection section, int marginMm, in ChunkSamples chunk)
    {
        var reach = section.ReachMm(marginMm);
        var axis = section.Axis;
        var start = axis[0];
        for (var i = Math.Min(1, axis.Count - 1); i < axis.Count; i++)
        {
            var end = axis[i];
            if (chunk.Square.IsReachedBy(start, end, reach))
            {
                AddSegment(ref tile, section, (start, end), marginMm, in chunk);
            }

            start = end;
        }
    }

    // The tile is made for the first sample with a road within the margin, so a chunk without roads allocates nothing.
    private static void AddSegment(
        ref RoadFieldTile? tile, RoadFieldSection section, (Mm2 Start, Mm2 End) segment, int marginMm, in ChunkSamples chunk)
    {
        var (start, end) = segment;
        var reach = section.ReachMm(marginMm);
        var (west, east) = chunk.Range(Math.Min(start.X, end.X) - reach, Math.Max(start.X, end.X) + reach, chunk.WestMm);
        var (north, south) = chunk.Range(Math.Min(start.Z, end.Z) - reach, Math.Max(start.Z, end.Z) + reach, chunk.NorthMm);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                var distance = (float)section.SignedDistanceMm(
                    chunk.WestMm + ((long)x * chunk.CellMm), chunk.NorthMm + ((long)z * chunk.CellMm), start, end);
                if (distance < marginMm)
                {
                    tile ??= new RoadFieldTile(chunk.PerSide, marginMm);
                    tile.Offer((z * chunk.PerSide) + x, distance, section.Kind);
                }
            }
        }
    }

    // Keeps the nearest road of a sample, which starts at the margin and without a road. On a tie the built road wins,
    // whatever the order of the sections, so that a junction does not depend on it.
    private void Offer(int sample, float distance, RoadFieldKind kind)
    {
        var best = _distances[sample];
        if (distance < best || (distance == best && kind < _kinds[sample]))
        {
            (_distances[sample], _kinds[sample]) = (distance, kind);
        }
    }

    private void ClampInside(int marginMm)
    {
        for (var i = 0; i < _distances.Length; i++)
        {
            _distances[i] = Math.Max(_distances[i], -marginMm);
        }
    }

    /// <summary>Where the samples of a chunk lie on the map.</summary>
    private readonly record struct ChunkSamples(long WestMm, long NorthMm, int CellMm, int PerSide)
    {
        public RoadFieldSquare Square => new(WestMm, NorthMm, (long)(PerSide - 1) * CellMm);

        /// <returns>The samples between two positions of one axis; the last is before the first when there are none.</returns>
        public (int First, int Last) Range(long min, long max, long origin) => (
            (int)Math.Clamp(Math.Ceiling((min - origin) / (double)CellMm), 0, PerSide),
            (int)Math.Clamp(Math.Floor((max - origin) / (double)CellMm), -1, PerSide - 1));
    }
}
