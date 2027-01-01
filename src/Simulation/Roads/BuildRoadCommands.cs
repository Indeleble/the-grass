using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary>A section of a plan as values: the points and primitives of its stroke and what it is built as.
/// </summary>
public readonly record struct BuildRoadSection(
    ImmutableArray<StrokePoint> Points,
    ImmutableArray<Primitive> Primitives,
    int WidthMm,
    int TypeId,
    RoadPlanMode PlanMode,
    RoadProfileMode ProfileMode,
    int? SlopeLimitPpm);

/// <summary><c>roads.build</c>: the sections of a plan and the fingerprint of what the player saw of it
/// (ADR-0003 D7). The result value is the id of the new road.</summary>
public readonly record struct BuildRoadCommand(
    ImmutableArray<BuildRoadSection> Sections, PlanFingerprint Fingerprint) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = new(
        "roads.build",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in BuildRoadCommand command) => BuildRoads.FlawOf(command.Sections);
}

/// <summary>The registration of <c>roads.build</c> and the passage between a plan and its command, apart from
/// the command because a command is only data (ADR-0003 D1).</summary>
public static class BuildRoads
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<BuildRoadCommand, RoadNetwork>(BuildRoadCommand.Declaration, BuildRoadCommand.CheckShape);
    }

    /// <param name="planModes">How each section of the plan was drawn, in its order.</param>
    public static BuildRoadCommand CommandOf(
        RoadPlan plan, ImmutableArray<RoadPlanMode> planModes, PlanFingerprint seen)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return new(
            [.. plan.Sections.Select((section, i) => new BuildRoadSection(
                [.. section.Stroke.Points], [.. section.Stroke.Primitives], section.WidthMm, section.TypeId,
                planModes[i], section.ProfileMode, section.SlopeLimitPpm))],
            seen);
    }

    /// <summary>The plan a well-formed command carries.</summary>
    public static RoadPlan PlanOf(in BuildRoadCommand command) =>
        new([.. command.Sections.Select(section => new RoadPlanSection(
            StrokeOf(section), section.WidthMm, section.TypeId, section.ProfileMode, section.SlopeLimitPpm))]);

    internal static string? FlawOf(ImmutableArray<BuildRoadSection> sections)
    {
        if (sections.IsEmpty)
        {
            return "it has no sections";
        }

        for (var i = 0; i < sections.Length; i++)
        {
            if (FlawOf(sections[i]) is { } flaw)
            {
                return $"section {i}: {flaw}";
            }
        }

        return null;
    }

    private static Stroke StrokeOf(in BuildRoadSection section) =>
        new(section.Points.AsSpan(), section.Primitives.AsSpan());

    private static string? FlawOf(in BuildRoadSection section)
    {
        if (section.Points.IsDefault || section.Primitives.IsDefault)
        {
            return "an array of it is unset";
        }

        if (!Enum.IsDefined(section.PlanMode) || !Enum.IsDefined(section.ProfileMode))
        {
            return "it has an unknown mode";
        }

        if (section.WidthMm <= 0 || section.TypeId < 0 || section.SlopeLimitPpm < 0)
        {
            return "its width, type or slope limit is out of range";
        }

        try
        {
            _ = StrokeOf(section);
        }
        catch (ArgumentException error)
        {
            return error.Message;
        }

        return null;
    }
}

/// <summary><c>roads.cancel</c>: gives up the sections of a road that are not built; what is done stays (roads,
/// states and transitions).</summary>
public readonly record struct CancelRoadCommand(RoadId Road) : ICommand<RoadNetwork>
{
    public static CommandDeclaration Declaration { get; } = new(
        "roads.cancel",
        Version: 1,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in CancelRoadCommand command) =>
        command.Road.Value > 0 ? null : "it names no road";
}

/// <summary>The registration of <c>roads.cancel</c>.</summary>
public static class CancelRoads
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<CancelRoadCommand, RoadNetwork>(CancelRoadCommand.Declaration, CancelRoadCommand.CheckShape);
    }
}

/// <summary>Why a <see cref="CancelRoadCommand"/> is rejected.</summary>
public static class CancelRoadRejections
{
    /// <summary>The road has no section to give up, or the order of one cannot be given up.</summary>
    public static ReasonCode NotCancellable => new(1);
}

/// <summary>Why a <see cref="BuildRoadCommand"/> is rejected, besides
/// <see cref="RejectionReasons.ResultChanged"/>.</summary>
public static class BuildRoadRejections
{
    /// <summary>A part of the plan cannot be built; the preview says why.</summary>
    public static ReasonCode NotBuildable => new(1);

    public static ReasonCode UnknownType => new(2);
}
