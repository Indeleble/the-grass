using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public sealed class AquiferTests
{
    private const long FinePerTenth = 65_536;
    private const long FinePerM3 = 10_000 * FinePerTenth;
    private const int StepsPerDay = 1_440;

    // 25 cells of 4 m2 at 500 m3/ha hold 5 m3.
    private const int CellsPerReach = 25;
    private const long CapacityFine = 5 * FinePerM3;

    private static readonly Ratio OneNaturalDay = new(1, 1);

    // 2 km of channel along x, on a map of 1,000 x 4 cells of 2 m.
    private static readonly GridShape Valley = new(1_000, 4, 4);
    private static readonly Mm2[] StraightLine = [new(0, 4_000), new(2_000_000, 4_000)];

    [Fact]
    public void TwoKilometresOfChannelMakeFourReaches()
    {
        var reaches = Reaches(StraightLine);

        Assert.Equal(4, reaches.Count);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(249, 0, 0)]
    [InlineData(250, 0, 1)]
    [InlineData(499, 3, 1)]
    [InlineData(500, 3, 2)]
    [InlineData(750, 1, 3)]
    [InlineData(999, 2, 3)]
    public void ACellBelongsToTheReachOfItsNearestPointOfTheChannel(int x, int z, int expected)
    {
        var reaches = Reaches(StraightLine);

        Assert.Equal(expected, reaches.ReachOf(Cell(x, z)));
    }

    [Fact]
    public void TheDistanceIsMeasuredAlongTheChannelAcrossABend()
    {
        // 400 m east along the north side, 6 m south and 400 m back west: the return is past 406 m.
        Mm2[] hairpin = [new(0, 1_000), new(400_000, 1_000), new(400_000, 7_000), new(0, 7_000)];
        var reaches = Reaches(hairpin);

        Assert.Equal(0, reaches.ReachOf(Cell(10, 0)));
        Assert.Equal(1, reaches.ReachOf(Cell(10, 3)));
    }

    [Fact]
    public void EveryCellIsCountedInExactlyOneReach()
    {
        var reaches = Reaches(StraightLine);

        Assert.Equal([1_000, 1_000, 1_000, 1_000], Enumerable.Range(0, 4).Select(reaches.CellCountOf));
    }

    [Fact]
    public void TheChannelAndPondCellsOfAReachComeInCellOrder()
    {
        CellIndex[] channel = [Cell(10, 2), Cell(300, 2), Cell(11, 2), Cell(10, 1)];
        var reaches = new AquiferReaches(Valley, StraightLine, channel, zoneLengthM: 500);

        Assert.Equal([Cell(10, 1), Cell(10, 2), Cell(11, 2)], reaches.ChannelCellsOf(0));
        Assert.Equal([Cell(300, 2)], reaches.ChannelCellsOf(1));
    }

    [Fact]
    public void TheCapacityComesFromTheSurfaceOfTheReach()
    {
        var aquifer = AquiferOf(CellsPerReach, 50);

        Assert.Equal(CapacityFine, aquifer.CapacityOf(0));
        Assert.Equal(2 * CapacityFine, aquifer.CapacityOf(1));
    }

    [Fact]
    public void AReachStartsAtTheInitialFractionOfItsCapacity()
    {
        var aquifer = AquiferOf(CellsPerReach);

        Assert.Equal(CapacityFine * 3 / 10, aquifer.VolumeOf(0));
    }

    [Fact]
    public void AHundredThousandCubicMetresDischarge995InOneNaturalDay()
    {
        var aquifer = AquiferOf(CellsFor(200_000));
        aquifer.Restore([100_000 * FinePerM3]);

        var discharge = aquifer.CloseDay([0]);

        // 100,000 x (1 - e^-0.01) = 995.0166 m3; the explicit step would give 1,000.
        Assert.InRange(Assert.Single(discharge) / (double)FinePerM3, 995.0166, 995.0167);
        Assert.Equal(100_000 * FinePerM3, aquifer.VolumeOf(0) + discharge[0]);
    }

    [Fact]
    public void ADayOfTheGameIntegratesTheNaturalDaysItIsWorth()
    {
        var aquifer = AquiferOf(CellsFor(200_000), naturalDays: new Ratio(1_461, 240));
        aquifer.Restore([100_000 * FinePerM3]);

        var discharge = aquifer.CloseDay([0]);

        var expected = 100_000 * (1 - Math.Exp(-0.060875));
        Assert.InRange(Assert.Single(discharge) / (double)FinePerM3, expected - 0.0001, expected + 0.0001);
    }

    [Fact]
    public void PercolationEntersAsAConstantRateAlongTheDay()
    {
        var aquifer = AquiferOf(CellsFor(200_000), naturalDays: new Ratio(6, 1));
        aquifer.Restore([0]);

        var discharge = aquifer.CloseDay([600 * FinePerM3]);

        var kept = 600 * (1 - Math.Exp(-0.06)) / 0.06;
        Assert.InRange(aquifer.VolumeOf(0) / (double)FinePerM3, kept - 0.0001, kept + 0.0001);
        Assert.Equal(600 * FinePerM3, aquifer.VolumeOf(0) + Assert.Single(discharge));
    }

    [Fact]
    public void WhatDoesNotFitLeavesAsDischargeTheSameDay()
    {
        var aquifer = AquiferOf(CellsPerReach);
        aquifer.Restore([CapacityFine]);

        var discharge = aquifer.CloseDay([3 * FinePerM3]);

        Assert.Equal(CapacityFine, aquifer.VolumeOf(0));
        Assert.Equal(3 * FinePerM3, Assert.Single(discharge));
    }

    [Fact]
    public void TheRoomIsWhatIsLeftUpToTheCapacity()
    {
        var aquifer = AquiferOf(CellsPerReach);
        aquifer.Restore([FinePerM3]);

        Assert.Equal(4 * FinePerM3, aquifer.RoomOf(0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(1234)]
    public void TheVolumeStaysInRangeAndTheBalanceIsExact(int seed)
    {
        var random = new Random(seed);
        var aquifer = AquiferOf(CellsPerReach);

        for (var day = 0; day < 2_000; day++)
        {
            var before = aquifer.VolumeOf(0);
            var percolation = random.Next(3) == 0 ? random.NextInt64(2 * CapacityFine) : 0;

            var discharge = Assert.Single(aquifer.CloseDay([percolation]));

            Assert.Equal(before + percolation, aquifer.VolumeOf(0) + discharge);
            Assert.InRange(aquifer.VolumeOf(0), 0, CapacityFine);
            Assert.True(discharge >= 0);

            var held = aquifer.VolumeOf(0);
            var served = aquifer.ServeWells([new WellRequest(1, 0, random.NextInt64(20_000))]);

            Assert.Equal(held, aquifer.VolumeOf(0) + (Assert.Single(served).TenthsOfLitre * FinePerTenth));
            Assert.InRange(aquifer.VolumeOf(0), 0, CapacityFine);
        }
    }

    [Fact]
    public void WellsGetNoMoreThanTheReachHolds()
    {
        var aquifer = AquiferOf(CellsFor(100));
        aquifer.Restore([95 * FinePerM3]);

        var served = aquifer.ServeWells([new WellRequest(1, 0, 200 * 10_000)]);

        Assert.Equal([new WellSupply(1, 95 * 10_000)], served);
        Assert.Equal(0, aquifer.VolumeOf(0));
    }

    [Fact]
    public void WellsAreServedInTheOrderOfTheirIdentifier()
    {
        var aquifer = AquiferOf(CellsFor(100));
        aquifer.Restore([95 * FinePerM3]);

        var served = aquifer.ServeWells([new WellRequest(7, 0, 60 * 10_000), new WellRequest(3, 0, 60 * 10_000)]);

        Assert.Equal([new WellSupply(3, 60 * 10_000), new WellSupply(7, 35 * 10_000)], served);
    }

    [Fact]
    public void TwoWellsWithTheSameIdentifierAreRejected()
    {
        var aquifer = AquiferOf(CellsPerReach);

        Assert.Throws<ArgumentException>(
            () => aquifer.ServeWells([new WellRequest(3, 0, 1), new WellRequest(3, 0, 1)]));
    }

    [Fact]
    public void DuringSettlementTheVolumeDoesNotChangeAndTheDischargeIsThatOfTheFixedVolume()
    {
        var aquifer = AquiferOf(CellsFor(200_000));
        aquifer.Restore([100_000 * FinePerM3]);

        for (var day = 0; day < 30; day++)
        {
            var discharge = aquifer.CloseSettlingDay();

            Assert.InRange(Assert.Single(discharge) / (double)FinePerM3, 995.0166, 995.0167);
            Assert.Equal(100_000 * FinePerM3, aquifer.VolumeOf(0));
        }
    }

    [Fact]
    public void TheFirstDayAfterSettlementChangesTheVolumeAgain()
    {
        var aquifer = AquiferOf(CellsFor(200_000));
        aquifer.Restore([100_000 * FinePerM3]);
        aquifer.CloseSettlingDay();

        aquifer.CloseDay([0]);

        Assert.InRange(aquifer.VolumeOf(0) / (double)FinePerM3, 99_004.98, 99_004.99);
    }

    [Fact]
    public void EveryChannelAndPondCellOfTheReachGetsTheSameInEveryStep()
    {
        var discharge = DischargeOver(Cell(10, 1), Cell(10, 2), Cell(11, 2));
        discharge.BeginDay([995 * FinePerM3, 0, 0, 0]);

        for (var step = 0; step < StepsPerDay; step++)
        {
            var deposits = discharge.TakeStep();

            Assert.Equal([Cell(10, 1), Cell(10, 2), Cell(11, 2)], deposits.Select(deposit => deposit.Cell));
            Assert.Single(deposits.Select(deposit => deposit.Units).Distinct());
        }
    }

    [Fact]
    public void TheDayPoursItsDischargeSpreadOverItsStepsWithoutLosingAny()
    {
        const long dayFine = (995 * FinePerM3) + 12_345;
        var discharge = DischargeOver(Cell(10, 1), Cell(10, 2), Cell(11, 2));
        discharge.BeginDay([dayFine, 0, 0, 0]);

        var steps = Enumerable.Range(0, StepsPerDay)
            .Select(_ => discharge.TakeStep().Sum(deposit => (long)deposit.Units))
            .ToArray();

        Assert.InRange(steps.Max() - steps.Min(), 0, 3);
        Assert.Equal(dayFine, (steps.Sum() * FinePerTenth) + discharge.StateOf(0).OwedFine);
        Assert.InRange(discharge.StateOf(0).OwedFine, 0, (3 * FinePerTenth) - 1);
    }

    [Theory]
    [InlineData(StepsPerDay / 2)]
    [InlineData(StepsPerDay / 4)]
    public void ASmallDischargeIsSpreadAlongTheWholeDay(int tenths)
    {
        var discharge = DischargeOver(Cell(10, 1));
        discharge.BeginDay([tenths * FinePerTenth, 0, 0, 0]);

        var quarters = Enumerable.Range(0, 4)
            .Select(_ => Enumerable.Range(0, StepsPerDay / 4)
                .Sum(_ => discharge.TakeStep().Sum(deposit => (long)deposit.Units)))
            .ToArray();

        Assert.Equal(Enumerable.Repeat(tenths / 4L, 4), quarters);
    }

    [Fact]
    public void WhatDoesNotMakeAWholeShareIsOwedToTheNextDay()
    {
        var discharge = DischargeOver(Cell(10, 1), Cell(10, 2), Cell(11, 2));
        discharge.BeginDay([2 * FinePerTenth, 0, 0, 0]);
        var first = DrainDay(discharge);

        discharge.BeginDay([FinePerTenth, 0, 0, 0]);
        var second = DrainDay(discharge);

        Assert.Equal(0, first);
        Assert.Equal(3, second);
    }

    [Fact]
    public void NothingIsPouredOnceTheDayIsOver()
    {
        var discharge = DischargeOver(Cell(10, 1));
        discharge.BeginDay([10 * FinePerTenth, 0, 0, 0]);

        Assert.Equal(10, DrainDay(discharge));
        Assert.Empty(discharge.TakeStep());
    }

    [Fact]
    public void ADayRestoredHalfWayPoursTheSameAsTheOriginal()
    {
        var original = DischargeOver(Cell(10, 1), Cell(10, 2), Cell(11, 2));
        original.BeginDay([995 * FinePerM3, 0, 0, 0]);
        for (var step = 0; step < 500; step++)
        {
            original.TakeStep();
        }

        var restored = DischargeOver(Cell(10, 1), Cell(10, 2), Cell(11, 2));
        restored.Restore([.. Enumerable.Range(0, 4).Select(original.StateOf)]);

        Assert.NotEqual(0, restored.StateOf(0).StepsLeft);
        for (var step = 500; step < StepsPerDay; step++)
        {
            Assert.Equal(original.TakeStep(), restored.TakeStep());
        }
    }

    [Fact]
    public void AReachWithoutChannelCellsCannotBeGivenDischarge()
    {
        var discharge = DischargeOver(Cell(10, 1));

        Assert.Throws<ArgumentException>(() => discharge.BeginDay([0, FinePerTenth, 0, 0]));
    }

    private static long DrainDay(ReachDischarge discharge) =>
        Enumerable.Range(0, StepsPerDay).Sum(_ => discharge.TakeStep().Sum(deposit => (long)deposit.Units));

    private static ReachDischarge DischargeOver(params CellIndex[] channel) =>
        new(new AquiferReaches(Valley, StraightLine, channel, zoneLengthM: 500), StepsPerDay);

    private static AquiferReaches Reaches(IReadOnlyList<Mm2> centreLine) => new(Valley, centreLine, [], 500);

    private static CellIndex Cell(int x, int z) => Valley.IndexOf(new GridCell(x, z));

    // At 500 m3/ha a cell of 4 m2 holds 0.2 m3.
    private static int CellsFor(int capacityM3) => capacityM3 * 5;

    private static Aquifer AquiferOf(params int[] cellsPerReach) => AquiferOf(OneNaturalDay, cellsPerReach);

    private static Aquifer AquiferOf(int cells, Ratio naturalDays) => AquiferOf(naturalDays, [cells]);

    private static Aquifer AquiferOf(Ratio naturalDays, int[] cellsPerReach) => new(
        new HydrologyAquiferParameters
        {
            ZoneLengthM = 500,
            CapacityM3PerHa = 500,
            DischargePerDay = new Ratio(1, 100),
            InitialLevelFraction = new Ratio(3, 10),
        },
        naturalDays,
        cellsPerReach);
}
