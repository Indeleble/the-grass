using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Session;

/// <summary>What the command types of resources are built with: their content and their flows.</summary>
internal sealed record ResourceCommandContent(
    IContentTable<ResourceDefinition> Resources, IContentTable<ReturnForm> ReturnForms, StockFlowOwners Flows)
{
    public LotVariantCodec Variants { get; } = new(Resources);

    public StockFlowCodec FlowCodec { get; } = new(Flows);
}

/// <summary>The commands of one game: its registry, its queue and how they are saved.</summary>
internal sealed record SessionQueue(
    CommandTypeRegistry Types, CommandQueue Queue, CommandCodecs Codecs, ResourceCommandContent Resources);

/// <summary>
/// Step 3 of ADR-0029 D3: command types, emitters, queue and codecs. The handlers are added once the states they
/// write exist (<see cref="SessionStates"/>).
/// </summary>
internal static class SessionCommands
{
    /// <summary>The ids the systems send commands as.</summary>
    public const string LifecycleEmitter = "settlers.lifecycle";

    public const string NeedsEmitter = NeedsLifecycleEvents.SystemId;

    // [PREGUNTA: aplicada la recomendada — the emitter of the creation of ADR-0024, which nothing names yet]
    public const string CreationEmitter = "game.creation";

    public static SessionQueue Mount(SessionBase game, IEnumerable<string> modIds)
    {
        var emitters = new EmitterTable(
            [CreationEmitter, LifecycleEmitter, NeedsEmitter, SessionTerraforming.Emitter], modIds);
        var resources = game.Table<ResourceDefinition>();

        // No system with code owns a flow yet.
        var flows = new StockFlowOwners(emitters, resources.IdOf);
        flows.Close();
        var content = new ResourceCommandContent(resources, game.Table<ReturnForm>(), flows);
        var types = Types(game.Time, content);
        var codecs = Codecs(types, content);
        SessionTerraforming.AddCodecs(codecs, content.Variants, game.Request.Terrain.SubstrateIds);
        RequireCodecs(types, codecs);
        return new SessionQueue(types, new CommandQueue(types, emitters), codecs, content);
    }

    // Every command of the game, and closed.
    private static CommandTypeRegistry Types(WorldTimeParameters time, ResourceCommandContent resources)
    {
        var types = new CommandTypeRegistry(time.WorldStepSeconds);

        // Any age the constructor takes is a well-formed founder.
        types.Register<CreateFounderCommand, SettlerTable>(
            CreateFounderCommand.Declaration, (in CreateFounderCommand _) => null);
        types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
        types.Register<GiveBirthCommand, SettlerTable>(GiveBirthCommand.Declaration, GiveBirthCommand.CheckShape);
        types.Register<SetWorkdayCommand, DayScheduleBook>(
            SetWorkdayCommand.Declaration, SetWorkdayCommand.CheckShape);
        ResourceCommands.Register(types, resources.Variants, resources.FlowCodec, resources.ReturnForms);
        ReservationCommands.Register(types, resources.Variants);
        TransferCommands.Register(types, resources.Variants, resources.FlowCodec);
        SessionTerraforming.Register(types, resources.Variants);
        BuildRoads.Register(types);
        CancelRoads.Register(types);
        EditRoads.Register(types);
        BuildDitches.Register(types);
        types.Close();
        return types;
    }

    private static CommandCodecs Codecs(CommandTypeRegistry types, ResourceCommandContent resources)
    {
        var codecs = new CommandCodecs(types);
        LifecycleCommandCodecs.AddTo(codecs);
        NeedsCommandCodecs.AddTo(codecs);
        ResourceCommandCodecs.AddTo(codecs, resources.Variants, resources.FlowCodec, resources.ReturnForms);
        ReservationCommandCodecs.AddTo(codecs, resources.Variants);
        TransferCommandCodecs.AddTo(codecs, resources.Variants, resources.FlowCodec);
        BuildRoadCodecs.AddTo(codecs);
        CancelRoadCodecs.AddTo(codecs);
        EditRoadCodecs.AddTo(codecs);
        BuildDitchCodecs.AddTo(codecs);
        return codecs;
    }

    /// <summary>A command without a codec would only fail at the first midday, when it is hashed.</summary>
    public static void RequireCodecs(CommandTypeRegistry types, CommandCodecs codecs)
    {
        var missing = types.Registrations.Where(command => !codecs.Covers(command.CommandType))
            .Select(command => $"'{command.Declaration.TextId}'")
            .ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"Commands without a codec: {string.Join(", ", missing)}.");
        }
    }
}
