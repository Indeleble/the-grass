using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>What the query gives as buildable can be sent: it rejects all that the shape of the command does,
/// also in a part of a batch.</summary>
public class WorkOrderShapeTests
{
    private const int Side = 32;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Height = Elevation.UnitsPerMetre;
    private const int CellCount = 9;
    private const byte Stone = 0;
    private const int TooLow = 11;
    private const int Malformed = 12;

    private static readonly WallLine Sound = new(
        [.. Enumerable.Range(8, CellCount).Select(x => new CellIndex((8 * Side) + x))],
        StepDirection.North,
        Stone,
        Height);

    private static readonly TargetCell Dug = new(new CellIndex((20 * Side) + 8), new Elevation(Ground - Height));

    private static readonly Dictionary<string, (WorkOrderPart Part, int Reason)> Faults = new()
    {
        ["nothing drawn"] = (new([]), Malformed),
        ["a repeated cell of the area"] = (new([Dug, Dug]), Malformed),
        ["a wall with no cells"] = (new([Dug], [Sound with { Cells = [] }]), Malformed),
        ["a wall with unset cells"] = (new([Dug], [Sound with { Cells = default }]), Malformed),
        ["no facing"] = (new([], [Sound with { Facing = (StepDirection)200 }]), Malformed),
        ["no height"] = (new([], [Sound with { HeightUnits = 0 }]), TooLow),
        ["a height and a flat crown"] =
            (new([], [Sound with { FlatCrown = new Elevation(Ground + Height) }]), Malformed),
        ["the least length there is"] = (new([], [Sound with { LengthMm = int.MinValue }]), TooLow),
        ["no length"] = (new([], [Sound with { LengthMm = 0 }]), TooLow),
        ["under a millimetre per cell"] = (new([], [Sound with { LengthMm = CellCount - 1 }]), TooLow),
        ["a cell twice in a wall"] =
            (new([], [Sound with { Cells = Sound.Cells.Add(Sound.Cells[0]) }]), Malformed),
        ["a cell in two walls"] = (new([], [Sound, Sound]), Malformed),
    };

    public static TheoryData<string> FaultNames => [.. Faults.Keys];

    [Theory]
    [MemberData(nameof(FaultNames))]
    public void Evaluate_WhatTheShapeOfTheCommandRejects_IsNotBuildable(string fault)
    {
        var (part, reason) = Faults[fault];
        var command = new ConfirmWorkOrderCommand(part.Area, part.Walls);

        var evaluation = Validation().Evaluate(part.Area.AsSpan(), part.Walls);

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(command));
        Assert.Equal(new ReasonCode(reason), evaluation.Reason);
        Assert.Empty(evaluation.Segments);
        Assert.Empty(evaluation.Walls);
    }

    [Theory]
    [MemberData(nameof(FaultNames))]
    public void EvaluateAll_APartTheShapeRejects_RejectsTheBatch(string fault)
    {
        var (part, reason) = Faults[fault];

        var parts = WorkOrderBatch.EvaluateAll(Validation(), [new WorkOrderPart([Dug]), part]);

        Assert.Equal(new ReasonCode(reason), WorkOrderBatch.Check(parts));
    }

    [Fact]
    public void Evaluate_AMillimetrePerCell_IsBuildableAndCanBeSent()
    {
        var line = Sound with { LengthMm = CellCount };

        var alone = Validation().Evaluate([], [line]);
        var batch = WorkOrderBatch.EvaluateAll(Validation(), [new WorkOrderPart([Dug]), new WorkOrderPart([], [line])]);

        Assert.Null(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [line])));
        Assert.Equal(ReasonCode.None, alone.Reason);
        Assert.Equal(ReasonCode.None, WorkOrderBatch.Check(batch));
    }

    private static WorkOrderValidation Validation()
    {
        var resources = new ResourceState(SurplusDoubles.Catalogue);
        var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
        var terrain = new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(Side, Side, chunkSideCells: 16),
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[Side * Side],
            BottomSubstrate = new byte[Side * Side],
            BottomTop = surface.Select(top => top - (10 * Elevation.UnitsPerMetre)).ToArray(),
            Occupancy = new byte[Side * Side],
        });
        var orders = new WorkOrders();
        Substrate[] substrates =
        [
            new()
            {
                Type = SubstrateType.Soil,
                InfiltrationMmPerDay = new Ratio(1, 1),
                RetentionMmPerM = new Ratio(1, 1),
                PercolationMmPerDay = new Ratio(1, 1),
                LateralMmPerDay = new Ratio(1, 1),
                FieldCapacityPct = new Ratio(1, 1),
                MaxBatterAngleDeg = 45,
            },
        ];

        return new WorkOrderValidation(
            terrain,
            substrates,
            TerraformingSamples.Parameters,
            orders,
            SurplusDoubles.Surplus(terrain, orders, SurplusDoubles.Empty(resources), ["silt"], substrates, Side));
    }
}
