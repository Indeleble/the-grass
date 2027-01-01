using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary><c>terraforming.confirm</c>: a drawn area with the level asked for in each of its cells, and the
/// retaining walls drawn with it.</summary>
/// <param name="Fingerprint">Of what the player saw (<see cref="WorkOrderFingerprint"/>). Missing when the
/// command does not come from a preview, as that of a mod: only the state is checked then.</param>
/// <remarks>Player, mod and validation mode send the same command (terraforming, rule 16).</remarks>
public readonly record struct ConfirmWorkOrderCommand(
    ImmutableArray<TargetCell> Area,
    ImmutableArray<WallLine> Walls = default,
    ImmutableArray<WorkOrderPart> Batch = default,
    PlanFingerprint Fingerprint = default) : ICommand<WorkOrders>
{
    // An order without walls can leave them out: the queue rejects an unset array.
    public ImmutableArray<WallLine> Walls { get; init; } = Walls.IsDefault ? [] : Walls;

    /// <summary>The orders confirmed together with this one, which is the first of the batch.</summary>
    public ImmutableArray<WorkOrderPart> Batch { get; init; } = Batch.IsDefault ? [] : Batch;

    /// <summary>The shapes drawn of what the order digs; an order need not have any.</summary>
    public ImmutableArray<ExcavationShape> Shapes { get; init; } = [];

    public static CommandDeclaration Declaration { get; } = new(
        "terraforming.confirm",
        Version: 9,
        ApplyStage.General,
        [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);

    public static string? CheckShape(in ConfirmWorkOrderCommand command)
    {
        var first = ConfirmWorkOrder.FaultOf(command.Area.AsSpan(), command.Walls)
            ?? ConfirmWorkOrder.FaultOfShapes(command.Shapes);
        if (first is { } fault)
        {
            return fault.Message;
        }

        foreach (var part in command.Batch)
        {
            var faultOfPart = ConfirmWorkOrder.FaultOf(part.Area.AsSpan(), part.Walls)
                ?? ConfirmWorkOrder.FaultOfShapes(part.Shapes);
            if (faultOfPart is { } ofPart)
            {
                return ofPart.Message;
            }
        }

        return null;
    }
}

/// <summary>The registration of <c>terraforming.confirm</c>, apart from the command because a command is only
/// data (ADR-0003 D1).</summary>
public static class ConfirmWorkOrder
{
    public static void Register(CommandTypeRegistry types)
    {
        ArgumentNullException.ThrowIfNull(types);
        types.Register<ConfirmWorkOrderCommand, WorkOrders>(
            ConfirmWorkOrderCommand.Declaration, ConfirmWorkOrderCommand.CheckShape);
    }

    /// <summary>What makes a part of the command unfit to be sent; the query of an order shares it, so as not
    /// to offer what would be refused.</summary>
    internal static ShapeFault? FaultOf(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls)
    {
        walls = walls.IsDefault ? [] : walls;
        if (area.IsEmpty && walls.IsEmpty)
        {
            return ShapeFault.Malformed("it has no cells");
        }

        return FaultOfArea(area) ?? FaultOfWalls(walls);
    }

    /// <summary><see cref="FaultOf"/> without asking for something drawn: the order of a road may move no
    /// ground.</summary>
    internal static ShapeFault? FaultOfDrawn(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls) =>
        FaultOfArea(area) ?? FaultOfWalls(walls.IsDefault ? [] : walls);

    internal static ShapeFault? FaultOfShapes(ImmutableArray<ExcavationShape> shapes) =>
        shapes.IsDefaultOrEmpty || shapes.All(shape => shape.IsWellFormed)
            ? null
            : ShapeFault.Malformed(
                "an excavation shape has no segment, no width, a piece of no segment or an arc over half its chord");

    private static ShapeFault? FaultOfArea(ReadOnlySpan<TargetCell> area)
    {
        var seen = new HashSet<CellIndex>(area.Length);
        foreach (var (cell, _) in area)
        {
            if (!seen.Add(cell))
            {
                return ShapeFault.Malformed($"cell {cell.Value} is repeated");
            }
        }

        return null;
    }

    // A cell holds one wall.
    private static ShapeFault? FaultOfWalls(ImmutableArray<WallLine> walls)
    {
        var seen = new HashSet<CellIndex>();
        foreach (var wall in walls)
        {
            if (FaultOfWall(wall) is { } fault)
            {
                return fault;
            }

            foreach (var cell in wall.Cells)
            {
                if (!seen.Add(cell))
                {
                    return ShapeFault.Malformed($"cell {cell.Value} is in a wall twice");
                }
            }
        }

        return null;
    }

    private static ShapeFault? FaultOfWall(in WallLine wall)
    {
        var (cells, facing, _, height, flatCrown, lengthMm) = wall;
        if (cells.IsDefaultOrEmpty)
        {
            return ShapeFault.Malformed("a wall has no cells");
        }

        if (!Enum.IsDefined(facing))
        {
            return ShapeFault.Malformed($"{(int)facing} is not a facing of a wall");
        }

        if (height <= 0)
        {
            return ShapeFault.TooLow("a wall has no height");
        }

        if (height is not null && flatCrown is not null)
        {
            return ShapeFault.Malformed("a wall asks for both a height and a flat crown");
        }

        // Its cells share out the line in whole millimetres, and none can be left without a length.
        var isTooShort = lengthMm < cells.Length || (wall.Line is { } line && !line.HasAPieceForEach(cells.Length));
        return isTooShort ? ShapeFault.TooLow("a wall is shorter than a millimetre per cell") : null;
    }
}

/// <summary>The shape drawn of one excavation (terraforming, "the shape of what is dug"): the view draws the edges
/// by it, and the simulation digs the same whole cells with it or without it.</summary>
/// <param name="Axis">The vertices of the axis drawn, in millimetres.</param>
/// <param name="Bottom">The level of the floor, the same along the whole axis.</param>
public readonly record struct ExcavationShape(ImmutableArray<Mm2> Axis, int WidthMm, Elevation Bottom)
{
    /// <summary>The line or arc of each segment of the axis; empty when all of them are lines.</summary>
    public ImmutableArray<Primitive> Pieces { get; init; } = [];

    internal bool IsWellFormed => !Axis.IsDefault && Axis.Length > 1 && WidthMm > 0
        && (Pieces.IsDefaultOrEmpty || (Pieces.Length == Axis.Length - 1 && ArcsFitTheirChords()));

    private bool ArcsFitTheirChords()
    {
        for (var at = 0; at < Pieces.Length; at++)
        {
            if (!ArcSampling.FitsItsChord(Axis[at], Axis[at + 1], Pieces[at].SagittaMm))
            {
                return false;
            }
        }

        return true;
    }

    // The encoding of the shapes of one order, the same in the command and in the save.
    internal static void WriteAll(ICanonicalWriter writer, ImmutableArray<ExcavationShape> shapes)
    {
        shapes = shapes.IsDefault ? [] : shapes;
        writer.WriteCount(shapes.Length);
        foreach (var shape in shapes)
        {
            shape.Write(writer);
        }
    }

    internal static ImmutableArray<ExcavationShape> ReadAll(ICanonicalReader reader)
    {
        // Without a capacity: a corrupt count must not reserve memory.
        var shapes = ImmutableArray.CreateBuilder<ExcavationShape>();
        var count = reader.ReadCount();
        for (var at = 0; at < count; at++)
        {
            shapes.Add(Read(reader));
        }

        return shapes.ToImmutable();
    }

    private void Write(ICanonicalWriter writer)
    {
        var axis = Axis.IsDefault ? [] : Axis;
        writer.Write(WidthMm);
        writer.Write(Bottom.Units);
        writer.WriteCount(axis.Length);
        foreach (var point in axis)
        {
            writer.Write(point.X);
            writer.Write(point.Z);
        }

        var pieces = Pieces.IsDefault ? [] : Pieces;
        writer.WriteCount(pieces.Length);
        foreach (var piece in pieces)
        {
            writer.Write(piece.SagittaMm);
        }
    }

    private static ExcavationShape Read(ICanonicalReader reader)
    {
        var width = reader.ReadInt32();
        var bottom = new Elevation(reader.ReadInt32());
        var axis = ImmutableArray.CreateBuilder<Mm2>();
        var points = reader.ReadCount();
        for (var at = 0; at < points; at++)
        {
            axis.Add(new Mm2(reader.ReadInt32(), reader.ReadInt32()));
        }

        var pieces = ImmutableArray.CreateBuilder<Primitive>();
        var count = reader.ReadCount();
        for (var at = 0; at < count; at++)
        {
            pieces.Add(new Primitive(reader.ReadInt32()));
        }

        return new ExcavationShape(axis.ToImmutable(), width, bottom) { Pieces = pieces.ToImmutable() };
    }
}

/// <summary>Why the shape of a command is wrong: the message of its refusal and the reason the query gives.
/// </summary>
internal readonly record struct ShapeFault(ReasonCode Reason, string Message)
{
    public static ShapeFault Malformed(string message) => new(WorkOrderRejections.MalformedOrder, message);

    public static ShapeFault TooLow(string message) => new(WorkOrderRejections.WallTooLow, message);
}

/// <summary>Why a <see cref="ConfirmWorkOrderCommand"/> is rejected.</summary>
public static class WorkOrderRejections
{
    public static ReasonCode NotOnMap => new(1);

    public static ReasonCode BuildingInFootprint => new(2);

    public static ReasonCode HydraulicWork => new(3);

    public static ReasonCode OverlapsWorkOrder => new(4);

    public static ReasonCode BatterDoesNotLand => new(5);

    public static ReasonCode SlopeTooSteep => new(6);

    public static ReasonCode UnknownWallMaterial => new(7);

    public static ReasonCode WallWithoutSupport => new(8);

    /// <summary><c>wall_too_high</c>: a wall asks for more than its material holds.</summary>
    public static ReasonCode WallTooHigh => new(9);

    /// <summary><c>cell_already_walled</c>: a cell of a wall already has a finished one.</summary>
    public static ReasonCode CellAlreadyWalled => new(10);

    /// <summary><c>wall_too_low</c>: a wall asks for a height of zero or less, or for less than a millimetre of
    /// line per cell.</summary>
    public static ReasonCode WallTooLow => new(11);

    /// <summary><c>malformed_order</c>: no command can ask for this; no tool of the game draws it.</summary>
    public static ReasonCode MalformedOrder => new(12);

    /// <summary>The text id of the glossary for a reason; null for a code that is not one of these.</summary>
    public static string? IdOf(ReasonCode reason) => reason switch
    {
        _ when reason == NotOnMap => "not_on_map",
        _ when reason == BuildingInFootprint => "building_in_footprint",
        _ when reason == HydraulicWork => "hydraulic_work",
        _ when reason == OverlapsWorkOrder => "overlaps_work_order",
        _ when reason == BatterDoesNotLand => "batter_does_not_land",
        _ when reason == SlopeTooSteep => "slope_too_steep",
        _ when reason == UnknownWallMaterial => "unknown_wall_material",
        _ when reason == WallWithoutSupport => "wall_without_support",
        _ when reason == WallTooHigh => "wall_too_high",
        _ when reason == CellAlreadyWalled => "cell_already_walled",
        _ when reason == WallTooLow => "wall_too_low",
        _ when reason == MalformedOrder => "malformed_order",
        _ => null,
    };
}
