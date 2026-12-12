namespace TheGrass.Simulation.Session;

// One neutral per step of the creation with no system yet (ADR-0029 D7): it sends no command and keeps no state.
// It is deleted when the real step takes its place, and with it its entry in SessionPorts.AbsentSystems.

/// <summary>Waits for the settlement of the water (generation and hydrology).</summary>
internal sealed class AbsentSettlementStep : ICreationStep
{
    private AbsentSettlementStep()
    {
    }

    public static AbsentSettlementStep Instance { get; } = new();

    public CreationPhase Phase => CreationPhase.Settlement;

    public CreationStepResult Run(ICreationContext context) => CreationStepResult.Done;
}

/// <summary>Waits for the campsite: no storage and no stock.</summary>
internal sealed class AbsentCampsiteStep : ICreationStep
{
    private AbsentCampsiteStep()
    {
    }

    public static AbsentCampsiteStep Instance { get; } = new();

    public CreationPhase Phase => CreationPhase.Campsite;

    public CreationStepResult Run(ICreationContext context) => CreationStepResult.Done;
}

/// <summary>Waits for what keeps a settler alive: sources, water and movement (ADR-0029 D7).</summary>
internal sealed class AbsentFoundersStep : ICreationStep
{
    private AbsentFoundersStep()
    {
    }

    public static AbsentFoundersStep Instance { get; } = new();

    public CreationPhase Phase => CreationPhase.Founders;

    public CreationStepResult Run(ICreationContext context) => CreationStepResult.Done;
}
