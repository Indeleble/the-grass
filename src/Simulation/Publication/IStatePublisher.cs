using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>What a publisher may read about the step being published.</summary>
/// <param name="StepContext">Context of the step in phase 7, once nothing else runs.</param>
public readonly record struct PublishContext(StepContext StepContext);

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
