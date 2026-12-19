using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What <see cref="CaptureBuilder.Build"/> gave: a capture, or why there is none yet.</summary>
public sealed record CaptureOutcome(WorldCapture? Capture, string? Error);

/// <summary>What a capture holds, to know whether a new publication changed what a plan reads: the versions of the
/// chunks of its region, which of them have arrived, and the published network and earthworks by reference.</summary>
public readonly record struct CaptureSignature(
    long Chunks, PublishedRoadNetwork? Roads, PublishedEarthworks? Earthworks);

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
    private long _step;

    /// <param name="marginChunks">How many chunks around the plan the capture also holds.</param>
    /// <param name="fillDepths">How many fills deep a column of the replica may be.</param>
    public CaptureBuilder(GridShape shape, int marginChunks, int fillDepths)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentOutOfRangeException.ThrowIfNegative(marginChunks);
        (_shape, _marginChunks) = (shape, marginChunks);
        _replica = new RegionMirror(shape, fillDepths);
    }

    /// <summary>The chunks last declared; empty with no tool open.</summary>
    public ImmutableArray<int> Region { get; private set; } = [];

    /// <summary>Takes the chunks and the published objects of a publication; the caller gives it back afterwards.</summary>
    public void Apply(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        _replica.Apply(publication);
        _roads = LastOf(publication.Shared<PublishedRoadNetwork>()) ?? _roads;
        _earthworks = LastOf(publication.Shared<PublishedEarthworks>()) ?? _earthworks;
        _step = publication.Step;
    }

    /// <returns><paramref name="current"/> with the region of the plan: its chunks and the margin around them.</returns>
    public ViewInterest Declare(IEnumerable<int> planChunks, ViewInterest current)
    {
        ArgumentNullException.ThrowIfNull(planChunks);
        ArgumentNullException.ThrowIfNull(current);
        Region = WithMargin(planChunks);

        return current with { ToolRegionChunks = Region };
    }

    /// <summary>What a capture of these plan chunks would hold; equal signatures give captures of equal content.</summary>
    public CaptureSignature Signature(IEnumerable<int> planChunks) => new(_step * 0, null, null);

    /// <returns><paramref name="current"/> with an empty region, as with no tool open.</returns>
    public ViewInterest Close(ViewInterest current) => Declare([], current);

    /// <summary>A capture of the chunks of the plan and the margin, or the reason it cannot be mounted yet: a query
    /// error, never an evaluation over data that is missing.</summary>
    public CaptureOutcome Build(IEnumerable<int> planChunks)
    {
        ArgumentNullException.ThrowIfNull(planChunks);
        if (_roads is null || _earthworks is null)
        {
            return new(null, "The road network or the earthworks have not been published yet.");
        }

        var needed = WithMargin(planChunks);
        var missing = needed.Where(chunk => !_replica.HasArrived(chunk)).ToArray();
        if (missing.Length > 0)
        {
            return new(null, $"Chunks {string.Join(", ", missing)} have not arrived from the publication.");
        }

        var tooDeep = needed.Where(_replica.IsTooDeep).ToArray();
        if (tooDeep.Length > 0)
        {
            return new(null, $"Chunks {string.Join(", ", tooDeep)} have a column deeper than {_replica.FillDepths} fills.");
        }

        var capture = new WorldCapture(
            _step, _shape, needed.Select(_replica.Take), new CapturedObjects(_roads, _earthworks));

        return new(capture, null);
    }

    private static T? LastOf<T>(ReadOnlySpan<T> published)
        where T : class => published.Length == 0 ? null : published[^1];

    private ImmutableArray<int> WithMargin(IEnumerable<int> chunks)
    {
        var around = new SortedSet<int>();
        foreach (var chunk in chunks)
        {
            var (x, z) = (chunk % _shape.ChunksX, chunk / _shape.ChunksX);
            for (var row = Math.Max(0, z - _marginChunks); row <= Math.Min(_shape.ChunksZ - 1, z + _marginChunks); row++)
            {
                for (var column = Math.Max(0, x - _marginChunks); column <= Math.Min(_shape.ChunksX - 1, x + _marginChunks); column++)
                {
                    around.Add((row * _shape.ChunksX) + column);
                }
            }
        }

        return [.. around];
    }
}
