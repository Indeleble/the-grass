using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The two alerts of this system.</summary>
public enum NeedAlertKind
{
    Shortage,
    OutOfStock,
}

/// <summary>The identity of an alert: its kind and the need it is about (ADR-0022 D3).</summary>
public readonly record struct NeedAlertKey(NeedAlertKind Kind, int NeedId);

/// <summary>Where the alerts of needs are published until the alerts system exists (ADR-0022 D2).</summary>
public interface INeedAlertSink
{
    /// <summary>An appearance or an update.</summary>
    /// <param name="key">The identity of the alert.</param>
    /// <param name="settlers">The affected settlers, by ascending id.</param>
    /// <param name="lacksWater">Whether the cause is that there is no visible water within reach.</param>
    void Appear(in NeedAlertKey key, ReadOnlySpan<SettlerId> settlers, bool lacksWater);

    /// <summary>The state the alert was about is over.</summary>
    void Resolve(in NeedAlertKey key);
}

/// <summary>Whether a settler has nowhere to serve a need from.</summary>
public interface INeedShortfalls
{
    bool LacksSource(SettlerId settler, int needId);
}

public sealed class NeedAlerts : IHashableState, IDeathEvents
{
    private readonly NeedsDefinition _needs;
    private readonly INeedShortfalls _shortfalls;

    public NeedAlerts(NeedsDefinition needs, INeedShortfalls shortfalls)
    {
        _needs = needs;
        _shortfalls = shortfalls;
    }

    public string SystemId => "settlers.needs.alerts";

    /// <summary>One step of a living settler, with the levels it ends the step with.</summary>
    public void Observe(SettlerId settler, ReadOnlySpan<Ratio> levels) => throw new NotImplementedException();

    /// <summary>Once per step, after every settler has been observed.</summary>
    public void Publish(INeedAlertSink sink) => throw new NotImplementedException();

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
