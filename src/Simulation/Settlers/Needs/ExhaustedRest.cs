using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// The forced sleep of a settler whose rest ran out: it lasts until the rest is above its shortage threshold,
/// whatever the slot (necesidades, rule 18). A step of a settler costs the search of its row.
/// </summary>
public sealed class ExhaustedRest(NeedsDefinition needs) : IHashableState, IDeathEvents
{
    private static readonly Ratio Zero = new(0, 1);

    // The need that sleeping recovers; a mod may have none, and then nobody is ever forced to rest.
    private readonly NeedDefinition? _rest =
        needs.Needs.FirstOrDefault(need => need.Source.Kind == NeedSourceKind.Activity);

    // A row only while the settler is resting; the row itself says it all.
    private readonly ChildTable<SettlerId, byte> _resting = new();

    public string SystemId => "settlers.needs.exhausted_rest";

    /// <summary>One step of a living settler, once per settler and step.</summary>
    /// <param name="settler">The settler.</param>
    /// <param name="previous">What was decided for it in the previous step.</param>
    /// <param name="levels">The level of each need at the start of the step, by need id.</param>
    /// <returns>
    /// Null when its rest does not hold it, so that the caller decides as usual. Otherwise the service it had
    /// started, until it ends, and then sleep at home: it attends to nothing else.
    /// </returns>
    public SettlerActivity? Override(SettlerId settler, SettlerActivity previous, ReadOnlySpan<Ratio> levels)
    {
        if (_rest is not { } rest || !Update(settler, rest, levels[rest.Id]))
        {
            return null;
        }

        // A service being walked to has no steps left yet, so it is dropped.
        return previous.ServiceStepsLeft > 1
            ? previous with { ServiceStepsLeft = previous.ServiceStepsLeft - 1 }
            : new SettlerActivity(ActivityKind.Sleep, Destination.Home, 0);
    }

    /// <returns>Whether its rest keeps it from working at its post.</returns>
    public bool IsResting(SettlerId settler) => !_resting.RowsOf(settler).IsEmpty;

    public void SettlerDied(SettlerId settler) => _resting.RemoveParent(settler);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _resting);
    }

    // Without a need to recover, the saved rows are read past: nothing would ever lift them.
    internal void Import(ICanonicalReader reader) =>
        SettlerRows.Read(reader, _rest is null ? new ChildTable<SettlerId, byte>() : _resting, static _ => default);

    private bool Update(SettlerId settler, NeedDefinition rest, Ratio level)
    {
        var resting = IsResting(settler);
        if (!resting && level <= Zero)
        {
            _resting.Insert(settler, 0, default);
            return true;
        }

        if (resting && level > rest.ShortageThreshold)
        {
            _resting.RemoveParent(settler);
            return false;
        }

        return resting;
    }
}
