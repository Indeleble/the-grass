using System;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// What a step of the twin allocates in its summary and its sources (historia 050, CA-H050-2; m2 of the review r354):
/// measured on the thread, once warm, as the other allocation tests of the project.
/// </summary>
public sealed class WaterStepAllocationTests
{
    private const int Side = 64;
    private const int ChunkSide = 16;
    private const long BedUnits = 1_000_000;

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);

    // The array of the summary is the summarizer's own, filled again each step; a chunk is walked without a delegate.
    [Fact]
    public void SummarizingTheActiveChunks_AllocatesNothing_OnceWarm()
    {
        var (summarizer, active, state) = Summarizing();
        _ = summarizer.Summarize(active, state);

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = summarizer.Summarize(active, state);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // Reusing the array changes nothing it reads: the same as the summary made from scratch.
    [Fact]
    public void SummarizingTheActiveChunks_ReadsAsTheSummaryFromScratch()
    {
        var (summarizer, active, state) = Summarizing();
        _ = summarizer.Summarize(active, state);
        state.SetWater(new CellIndex(Side + 1), 77);

        var reused = summarizer.Summarize(active, state).ToArray();

        Assert.Equal(WaterChunkSummarizer.Summarize(state, Bed()), reused);
    }

    // The arrivals by cell are worked out once a step, by the check before the step; applying the sources does not
    // group them again, so what it allocates does not grow with them.
    [Fact]
    public void ApplyingTheSources_AllocatesTheSame_WhateverTheArrivals()
    {
        var one = Arriving(1);
        var many = Arriving(Shape.CellCount / 2);
        _ = WaterSources.Apply(new WaterState(Shape), one);
        _ = WaterSources.Apply(new WaterState(Shape), many);
        var oneState = new WaterState(Shape);
        var manyState = new WaterState(Shape);

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = WaterSources.Apply(oneState, one);
        var ofOne = GC.GetAllocatedBytesForCurrentThread() - before;
        before = GC.GetAllocatedBytesForCurrentThread();
        _ = WaterSources.Apply(manyState, many);
        var ofMany = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(ofOne, ofMany);
    }

    // Applying the sources in the order of their lists leaves every cell as grouping them by cell did.
    [Fact]
    public void ApplyingTheSources_LeavesTheWaterOfEachCellAsItsArrivals()
    {
        var source = new CellIndex(3);
        var destination = new CellIndex(Side * 2);
        var input = new WaterStepInput
        {
            Transfers = [new WaterTransfer(source, destination, 0, 1, 40)],
            Deposits = [new WaterDeposit(new CellIndex(1), 5), new WaterDeposit(destination, 7)],
            RiverInflows = [new WaterDeposit(new CellIndex(1), 11), new WaterDeposit(destination, 13)],
        };
        var state = new WaterState(Shape);
        state.SetWater(source, 100);

        _ = WaterSources.Apply(state, input);

        Assert.Equal(16, state.WaterAt(new CellIndex(1)));
        Assert.Equal(60, state.WaterAt(source));
        Assert.Equal(40 + 7 + 13, state.WaterAt(destination));
    }

    private static (WaterChunkSummarizer Summarizer, ActiveChunks Active, WaterState State) Summarizing()
    {
        var summarizer = new WaterChunkSummarizer(Shape, Bed());
        var active = new ActiveChunks(Shape);
        active.ActivateAll();
        var state = new WaterState(Shape);
        for (var cell = 0; cell < Shape.CellCount; cell += 7)
        {
            state.SetWater(new CellIndex(cell), 1_000 + cell);
        }

        return (summarizer, active, state);
    }

    private static long[] Bed() => Enumerable.Repeat(BedUnits, Shape.CellCount).ToArray();

    private static WaterStepInput Arriving(int cells) => new()
    {
        Deposits = Enumerable.Range(0, cells).Select(cell => new WaterDeposit(new CellIndex(cell * 2), 10)).ToArray(),
    };
}
