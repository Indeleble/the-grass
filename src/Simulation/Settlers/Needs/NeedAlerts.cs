using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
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

/// <summary>
/// The settlers in shortage of each need, and the urgent ones with nowhere to serve it (necesidades, rules 20 and
/// 24). It publishes what is already happening, and only when who is affected or the cause changes. A settler costs
/// O(needs) a step, and only the urgent ones ask for a source.
/// </summary>
public sealed class NeedAlerts : IHashableState, IDeathEvents
{
    private readonly NeedStates _states;
    private readonly INeedShortfalls _shortfalls;
    private readonly NeedSourceKind[] _sources;

    // By need id; null for a condition, and out of stock also for what is not served from a source.
    private readonly Group?[] _shortage;
    private readonly Group?[] _outOfStock;

    // Every group of both, in publication order.
    private readonly Group[] _groups;

    public NeedAlerts(NeedsDefinition needs, INeedShortfalls shortfalls)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(shortfalls);
        _states = new NeedStates(needs);
        _shortfalls = shortfalls;
        _sources = [.. needs.Needs.Select(need => need.Source.Kind)];
        _shortage = [.. needs.Needs.Select(need => need.Kind == NeedKind.Level
            ? new Group(new NeedAlertKey(NeedAlertKind.Shortage, need.Id))
            : null)];
        _outOfStock = [.. needs.Needs.Select(need => need.Source.Kind is NeedSourceKind.Water or NeedSourceKind.ResourceTag
            ? new Group(new NeedAlertKey(NeedAlertKind.OutOfStock, need.Id))
            : null)];
        _groups = [.. _shortage.Concat(_outOfStock).OfType<Group>()];
    }

    public string SystemId => "settlers.needs.alerts";

    /// <summary>One step of a living settler, with the levels it ends the step with.</summary>
    public void Observe(SettlerId settler, ReadOnlySpan<Ratio> levels)
    {
        for (var need = 0; need < _shortage.Length; need++)
        {
            if (_shortage[need] is not { } shortage)
            {
                continue;
            }

            var state = _states.StateOf(need, levels[need]);
            shortage.Set(settler, state >= NeedState.Deprived);

            // Still without a source once in shortage, so the alert outlasts the urgent state.
            _outOfStock[need]?.Set(
                settler, state >= NeedState.Urgent && _shortfalls.LacksSource(settler, need));
        }
    }

    /// <summary>Once per step, after every settler: shortages first, each kind by need id.</summary>
    public void Publish(INeedAlertSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);

        // The shortages read the changes of the other kind, so they go first.
        for (var need = 0; need < _shortage.Length; need++)
        {
            _shortage[need]?.PublishTo(sink, CauseOf(need));
        }

        foreach (var group in _outOfStock)
        {
            group?.PublishTo(sink, lacksWater: false);
        }
    }

    public void SettlerDied(SettlerId settler)
    {
        foreach (var group in _groups)
        {
            group.Set(settler, false);
        }
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        foreach (var group in _groups)
        {
            group.WriteState(writer);
        }
    }

    /// <param name="reader">The saved groups.</param>
    /// <param name="shortageNeeds">The current id of each need with a shortage group in the save, in order.</param>
    /// <param name="stockNeeds">The same for the out of stock groups.</param>
    internal void Import(ICanonicalReader reader, int[] shortageNeeds, int[] stockNeeds)
    {
        foreach (var need in shortageNeeds)
        {
            _shortage[need]!.Import(reader);
        }

        foreach (var need in stockNeeds)
        {
            _outOfStock[need]!.Import(reader);
        }
    }

    // Only a shortage of water has a cause: some settler of it has no visible water within reach.
    private bool CauseOf(int need)
    {
        if (_sources[need] != NeedSourceKind.Water
            || _shortage[need] is not { } shortage
            || _outOfStock[need] is not { } missing)
        {
            return false;
        }

        // Neither list has changed, so neither has the answer.
        return shortage.Changed || missing.Changed ? shortage.SharesASettlerWith(missing) : shortage.LacksWater;
    }

    private sealed class Group(NeedAlertKey key)
    {
        // By ascending id.
        private readonly List<SettlerId> _settlers = [];
        private bool _published;

        public bool Changed { get; private set; }

        public bool LacksWater { get; private set; }

        public void Set(SettlerId settler, bool affected)
        {
            var index = _settlers.BinarySearch(settler);
            if (affected && index < 0)
            {
                _settlers.Insert(~index, settler);
                Changed = true;
            }
            else if (!affected && index >= 0)
            {
                _settlers.RemoveAt(index);
                Changed = true;
            }
        }

        public bool SharesASettlerWith(Group other)
        {
            foreach (var settler in _settlers)
            {
                if (other._settlers.BinarySearch(settler) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public void PublishTo(INeedAlertSink sink, bool lacksWater)
        {
            if (!Changed && lacksWater == LacksWater)
            {
                return;
            }

            (Changed, LacksWater) = (false, lacksWater);
            if (_settlers.Count > 0)
            {
                _published = true;
                sink.Appear(key, CollectionsMarshal.AsSpan(_settlers), lacksWater);
            }
            else if (_published)
            {
                _published = false;
                sink.Resolve(key);
            }
        }

        public void Import(ICanonicalReader reader)
        {
            var count = reader.ReadCount();
            for (var at = 0; at < count; at++)
            {
                _settlers.Add(new SettlerId(reader.ReadInt64()));
            }

            _published = reader.ReadBoolean();
            Changed = reader.ReadBoolean();
            LacksWater = reader.ReadBoolean();
        }

        public void WriteState(ICanonicalWriter writer)
        {
            writer.WriteCount(_settlers.Count);
            foreach (var settler in _settlers)
            {
                writer.Write(settler.Value);
            }

            writer.Write(_published);
            writer.Write(Changed);
            writer.Write(LacksWater);
        }
    }
}
