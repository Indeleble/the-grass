using System;
using System.Collections.Generic;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Mods;

/// <summary>
/// The commands of one mod across the boundary of ModApi (ADR-0021 D7). The typed facades of the host turn each
/// call of the mod into an internal command and send it here; the mod reads back what it gave. Both only work
/// while a <see cref="ModCommandScope"/> of that mod is open.
/// </summary>
public sealed class ModCommandBridge : ICommandResults
{
    private readonly ICommandOutcomes _outcomes;
    private readonly CommandSink _sink;
    private readonly string _modId;
    private readonly IReadOnlyDictionary<ReasonCode, string> _reasonIds;

    /// <summary>
    /// <paramref name="reasonIds"/> holds the text id of every rejection reason of the commands that mods can
    /// send, apart from those in <see cref="RejectionReasons"/>.
    /// </summary>
    public ModCommandBridge(CommandQueue queue, string modId, IReadOnlyDictionary<ReasonCode, string> reasonIds)
    {
        _outcomes = queue.Outcomes;
        _sink = (CommandSink)queue.SinkForMod(modId);
        _modId = modId;
        _reasonIds = reasonIds;
    }

    public ModCommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct
    {
        RequireOpenCall();
        return new ModCommandTicket(_modId, _sink.Emit(in command).Sequence);
    }

    public bool TryGet(ModCommandTicket ticket, out ModCommandResult result)
    {
        RequireOpenCall();
        var own = new CommandTicket(CommandOrigin.Mod, _sink.Emitter, ticket.Sequence);
        if (!string.Equals(ticket.ModId, _modId, StringComparison.Ordinal) || !_outcomes.TryGet(own, out var outcome))
        {
            result = default;
            return false;
        }

        result = new ModCommandResult(outcome.Applied, ReasonIdOf(outcome.Reason), outcome.ResultValue);
        return true;
    }

    private void RequireOpenCall()
    {
        if (!_sink.IsHolding)
        {
            throw new InvalidOperationException($"Mod '{_modId}' used a service outside a call of the host.");
        }
    }

    private string ReasonIdOf(ReasonCode reason)
    {
        if (reason == ReasonCode.None)
        {
            return string.Empty;
        }

        if (reason == RejectionReasons.ResultChanged)
        {
            return "result_changed";
        }

        if (reason == RejectionReasons.TripDiscarded)
        {
            return "trip_discarded";
        }

        return _reasonIds.TryGetValue(reason, out var textId)
            ? textId
            : throw new InvalidOperationException($"Rejection reason {reason.Id} has no text id.");
    }
}
