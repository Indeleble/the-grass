using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Indexing;
using Xunit;

namespace TheGrass.Simulation.Tests.Indexing;

public sealed class StepScratchTests
{
    private const int Cycles = 1_000;
    private const int Candidates = 200;
    private const int ChunksPerSide = 8;
    private const int SideMm = 1_000;

    [Fact]
    public void Rent_ReturnsAZeroedSpanOfThatLength()
    {
        var scratch = new StepScratch<int>();
        scratch.Rent(3).Fill(7);
        scratch.Reset();

        var span = scratch.Rent(3);

        Assert.Equal([0, 0, 0], span.ToArray());
    }

    [Fact]
    public void Rent_TwiceInAStep_GivesSpansThatDoNotOverlap_AlsoWhenItGrows()
    {
        var scratch = new StepScratch<int>();
        var first = scratch.Rent(2);
        first.Fill(1);

        var second = scratch.Rent(100);
        second.Fill(2);

        Assert.Equal([1, 1], first.ToArray());
        Assert.False(first.Overlaps(second));
    }

    [Fact]
    public void Rent_NegativeLength_Throws()
    {
        var scratch = new StepScratch<int>();

        Assert.Throws<ArgumentOutOfRangeException>(() => scratch.Rent(-1).Length);
    }

    [Fact]
    public void Rent_Zero_ReturnsAnEmptySpan()
    {
        var scratch = new StepScratch<int>();

        Assert.True(scratch.Rent(0).IsEmpty);
    }

    [Fact]
    public void ResetRentSearchAndRefresh_OnceSized_DoNotAllocate()
    {
        var step = new SteadyStep();
        step.Run(0);
        step.Run(1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var cycle = 0; cycle < Cycles; cycle++)
        {
            step.Run(cycle);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>One step of a process: scratch memory, a search and a refresh with keys that move.</summary>
    private sealed class SteadyStep
    {
        private readonly StepScratch<long> _scratch = new();
        private readonly ChunkIndex<ItemId> _chunks = new(ChunksPerSide, ChunksPerSide, SideMm);
        private readonly KeyedIndex<RankKey, ItemId> _keys = new();
        private readonly Dictionary<ItemId, Mm2> _positions = [];
        private readonly Dictionary<ItemId, int> _ranks = [];
        private readonly List<ItemId> _asked = new(Candidates);
        private readonly HashSet<ItemId> _rejected = [];

        public SteadyStep()
        {
            foreach (var value in Enumerable.Range(1, Candidates))
            {
                var id = new ItemId(value);
                _positions[id] = new Mm2(value * 37 % (ChunksPerSide * SideMm), value * 91 % (ChunksPerSide * SideMm));
                _chunks.Add((_positions[id].Z / SideMm * ChunksPerSide) + (_positions[id].X / SideMm), id);
                _ranks[id] = value % 3;
                _keys.MarkDirty(id);
            }

            Refresh();
        }

        public void Run(int cycle)
        {
            _scratch.Reset();
            _scratch.Rent(16)[0] = cycle;
            _scratch.Rent(64)[0] = cycle;

            var filter = new PositionFilter(_positions, _rejected);
            var origin = new Mm2(cycle % (ChunksPerSide * SideMm), SideMm);
            Assert.True(NearestSearch.TryFindNearest(_chunks, origin, ref filter, out _));

            for (var value = 1; value <= Candidates; value += 7)
            {
                var id = new ItemId(value);
                _ranks[id] = (value + cycle) % 3;
                _keys.MarkDirty(id);
            }

            Refresh();
        }

        private void Refresh()
        {
            _asked.Clear();
            var source = new RankSource(_ranks, _asked);
            _keys.Refresh(ref source);
        }
    }
}
