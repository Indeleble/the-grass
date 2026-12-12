using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Settlers;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;

namespace TheGrass.Simulation.Session;

// The parts and rules of needs only exist once a game starts or is loaded, and loading brings its own. What the
// root wires to them is therefore built on first use, never at mounting.

/// <summary>A piece built on the needs of the game being played.</summary>
internal sealed class OnNeeds<T>(NeedsSavableState needs, Func<NeedsRules, NeedsParts, T> build)
    where T : class
{
    private T? _value;
    private NeedsParts? _builtOn;

    public T Value
    {
        get
        {
            var parts = needs.Parts;
            if (_value is null || !ReferenceEquals(parts, _builtOn))
            {
                _value = build(needs.Rules, parts);
                _builtOn = parts;
            }

            return _value;
        }
    }
}

internal sealed class NeedsHealthView(OnNeeds<HealthInputs> current) : IHealthInputs
{
    public ModApi.Numerics.Ratio EffectiveHealth(SettlerId settler) => current.Value.EffectiveHealth(settler);

    public ModApi.Numerics.Ratio ExtraYearlyRisk(SettlerId settler) => current.Value.ExtraYearlyRisk(settler);

    public bool IsInDeprivation(SettlerId settler) => current.Value.IsInDeprivation(settler);
}

internal sealed class NeedsEventsView(OnNeeds<NeedsLifecycleEvents> current) : IDeathEvents, IBirthSubscribers
{
    public void SettlerDied(SettlerId settler) => current.Value.SettlerDied(settler);

    public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father) =>
        current.Value.ChildBorn(child, mother, father);
}

internal sealed class NeedsWorkdayHandlerView(OnNeeds<SetWorkdayHandler> current)
    : ICommandHandler<SetWorkdayCommand>
{
    public CommandResult Validate(in SetWorkdayCommand command, in CommandContext context) =>
        current.Value.Validate(command, context);

    public long Apply(in SetWorkdayCommand command, in CommandContext context) =>
        current.Value.Apply(command, context);
}
