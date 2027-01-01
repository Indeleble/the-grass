using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public class WaterContractsTests
{
    private static readonly GridShape Shape = new(32, 16, 16);

    [Fact]
    public void NewState_HasNoWaterAndNoFlow()
    {
        var state = new WaterState(Shape);

        for (var i = 0; i < Shape.CellCount; i++)
        {
            Assert.Equal(0, state.WaterAt(new CellIndex(i)));
        }

        for (var i = 0; i < Shape.FaceCount; i++)
        {
            Assert.Equal(0.0, state.FlowAt(new FaceIndex(i)));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void Water_IsKeptPerCellInWholeUnits(int units)
    {
        var state = new WaterState(Shape);
        var last = new CellIndex(Shape.CellCount - 1);

        state.SetWater(last, units);

        Assert.Equal(units, state.WaterAt(last));
        Assert.Equal(0, state.WaterAt(new CellIndex(0)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NegativeWater_IsRejected(int units)
    {
        var state = new WaterState(Shape);

        Assert.Throws<ArgumentOutOfRangeException>(() => state.SetWater(new CellIndex(0), units));
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(-2.5)]
    public void Flow_IsStoredWithSinglePrecisionPerEastAndSouthFace(double flow)
    {
        var state = new WaterState(Shape);
        var cell = new CellIndex(5);

        state.SetFlow(Shape.SouthFace(cell), flow);

        Assert.Equal((double)(float)flow, state.FlowAt(Shape.SouthFace(cell)));
        Assert.Equal(0.0, state.FlowAt(Shape.EastFace(cell)));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(1e39)]
    public void FlowThatCannotBeStored_IsRejected(double flow)
    {
        var state = new WaterState(Shape);

        Assert.Throws<ArgumentOutOfRangeException>(() => state.SetFlow(new FaceIndex(0), flow));
    }

    [Fact]
    public void CellOrFaceBeyondTheMap_IsRejected()
    {
        var state = new WaterState(Shape);

        Assert.Throws<ArgumentOutOfRangeException>(() => state.WaterAt(new CellIndex(Shape.CellCount)));
        Assert.Throws<ArgumentOutOfRangeException>(() => state.FlowAt(new FaceIndex(Shape.FaceCount)));
    }

    [Fact]
    public void Solver_ExposesTheContractOfTheWaterAdr()
    {
        var expected = new[]
        {
            "Void Load(WaterState)",
            "Void BeginStep(Int64, WaterStepInput, Int32)",
            "Int32 Advance(Int32)",
            "Boolean TryTakeSummary(Int64, WaterChunkSummary ByRef)",
            "WaterChunkSummary WaitSummary(Int64)",
            "Void RequestSheet(Int64)",
            "Boolean TryTakeSheet(WaterSheet ByRef)",
            "WaterSheet WaitSheet(Int64)",
            "WaterState ExportState()",
            // Of ADR-0013 D2 and D10 (hidrología 032b), with a body for the solvers without soil moisture.
            "Boolean get_RunsSoilMoisture()",
            "IReadOnlyList`1 TakePercolation()",
        };

        var actual = typeof(IWaterSolver).GetMethods().Select(Signature);

        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
        Assert.Contains(typeof(IDisposable), typeof(IWaterSolver).GetInterfaces());
    }

    [Fact]
    public void StepInput_KeepsEveryListGivenInCanonicalOrder()
    {
        var input = new WaterStepInput
        {
            ElevationEdits = [Edit(1), Edit(2)],
            Withdrawals = [Take(1, 0, 0), Take(1, 0, 1), Take(1, 1, 0), Take(2, 0, 0)],
            Transfers = [Move(1, 0, 0), Move(1, 0, 1), Move(1, 1, 0), Move(2, 0, 0)],
            Deposits = [Add(1), Add(2)],
            Rain = [Fall(0), Fall(1)],
        };

        Assert.Equal(2, input.ElevationEdits.Count);
        Assert.Equal(4, input.Withdrawals.Count);
        Assert.Equal(4, input.Transfers.Count);
        Assert.Equal(2, input.Deposits.Count);
        Assert.Equal(2, input.Rain.Count);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(1, 1)]
    public void ElevationEdits_OutOfCellOrderOrRepeated_AreRejected(int first, int second)
    {
        Assert.Throws<ArgumentException>(() => new WaterStepInput { ElevationEdits = [Edit(first), Edit(second)] });
    }

    [Theory]
    [InlineData(2, 0, 0, 1, 0, 0)]
    [InlineData(1, 1, 0, 1, 0, 0)]
    [InlineData(1, 0, 1, 1, 0, 0)]
    [InlineData(1, 0, 0, 1, 0, 0)]
    public void WithdrawalsAndTransfers_OutOfCellSystemRequesterOrderOrRepeated_AreRejected(
        int cell, int system, long requester, int nextCell, int nextSystem, long nextRequester)
    {
        Assert.Throws<ArgumentException>(() => new WaterStepInput
        {
            Withdrawals = [Take(cell, system, requester), Take(nextCell, nextSystem, nextRequester)],
        });
        Assert.Throws<ArgumentException>(() => new WaterStepInput
        {
            Transfers = [Move(cell, system, requester), Move(nextCell, nextSystem, nextRequester)],
        });
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(1, 1)]
    public void DepositsAndRain_OutOfOrderOrRepeated_AreRejected(int first, int second)
    {
        Assert.Throws<ArgumentException>(() => new WaterStepInput { Deposits = [Add(first), Add(second)] });
        Assert.Throws<ArgumentException>(() => new WaterStepInput { Rain = [Fall(first), Fall(second)] });
    }

    [Fact]
    public void StepInput_IsNotChangedByLaterChangesToTheCallerList()
    {
        var deposits = new List<WaterDeposit> { Add(2) };
        var input = new WaterStepInput { Deposits = deposits };

        deposits.Add(Add(1));

        Assert.Equal([Add(2)], input.Deposits);
    }

    [Fact]
    public void EmptyStepInput_HasEveryListEmpty()
    {
        var input = new WaterStepInput();

        Assert.Empty(input.ElevationEdits);
        Assert.Empty(input.Withdrawals);
        Assert.Empty(input.Transfers);
        Assert.Empty(input.Deposits);
        Assert.Empty(input.Rain);
    }

    [Fact]
    public void ChunkSummary_CarriesDepthVolumeWetCellsAndSurfacePerChunk()
    {
        var first = new ChunkWater(5, 3_000_000_000L, 256, new Elevation(-40));
        var second = new ChunkWater(0, 0, 0, new Elevation(0));

        var summary = new WaterChunkSummary(7, [first, second]);

        Assert.Equal(7, summary.Step);
        Assert.Equal(2, summary.ChunkCount);
        Assert.Equal(first, summary.At(new TerrainChunk(0)));
        Assert.Equal(second, summary.At(new TerrainChunk(1)));
        Assert.Equal(5, first.MaxDepthTenthsOfMillimetre);
        Assert.Equal(3_000_000_000L, first.VolumeUnits);
        Assert.Equal(256, first.WetCells);
        Assert.Equal(new Elevation(-40), first.MaxSurface);
    }

    private static string Signature(System.Reflection.MethodInfo method) =>
        $"{method.ReturnType.Name} {method.Name}"
        + $"({string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name.Replace("&", " ByRef")))})";

    private static BedElevationEdit Edit(int cell) => new(new CellIndex(cell), new Elevation(100));

    private static WaterWithdrawal Take(int cell, int system, long requester) =>
        new(new CellIndex(cell), system, requester, 10);

    private static WaterTransfer Move(int source, int system, long requester) =>
        new(new CellIndex(source), new CellIndex(9), system, requester, 10);

    private static WaterDeposit Add(int cell) => new(new CellIndex(cell), 10);

    private static RegionalRain Fall(int region) => new(region, 10);
}
