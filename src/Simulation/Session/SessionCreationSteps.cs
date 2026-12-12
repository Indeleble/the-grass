using System.Threading;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Session;

/// <summary>Checks the request against what data/ offers, and keeps why it was rejected.</summary>
internal sealed class ValidationStep(ContentSet content) : ICreationStep
{
    public CreationPhase Phase => CreationPhase.Validation;

    public ReasonCode Rejection { get; private set; }

    public CreationStepResult Run(ICreationContext context)
    {
        var offeredSizeM = SessionBase.TableOf<MapGenerationData>(content).Get(0).River.MapSizeM;
        Rejection = new CreationValidator(offeredSizeM).Validate(context.Request);
        return Rejection == ReasonCode.None ? CreationStepResult.Done : CreationStepResult.Failed;
    }
}

/// <summary>The valley of the seed. Progress and abort come with story estado-de-la-partida 005.</summary>
internal sealed class GenerationStep(ContentSet content) : ICreationStep
{
    public CreationPhase Phase => CreationPhase.Generation;

    public CreationStepResult Run(ICreationContext context)
    {
        var valley = SessionValley.Generate(
            new ValleyRequest(
                content, context.Request.Seed, context.Request.MapSizeM, GameSession.ValidatePurposes()),
            progress: null,
            CancellationToken.None);
        return CreationStepResult.Generated(valley.Terrain);
    }
}
