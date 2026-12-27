using System;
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

/// <summary>
/// The water of the game as the river leaves it settled, before its first step (ADR-0024 D2), and the grass that lives
/// on it (vegetation rule 27). A game without its river is handed over dry.
/// </summary>
/// <param name="mounted">The game the orchestrator has just mounted.</param>
/// <param name="river">False for a game whose river brings no water (D104).</param>
internal sealed class SettlementStep(Func<GameSession> mounted, bool river) : ICreationStep
{
    public CreationPhase Phase => CreationPhase.Settlement;

    public CreationStepResult Run(ICreationContext context)
    {
        var game = mounted();
        if (river)
        {
            game.SettleWater();
        }

        game.StartGrass();

        return CreationStepResult.Done;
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
