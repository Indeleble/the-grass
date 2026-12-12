using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The cells of one chunk, row by row. Heights in units of 0.1 mm (ADR-0008 D2).</summary>
internal sealed record ReliefCells(int[] Heights, ValleyForm[] Forms, byte[] Levels)
{
    /// <summary>What was changed in the chunk, by index of the cell on the map.</summary>
    public IReadOnlyList<Correction> Corrections { get; init; } = [];
}

/// <summary>The relief of the whole map, a square of <see cref="SideCells"/> cells, row by row.</summary>
internal sealed record MapRelief(int SideCells, int[] Heights, ValleyForm[] Forms, byte[] Levels)
{
    /// <summary>The correction log, ordered by cell.</summary>
    public IReadOnlyList<Correction> Corrections { get; init; } = [];
}

/// <summary>
/// The section of the banks of the channel and of the connection of the pond (rule 2): a wall of one cell and, where
/// they are deeper than that, a talus over it out to the dry bed.
/// </summary>
internal readonly record struct BankSection(double WallM, double TalusTangent, double DepthM)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // Room under the steepest wall and talus for the rounding of the heights to whole units. Technical.
    private const double RoundingShare = 0.9;

    public static BankSection Of(MapGenerationData data) =>
        new(
            RoundingShare * CellM * WadiSection.Tangent(data.Valley.MaxNaturalSlopeDeg),
            RoundingShare * WadiSection.Tangent(data.River.MaxCrossingBankSlopeDeg),
            data.River.ChannelDepthM);

    /// <summary>How far beyond its edge the talus of a channel reaches.</summary>
    public double ReachM => DepthM > WallM ? CellM + ((DepthM - WallM) / TalusTangent) : 0;

    /// <summary>The surface with the bank cut into it.</summary>
    /// <param name="beyond">How far beyond the edge of the channel or of the connection.</param>
    /// <param name="ground">The height of the channel bed here.</param>
    public ProfileSample Carve(in ProfileSample surface, double beyond, double ground)
    {
        // The talus starts a cell out: every cell beside the channel is at the head of the wall.
        var rise = WallM + (TalusTangent * Math.Max(beyond - CellM, 0));
        return rise < DepthM && ground + rise < surface.Height
            ? new ProfileSample(ground + rise, ValleyForm.DryBed, 0)
            : surface;
    }
}

/// <summary>The relief of a chunk as a pure function of the skeleton and the data (ADR-0009 D1, D6).</summary>
/// <param name="noise">The relief noise; without it, the ground is the bare shape of the valley.</param>
internal sealed class ChunkRelief(MapSkeleton skeleton, MapGenerationData data, IReliefNoise? noise = null)
{
    // The chunk of the terrain grid (ADR-0008 D5): technical, not a design value.
    public const int ChunkSideCells = 16;

    private const double CellSideM = GridResolve.CellSizeMm / 1000.0;

    // One unit of height is 0.1 mm (ADR-0008 D2).
    private const double UnitsPerMetre = 10_000;

    // The channel is never narrower than this on each side, so that it holds a row of cells (V14).
    private const double LeastHalfChannelCells = 0.75;

    private const double ChunkSideM = ChunkSideCells * CellSideM;

    private readonly NoiseMask? _mask = noise is null ? null : new NoiseMask(skeleton, data, noise);
    private readonly int _maxHeight = Units(data.River.MaxHeightM);
    private readonly ValleyProfile _profile = new(skeleton, data);
    private readonly double _halfChannel = HalfChannelOf(data);
    private readonly BankSection _bank = BankSection.Of(data);
    private readonly int _chunksPerSide = (int)(data.River.MapSizeM / ChunkSideM);
    private readonly ValleyProjection _axis = new(skeleton.Axis.Line);
    private readonly ValleyProjection _channel = new(skeleton.Channel.Line);

    public static double HalfChannelOf(MapGenerationData data) =>
        Math.Max(data.River.ChannelWidthM / 2, LeastHalfChannelCells * CellSideM);

    /// <summary>
    /// Whether the channel takes the cell of a centre: its axis passes within half its width, and at least two of
    /// the four cells beside it are as near. A cell that sticks out alone is a tooth of the grid, and a bank
    /// measured past it falls back into the bed (CA-12d). Beyond the edge of the map the channel goes on.
    /// </summary>
    public static bool IsInChannel(ValleyProjection.Window channel, MapPoint centre, double halfChannel, double mapSizeM)
    {
        if (channel.Of(centre).Distance > halfChannel)
        {
            return false;
        }

        var beside = 0;
        ReadOnlySpan<(double X, double Z)> steps = [(-CellSideM, 0), (CellSideM, 0), (0, -CellSideM), (0, CellSideM)];
        foreach (var (x, z) in steps)
        {
            var next = new MapPoint(centre.X + x, centre.Z + z);
            var outside = next.X < 0 || next.Z < 0 || next.X > mapSizeM || next.Z > mapSizeM;
            beside += outside || channel.Of(next).Distance <= halfChannel ? 1 : 0;
        }

        return beside >= 2;
    }

    public static int SideCellsOf(MapGenerationData data) => (int)(data.River.MapSizeM / CellSideM);

    public static int ChunkOf(int column, int row, int sideCells) =>
        (row / ChunkSideCells * (sideCells / ChunkSideCells)) + (column / ChunkSideCells);

