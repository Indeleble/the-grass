using System;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>How often a shown value may change, and the range that rate has to be in; all from data.</summary>
public readonly record struct RefreshSettings(int Hz, int MinHz, int MaxHz);

/// <summary>Holds what is shown between two refreshes (ADR-0010 D6).</summary>
public sealed class RefreshThrottle<TShown>
{
    public RefreshThrottle(IRealTimeSource clock, RefreshSettings settings, Func<StepPublication, TShown> read)
    {
    }

    public TShown Shown => throw new NotImplementedException();

    public bool Update(StepPublication current) => throw new NotImplementedException();
}
