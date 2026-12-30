using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What <see cref="CaptureBuilder.Build"/> gave: a capture, or why there is none yet.</summary>
public sealed record CaptureOutcome(WorldCapture? Capture, string? Error);

/// <summary>What a capture holds, to know whether a new publication changed what a plan reads: the versions of the
/// chunks of its region, which of them have arrived, and the published network and earthworks by reference.</summary>
public readonly record struct CaptureSignature(
    long Chunks, PublishedRoadNetwork? Roads, PublishedEarthworks? Earthworks)
{
    /// <summary>A new ditch takes faces a plan reads.</summary>
    public PublishedDitches? Ditches { get; init; }
}

/// <summary>
/// Mounts the capture a plan is evaluated against from the replica, on the main thread, and declares the region the
/// replica has to receive (ADR-0016 D7). It reads the publications the view takes, never the state.
/// </summary>
public sealed class CaptureBuilder
{
    private readonly GridShape _shape;
    private readonly int _marginChunks;
    private readonly RegionMirror _replica;

    private PublishedRoadNetwork? _roads;
    private PublishedEarthworks? _earthworks;
    private PublishedDitches? _ditches;
    private long _step;
    private IReadOnlySet<CellIndex>? _waterCells;
    private int[] _regionPlan = [];
    private ImmutableArray<int> _region = [];

    /// <param name="marginChunks">How many chunks around the plan the capture also holds.</param>
    /// <param name="fillDepths">How many fills deep a column of the replica may be.</param>
    public CaptureBuilder(GridShape shape, int marginChunks, int fillDepths)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentOutOfRangeException.ThrowIfNegative(marginChunks);
        (_shape, _marginChunks) = (shape, marginChunks);
        _replica = new RegionMirror(shape, fillDepths);
    }

    /// <summary>The ground meant for water, which the publications do not carry; asked once.</summary>
    public Func<InitialStaticWater>? Water { private get; init; }

    /// <returns>What is left to declare of a reach around a plan: the margin of the region already holds the rest.
    /// </returns>
    public int ReachBeyondMargin(int reachMm) =>
        Math.Max(0, reachMm - (_marginChunks * _shape.ChunkSideCells * GridResolve.CellSizeMm));

    /// <summary>The road network of the latest publication that carried one; null before the first.</summary>
    public PublishedRoadNetwork? Roads => _roads;

    /// <summary>The chunks last declared; empty with no tool open.</summary>
    public ImmutableArray<int> Region { get; private set; } = [];

    /// <summary>Takes the chunks and the published objects of a publication; the caller gives it back afterwards.
    /// </summary>
    public void Apply(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        _replica.Apply(publication);
        _roads = LastOf(publication.Shared<PublishedRoadNetwork>()) ?? _roads;
        _earthworks = LastOf(publication.Shared<PublishedEarthworks>()) ?? _earthworks;
        _ditches = LastOf(publication.Shared<PublishedDitches>()) ?? _ditches;
        _step = publication.Step;
    }

    /// <returns><paramref name="current"/> itself if it already carries the region of the plan (its chunks and the
    /// margin around them), else a copy that does: the host may declare every frame, and the publication compares the
    /// interest by reference.</returns>
    public ViewInterest Declare(ReadOnlySpan<int> planChunks, ViewInterest current)
    {
        ArgumentNullException.ThrowIfNull(current);
        Region = RegionOf(planChunks);

        return current.ToolRegionChunks.AsSpan().SequenceEqual(Region.AsSpan())
            ? current
            : current with { ToolRegionChunks = Region };
    }

    /// <summary>What a capture of these plan chunks would hold; equal signatures give captures of equal content.
    /// </summary>
    public CaptureSignature Signature(ReadOnlySpan<int> planChunks)
    {
        var chunks = 0L;
        foreach (var chunk in RegionOf(planChunks))
        {
            chunks = RegionMirror.Mix(RegionMirror.Mix(chunks, chunk), _replica.StampOf(chunk));
        }

        return new CaptureSignature(chunks, _roads, _earthworks) { Ditches = _ditches };
    }

    /// <returns><paramref name="current"/> with an empty region, as with no tool open.</returns>
    public ViewInterest Close(ViewInterest current) => Declare([], current);

    /// <summary>A capture of the chunks of the plan and the margin, or the reason it cannot be mounted yet: a query
    /// error, never an evaluation over data that is missing.</summary>
    public CaptureOutcome Build(ReadOnlySpan<int> planChunks)
    {
        if (_roads is null || _earthworks is null)
        {
            return new(null, "The road network or the earthworks have not been published yet.");
        }

        var needed = RegionOf(planChunks);
        // Only a failed capture reserves the lists of the chunks that are not there: the usual one reserves none.
        if (HasChunkWhere(needed, missing: true))
        {
            var missing = needed.Where(chunk => !_replica.HasArrived(chunk));
            return new(null, $"Chunks {string.Join(", ", missing)} have not arrived from the publication.");
        }

        if (HasChunkWhere(needed, missing: false))
        {
            var tooDeep = needed.Where(_replica.IsTooDeep);
            return new(
                null, $"Chunks {string.Join(", ", tooDeep)} have a column deeper than {_replica.FillDepths} fills.");
        }

        var capture = new WorldCapture(
            _step, _shape, needed.Select(_replica.TakeChecked), new CapturedObjects(_roads, _earthworks)
            {
                Ditches = _ditches,
                Water = _waterCells ??= CellsOf(Water?.Invoke()),
            });

        return new(capture, null);
    }

    private static HashSet<CellIndex> CellsOf(InitialStaticWater? water) =>
        water is null ? [] : [.. water.Channel, .. water.Wadis, .. water.Meanders, .. water.Pond];

    // A loop with direct calls: a delegate for each check would reserve memory on every call.
    private bool HasChunkWhere(ImmutableArray<int> chunks, bool missing)
    {
        foreach (var chunk in chunks)
        {
            if (missing ? !_replica.HasArrived(chunk) : _replica.IsTooDeep(chunk))
            {
                return true;
            }
        }

        return false;
    }

    private static T? LastOf<T>(ReadOnlySpan<T> published)
        where T : class => published.Length == 0 ? null : published[^1];

    // The region of the last plan chunks given: asking again for the same ones reserves nothing.
    private ImmutableArray<int> RegionOf(ReadOnlySpan<int> planChunks)
    {
        if (!_regionPlan.AsSpan().SequenceEqual(planChunks))
        {
            _regionPlan = planChunks.ToArray();
            _region = WithMargin(planChunks);
        }

        return _region;
    }

    private ImmutableArray<int> WithMargin(ReadOnlySpan<int> chunks)
    {
        var around = new SortedSet<int>();
        foreach (var chunk in chunks)
        {
            var (x, z) = (chunk % _shape.ChunksX, chunk / _shape.ChunksX);
            var (firstRow, lastRow) = (Math.Max(0, z - _marginChunks), Math.Min(_shape.ChunksZ - 1, z + _marginChunks));
            var (firstColumn, lastColumn) =
                (Math.Max(0, x - _marginChunks), Math.Min(_shape.ChunksX - 1, x + _marginChunks));
            for (var row = firstRow; row <= lastRow; row++)
            {
                for (var column = firstColumn; column <= lastColumn; column++)
                {
                    around.Add((row * _shape.ChunksX) + column);
                }
            }
        }

        return [.. around];
    }
}
