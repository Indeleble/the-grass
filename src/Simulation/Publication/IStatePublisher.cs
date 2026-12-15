using System.Collections.Immutable;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>What a publisher may read about the step being published.</summary>
/// <param name="StepContext">Context of the step in phase 7, once nothing else runs.</param>
/// <param name="WholeLayers">
/// True while a <see cref="FullSnapshot"/> is built: every chunk of the layers is to be added, dirty or not, with the
/// step of its last edit. Nothing but chunks is kept.
/// </param>
/// <param name="ToolRegionChunks">
/// Chunks of the region of the open tool, as the view declared them for this publication; default or empty with no
/// tool, and always empty while whole layers are built. It decides what is published, never what is computed.
/// </param>
public readonly record struct PublishContext(
    StepContext StepContext,
    bool WholeLayers = false,
    ImmutableArray<int> ToolRegionChunks = default);

/// <summary>
/// Write side of the publication, one per owning system or mod (ADR-0010 D3). It writes only the state of its owner
/// and changes none: no state, no random draws, no commands.
/// </summary>
public interface IStatePublisher
{
    /// <summary>Stable text id. Publishers are called in ordinal order of it.</summary>
    string PublisherId { get; }

    void Publish(in PublishContext context, PublicationWriter writer);
}