    public static int IndexInChunk(int column, int row) =>
        ((row % ChunkSideCells) * ChunkSideCells) + (column % ChunkSideCells);

    /// <summary>The index on the map of a cell of a chunk.</summary>
    public static int CellOf(int chunk, int index, int sideCells)
    {
        var across = sideCells / ChunkSideCells;
        var column = (chunk % across * ChunkSideCells) + (index % ChunkSideCells);
        var row = (chunk / across * ChunkSideCells) + (index / ChunkSideCells);
        return (row * sideCells) + column;
    }

    public ReliefCells Compute(int chunk)
    {
        var (left, top) = (chunk % _chunksPerSide * ChunkSideM, chunk / _chunksPerSide * ChunkSideM);
        var centre = new MapPoint(left + (ChunkSideM / 2), top + (ChunkSideM / 2));
        var halfDiagonal = DetMath.Sqrt(2) * ChunkSideM / 2;
        var axis = _axis.Over(centre, halfDiagonal);
        // The cells beside those of the chunk are looked at too.
        var channel = _channel.Over(centre, halfDiagonal + CellSideM);

        const int count = ChunkSideCells * ChunkSideCells;
        var cells = new ReliefCells(new int[count], new ValleyForm[count], new byte[count]);
        var corrections = new List<Correction>();
        for (var i = 0; i < count; i++)
        {
            var at = new MapPoint(
                left + ((i % ChunkSideCells) + 0.5) * CellSideM, top + ((i / ChunkSideCells) + 0.5) * CellSideM);
            var onAxis = axis.Of(at);
            var inChannel = channel.Least <= _halfChannel
                && IsInChannel(channel, at, _halfChannel, data.River.MapSizeM);

            // The channel goes over whatever it crosses, then the pond, the meanders and the wadis over the
            // bands, in the priority of rule 6; the bed of the channel is the height of the valley.
            var ground = skeleton.ElevationAt(onAxis.Abscissa);
            var sample = inChannel
                ? new ProfileSample(ground, ValleyForm.Channel, 0)
                : Carve(Bank(_profile.At(onAxis), at, channel, ground), at, ground);

            cells.Heights[i] = RoughHeight(sample, at, CellOf(chunk, i, SideCellsOf(data)), corrections);
            cells.Forms[i] = sample.Form;
            cells.Levels[i] = (byte)sample.Level;
        }

        return cells with { Corrections = corrections };
    }

    private ProfileSample Bank(in ProfileSample surface, MapPoint at, ValleyProjection.Window channel, double ground)
    {
        var distance = Math.Min(channel.Of(at).Distance, skeleton.Pond.ConnectionDistance(at));
        return _bank.Carve(surface, Math.Max(distance - _halfChannel, 0), ground);
    }

    // The height with its noise, clipped to the maximum where the noise passes it: pieces are under it by V4.
    private int RoughHeight(in ProfileSample sample, MapPoint at, int cell, List<Correction> corrections)
    {
        if (_mask is null)
        {
            return Units(sample.Height);
        }

        var side = SideCellsOf(data);
        var offset = _mask.OffsetAt(sample, at, cell % side, cell / side);
        var height = Units(sample.Height + offset);
        if (offset == 0 || height <= _maxHeight)
        {
            return height;
        }

        corrections.Add(new Correction(cell, _maxHeight - height, CorrectionKind.HeightClip));
        return _maxHeight;
    }

    private static int Units(double metres) =>
        (int)DetMath.ToInt64Checked(Math.Floor((metres * UnitsPerMetre) + 0.5));

    private ProfileSample Carve(in ProfileSample surface, MapPoint at, double ground)
    {
        var cut = skeleton.Meanders.Carve(skeleton.Wadis.Carve(surface, at, ground), at, ground);
        return skeleton.Pond.Carve(cut, at, ground, _halfChannel);
    }
}

internal sealed class ReliefStep(Func<MapDraft, IReliefNoise> noiseOf, int threads) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Relief;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        var data = draft.Request.Data;
        var side = ChunkRelief.SideCellsOf(data);
        var map = new MapRelief(side, new int[side * side], new ValleyForm[side * side], new byte[side * side]);
        var relief = new ChunkRelief(draft.Skeleton!, data, noiseOf(draft));
        var chunks = side / ChunkRelief.ChunkSideCells * (side / ChunkRelief.ChunkSideCells);

        // Each chunk writes only its own cells, so their order and the threads do not change the result.
        var corrections = new IReadOnlyList<Correction>[chunks];
        var options = new ParallelOptions { MaxDegreeOfParallelism = threads, CancellationToken = cancellation };
        Parallel.For(0, chunks, options, chunk =>
        {
            var cells = relief.Compute(chunk);
            for (var i = 0; i < cells.Heights.Length; i++)
            {
                var cell = ChunkRelief.CellOf(chunk, i, side);
                map.Heights[cell] = cells.Heights[i];
                map.Forms[cell] = cells.Forms[i];
                map.Levels[cell] = cells.Levels[i];
            }

            corrections[chunk] = cells.Corrections;
        });

        draft.Relief = map with { Corrections = [.. corrections.SelectMany(c => c).OrderBy(c => c.Cell)] };
    }
}
