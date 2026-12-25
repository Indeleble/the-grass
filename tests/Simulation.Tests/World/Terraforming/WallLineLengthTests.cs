using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>The face of an oblique wall follows the line drawn, not the eight directions (rule 9, F5).</summary>
public class WallLineLengthTests
{
    private const int Side = 32;
    private const int Centre = 16;
    private const int CellMm = 2_000;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Height = Elevation.UnitsPerMetre;
    private const int CellCount = 9;
    private const byte Stone = 0;

    // Every octant with its edges, and with them both senses of each line.
    public static TheoryData<int> Angles =>
        [0, 30, 45, 60, 90, 120, 135, 150, 180, 210, 225, 240, 270, 300, 315, 330];

    // CA-H050-1
    [Theory]
    [MemberData(nameof(Angles))]
    public void Evaluate_AnObliqueWall_WorksTheFaceOfItsLine(int degrees)
    {
        var line = Oblique(degrees);

        var evaluation = Evaluate(line);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        Assert.Equal(
            SharesOf(line.LengthMm!.Value, CellCount).Select(length => WorkOf(FaceCm2(length))),
            evaluation.Segments.Where(segment => segment.Task == SegmentTask.Wall).Select(segment => segment.Work));
    }

    // CA-H050-1
    [Theory]
    [MemberData(nameof(Angles))]
    public void Evaluate_AnObliqueWall_HasTheLengthAndTheFaceOfItsLine(int degrees)
    {
        var line = Oblique(degrees);
        var length = line.LengthMm!.Value;

        var sections = Assert.Single(Evaluate(line).Walls).Sections;

        Assert.Equal(line.Cells, sections.Select(section => section.Cell));
        Assert.Equal(length, sections.Sum(section => section.LengthMm));
        var lost = FaceCm2(length) - sections.Sum(section => FaceCm2(section.LengthMm));
        Assert.InRange(lost, 0, CellCount - 1);
    }

    // CA-H050-2: the last one does not fit in 32 bits once multiplied by the cells.
    [Theory]
    [InlineData(CellCount)]
    [InlineData(20_785)]
    [InlineData(20_789)]
    [InlineData(int.MaxValue)]
    public void Evaluate_ALengthThatDoesNotDivide_IsSharedOutToTheMillimetre(int lengthMm)
    {
        var lengths = LengthsOf(Oblique(30) with { LengthMm = lengthMm });

        Assert.Equal(lengthMm, lengths.Sum(length => (long)length));
        Assert.InRange(lengths.Max() - lengths.Min(), 0, 1);
    }

