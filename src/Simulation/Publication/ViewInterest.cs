using System.Collections.Immutable;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// The only thing that goes from the view to the publication (ADR-0010 D8). It decides what is copied, never what is
/// computed: it is not state nor a command, and it is never hashed, saved or logged. It is immutable, so that the
/// simulation always reads a whole one.
/// </summary>
/// <param name="ActiveLayers">Information layers the view is showing.</param>
/// <param name="NeedsFullSnapshot">True while the view needs everything, as after loading.</param>
public sealed record ViewInterest(ImmutableArray<LayerId> ActiveLayers, bool NeedsFullSnapshot)
{
    /// <summary>The interest before the view has written one.</summary>
    public static ViewInterest None { get; } = new([], false);

    /// <summary>Chunks of the region of the open tool; empty with no tool (ADR-0010, note of 2026-12-02).</summary>
    public ImmutableArray<int> ToolRegionChunks { get; init; } = [];
}
