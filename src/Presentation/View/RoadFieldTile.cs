using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>The box that a section can change in the field: its axis, its half width and the margin.</summary>
public readonly record struct RoadFieldReach(long MinX, long MinZ, long MaxX, long MaxZ);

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

    /// <summary>The sections of the network that the field draws.</summary>
    public static IReadOnlyList<RoadFieldSection> DrawnIn(PublishedRoadNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        var drawn = new List<RoadFieldSection>();
        foreach (var section in network.Sections)
        {
            var kind = KindOf(section.State, section.HasStarted);
            if (kind != RoadFieldKind.None)
            {
                drawn.Add(new(section.Id, section.WidthMm, kind, network.Axis(section.Id).ToArray()));
            }
        }

        return drawn;
    }

    public RoadFieldReach ReachWith(int marginMm)
    {
        var reach = (long)Math.Ceiling(HalfWidthMm) + marginMm;

        return new(
            Axis.Min(point => (long)point.X) - reach,
            Axis.Min(point => (long)point.Z) - reach,
            Axis.Max(point => (long)point.X) + reach,
            Axis.Max(point => (long)point.Z) + reach);
    }

    /// <summary>The distance from a point to the edge of the road, negative inside it.</summary>
    internal double SignedDistanceMm(double x, double z)
    {
        var nearest = double.MaxValue;
        for (var i = 0; i < Axis.Count; i++)
        {
            var segmentEnd = Axis[Math.Min(i + 1, Axis.Count - 1)];
            nearest = Math.Min(nearest, DistanceToSegment(x, z, Axis[i], segmentEnd));
        }

        return nearest - HalfWidthMm;
    }

    private static double DistanceToSegment(double x, double z, Mm2 start, Mm2 end)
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

    private RoadFieldTile(int samplesPerSide)
    {
        SamplesPerSide = samplesPerSide;
        _distances = new float[samplesPerSide * samplesPerSide];
        _kinds = new RoadFieldKind[samplesPerSide * samplesPerSide];
    }

    public int SamplesPerSide { get; }

    /// <summary>The distance to the edge of the nearest road, kept between minus and plus the margin.</summary>
    public float DistanceMm(int sampleX, int sampleZ) => _distances[(sampleZ * SamplesPerSide) + sampleX];

    public RoadFieldKind KindAt(int sampleX, int sampleZ) => _kinds[(sampleZ * SamplesPerSide) + sampleX];

    /// <returns>The tile, or null when no road comes within the margin of the chunk.</returns>
    /// <exception cref="ArgumentException">The chunk is not a whole number of cells, or a size is not positive.</exception>
    public static RoadFieldTile? Generate(
        RoadFieldSettings settings, int chunkX, int chunkZ, IEnumerable<RoadFieldSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        if (settings.CellMm <= 0 || settings.MarginMm <= 0 || settings.ChunkSideMm <= 0 || settings.ChunkSideMm % settings.CellMm != 0)
        {
            throw new ArgumentException($"A chunk of {settings.ChunkSideMm} mm, a cell of {settings.CellMm} mm and a margin of {settings.MarginMm} mm do not make a field.");
        }

        var nearby = sections.Where(section => section.Kind != RoadFieldKind.None && Touches(section, settings, chunkX, chunkZ)).ToList();
        if (nearby.Count == 0)
        {
            return null;
        }

        var tile = new RoadFieldTile((settings.ChunkSideMm / settings.CellMm) + 1);
        var anyRoad = tile.Fill(settings, (chunkX, chunkZ), nearby);

        return anyRoad ? tile : null;
    }

    private bool Fill(RoadFieldSettings settings, (int X, int Z) chunk, List<RoadFieldSection> sections)
    {
        var anyRoad = false;
        for (var z = 0; z < SamplesPerSide; z++)
        {
            for (var x = 0; x < SamplesPerSide; x++)
            {
                var worldX = ((long)chunk.X * settings.ChunkSideMm) + ((long)x * settings.CellMm);
                var worldZ = ((long)chunk.Z * settings.ChunkSideMm) + ((long)z * settings.CellMm);
                var (distance, kind) = Nearest(sections, worldX, worldZ);
                _distances[(z * SamplesPerSide) + x] = (float)Math.Clamp(distance, -settings.MarginMm, settings.MarginMm);
                _kinds[(z * SamplesPerSide) + x] = distance < settings.MarginMm ? kind : RoadFieldKind.None;
                anyRoad |= distance < settings.MarginMm;
            }
        }

        return anyRoad;
    }

    // On a tie the built road wins, whatever the order of the sections, so that a junction does not depend on it.
    private static (double Distance, RoadFieldKind Kind) Nearest(List<RoadFieldSection> sections, long x, long z)
    {
        var best = (Distance: double.MaxValue, Kind: RoadFieldKind.None);
        foreach (var section in sections)
        {
            var distance = section.SignedDistanceMm(x, z);
            if (distance < best.Distance || (distance == best.Distance && section.Kind < best.Kind))
            {
                best = (distance, section.Kind);
            }
        }

        return best;
    }

    private static bool Touches(RoadFieldSection section, RoadFieldSettings settings, int chunkX, int chunkZ)
    {
        var reach = section.ReachWith(settings.MarginMm);
        long west = (long)chunkX * settings.ChunkSideMm, north = (long)chunkZ * settings.ChunkSideMm;

        return reach.MaxX >= west && reach.MinX <= west + settings.ChunkSideMm
            && reach.MaxZ >= north && reach.MinZ <= north + settings.ChunkSideMm;
    }
}