    // CA-H050-2, D101
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(CellCount - 1)]
    public void Evaluate_ACellWithoutASection_KeepsItsShareOfTheLine(int without)
    {
        const int LengthMm = 20_789;
        var line = Oblique(30) with
        {
            HeightUnits = null,
            FlatCrown = new Elevation(Ground + Height),
            LengthMm = LengthMm,
        };
        var shares = SharesOf(LengthMm, CellCount);

        var raised = new TargetCell(line.Cells[without], new Elevation(Ground + Height));
        var sections = Assert.Single(Evaluate(line, raised).Walls).Sections;

        Assert.Equal(line.Cells.RemoveAt(without), sections.Select(section => section.Cell));
        Assert.Equal(shares.RemoveAt(without), sections.Select(section => section.LengthMm));
        Assert.Equal(LengthMm - shares[without], sections.Sum(section => section.LengthMm));
    }

    // Both senses of a face are the same wall.
    [Theory]
    [InlineData(StepDirection.North, StepDirection.South)]
    [InlineData(StepDirection.NorthEast, StepDirection.SouthWest)]
    [InlineData(StepDirection.NorthWest, StepDirection.SouthEast)]
    [InlineData(StepDirection.East, StepDirection.West)]
    public void Evaluate_BothSensesOfAFace_MeasureTheSame(StepDirection one, StepDirection other)
    {
        var line = Oblique(30) with { LengthMm = 20_789 };

        Assert.Equal(LengthsOf(line with { Facing = one }), LengthsOf(line with { Facing = other }));
    }

    // CA-H050-3
    [Theory]
    [InlineData(StepDirection.North)]
    [InlineData(StepDirection.East)]
    [InlineData(StepDirection.NorthEast)]
    [InlineData(StepDirection.NorthWest)]
    [InlineData(StepDirection.SouthEast)]
    public void Evaluate_AWallWithoutALength_MeasuresByItsFacing(StepDirection facing)
    {
        var lengths = LengthsOf(Oblique(30) with { Facing = facing, LengthMm = null });

        Assert.Equal(Enumerable.Repeat(StepGeometry.LengthMm(facing), CellCount), lengths);
    }

    // CA-H050-4
    [Fact]
    public void Codec_WritesAndReadsBackTheLength_AlsoInABatch()
    {
        var line = Oblique(30);
        var command = new ConfirmWorkOrderCommand(
            [],
            [line, new WallLine([new CellIndex(1)], StepDirection.North, Stone)],
            [new WorkOrderPart([], [new WallLine([new CellIndex(2)], StepDirection.East, Stone, LengthMm: 2_309)])]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal([line.LengthMm, null], read.Walls.Select(wall => wall.LengthMm));
        Assert.Equal(line.Cells, read.Walls[0].Cells);
        Assert.Equal(2_309, Assert.Single(Assert.Single(read.Batch).Walls).LengthMm);
    }

    // CA-H050-4
    [Fact]
    public void Codec_ReadsVersionSixAsWallsWithoutALength()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(6);
        writer.WriteCount(0);
        writer.WriteCount(1);
        writer.Write((byte)StepDirection.North);
        writer.Write(Stone);
        writer.Write((byte)1);
        writer.Write(Height);
        writer.Write((byte)0);
        writer.WriteCount(1);
        writer.Write(7);
        writer.WriteCount(0);
        writer.Write(true);
        writer.Write(5L);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        var wall = Assert.Single(read.Walls);
        Assert.Null(wall.LengthMm);
        Assert.Equal(Height, wall.HeightUnits);
        Assert.Equal([new CellIndex(7)], wall.Cells);
        Assert.Equal(5UL, read.Fingerprint.Value);
    }

    // CA-H050-4
    [Theory]
    [InlineData(int.MinValue, false)]
    [InlineData(0, false)]
    [InlineData(CellCount - 1, false)]
    [InlineData(CellCount, true)]
    [InlineData(null, true)]
    public void CheckShape_ALengthUnderAMillimetrePerCell_IsRejected(int? lengthMm, bool accepted)
    {
        var line = Oblique(30) with { LengthMm = lengthMm };

        Assert.Equal(accepted, ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [line])) is null);
        Assert.Equal(
            accepted,
            ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand(
                [new TargetCell(new CellIndex(0), new Elevation(Ground))],
                default,
                [new WorkOrderPart([], [line])])) is null);
    }

    // A free wall with one cell for each step of the longer axis, that starts at the centre of the map.
    private static WallLine Oblique(int degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var longer = Math.Max(Math.Abs(sin), Math.Abs(cos));
        var cells = Enumerable.Range(0, CellCount).Select(step => new CellIndex(
            ((Centre + (int)Math.Round(step * sin / longer)) * Side) + Centre + (int)Math.Round(step * cos / longer)));
        var facing = Math.Abs(cos) > Math.Abs(sin) ? StepDirection.North : StepDirection.East;

        return new WallLine(
            [.. cells], facing, Stone, Height, LengthMm: (int)Math.Round(CellCount * CellMm / longer));
    }

    private static ImmutableArray<int> SharesOf(int lengthMm, int cells) =>
        [.. Enumerable.Range(0, cells).Select(
            at => (int)(((long)lengthMm * (at + 1) / cells) - ((long)lengthMm * at / cells)))];

    private static long FaceCm2(int lengthMm) => WallMaterial.FaceAreaCm2(lengthMm, Height);

    private static Duration WorkOf(long areaCm2)
    {
        var parameters = TerraformingSamples.Parameters;
        var face = new WallFace(parameters.WallMaterials[Stone].ResourceId, areaCm2);
        return SegmentWork.Of(parameters, new SegmentQuantities { WallsBuilt = [face] }, plantRemovalWork: default);
    }

    private static int[] LengthsOf(WallLine line) =>
        [.. Assert.Single(Evaluate(line).Walls).Sections.Select(section => section.LengthMm)];

    private static WorkOrderEvaluation Evaluate(WallLine wall, params TargetCell[] area)
    {
        var resources = new ResourceState(SurplusDoubles.Catalogue);
        var terrain = FlatTerrain();
        var orders = new WorkOrders();
        Substrate[] substrates = [Silt()];
        var validation = new WorkOrderValidation(
            terrain,
            substrates,
            TerraformingSamples.Parameters,
            orders,
            SurplusDoubles.Surplus(
                terrain, orders, SurplusDoubles.Empty(resources), ["silt"], substrates, Side));

        return validation.Evaluate(area, [wall]);
    }

    private static Substrate Silt() => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = 45,
    };

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static TerrainGrid FlatTerrain()
    {
        var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
        return new TerrainGrid(new InitialTerrain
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
    }
}
