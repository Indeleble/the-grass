using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary><c>roads.move_node</c>: the sections of a node are planned again with that node elsewhere (roads
/// rule 11), with the fingerprint of what the player saw of them. The result value is the id of the new node.
/// </summary>
public readonly record struct MoveNodeCommand(
    RoadNodeId Node, Mm2 To, PlanFingerprint Fingerprint) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = EditRoads.DeclarationOf("roads.move_node");

    public static string? CheckShape(in MoveNodeCommand command) =>
        command.Node.Value > 0 ? null : "it names no node";
}

/// <summary><c>roads.split_section</c>: divides a finished section in two at the point of its axis closest to
/// <paramref name="At"/>. The result value is the id of the new node.</summary>
public readonly record struct SplitSectionCommand(RoadSectionId Section, Mm2 At) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = EditRoads.DeclarationOf("roads.split_section");

    public static string? CheckShape(in SplitSectionCommand command) =>
        command.Section.Value > 0 ? null : "it names no section";
}

/// <summary><c>roads.delete_segment</c>: eliminates one section, the segment between two nodes.</summary>
public readonly record struct DeleteSegmentCommand(RoadSectionId Section) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = EditRoads.DeclarationOf("roads.delete_segment");

    public static string? CheckShape(in DeleteSegmentCommand command) =>
        command.Section.Value > 0 ? null : "it names no section";
}

/// <summary><c>roads.delete_segments</c>: eliminates several sections at once, or none.</summary>
/// <param name="Sections">By ascending id and without repeats, so that the order they were marked in does not matter.</param>
public readonly record struct DeleteSegmentsCommand(ImmutableArray<RoadSectionId> Sections) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = EditRoads.DeclarationOf("roads.delete_segments");

    public static string? CheckShape(in DeleteSegmentsCommand command)
    {
        if (command.Sections.IsDefaultOrEmpty)
        {
            return "it names no sections";
        }

        var last = 0L;
        foreach (var section in command.Sections)
        {
            if (section.Value <= last)
            {
                return "its sections are not by ascending id, from 1 and without repeats";
            }

            last = section.Value;
        }

        return null;
    }
}

/// <summary><c>roads.dismantle</c>: eliminates every section of a road.</summary>
public readonly record struct DismantleRoadCommand(RoadId Road) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = EditRoads.DeclarationOf("roads.dismantle");

    public static string? CheckShape(in DismantleRoadCommand command) =>
        command.Road.Value > 0 ? null : "it names no road";
}

/// <summary>The registration of the commands that edit the network, apart from them because a command is only
/// data (ADR-0003 D1).</summary>
public static class EditRoads
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<MoveNodeCommand, RoadNetwork>(MoveNodeCommand.Declaration, MoveNodeCommand.CheckShape);
        types.Register<SplitSectionCommand, RoadNetwork>(
            SplitSectionCommand.Declaration, SplitSectionCommand.CheckShape);
        types.Register<DeleteSegmentCommand, RoadNetwork>(
            DeleteSegmentCommand.Declaration, DeleteSegmentCommand.CheckShape);
        types.Register<DeleteSegmentsCommand, RoadNetwork>(
            DeleteSegmentsCommand.Declaration, DeleteSegmentsCommand.CheckShape);
        types.Register<DismantleRoadCommand, RoadNetwork>(
            DismantleRoadCommand.Declaration, DismantleRoadCommand.CheckShape);
    }

    internal static CommandDeclaration DeclarationOf(string textId) => new(
        textId,
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);
}

/// <summary>Why a command that edits the network is rejected, besides
/// <see cref="RejectionReasons.ResultChanged"/>.</summary>
public static class EditRoadRejections
{
    /// <summary>There is no such node, section or road, or nothing of it is left.</summary>
    public static ReasonCode NoSuchTarget => new(1);

    /// <summary>A section it touches is in a state that does not admit the edit, or its order cannot be given
    /// up.</summary>
    public static ReasonCode NotEditable => new(2);

    /// <summary>The network that would result cannot be built.</summary>
    public static ReasonCode NotBuildable => new(3);
}
