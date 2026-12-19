using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// CA-H037-1-1: the planner that does not walk every dirty chunk must send the same chunks in the same order as the one
// that ranks them all, with a focus that changes every frame.
public class UploadSchedulerOrderTests
{
    private const int Scenarios = 200;
    private const int SeedOfTheScenarios = 20261219;
    private const int FramesMax = 400;

    private static readonly UploadLimits Limits = new(2, 32, 8, 1);

    private static readonly (int ChunksX, int ChunksZ, int RegionSide)[] Layouts =
    [
        (24, 24, 8),
        (20, 13, 8),
        (11, 17, 4),
        (30, 30, 16),
        (40, 9, 5),
        (3, 3, 8),
    ];

    [Fact]
    public void NextBatch_AgainstTheReferenceThatRanksEveryDirtyChunk_GivesTheSameChunksInTheSameOrder()
    {
        var random = new Random(SeedOfTheScenarios);
        for (var scenario = 0; scenario < Scenarios; scenario++)
        {
            Run(scenario, random);
        }
    }

    private static void Run(int scenario, Random random)
    {
        var (chunksX, chunksZ, regionSide) = Layouts[scenario % Layouts.Length];
        var layout = new UploadLayout(chunksX, chunksZ, regionSide, ChunkSideOf(random));
        var scheduler = new UploadScheduler(Limits, layout);
        var reference = new Reference(Limits, layout);
        MarkAtDensity(scheduler, reference, layout, random);

        for (var frame = 0; frame < FramesMax; frame++)
        {
            var focus = FocusOf(layout, random);
            var expected = reference.NextBatch(focus);
            var actual = scheduler.NextBatch(focus).ToArray();

            Assert.True(
                expected.SequenceEqual(actual),
                $"scenario {scenario}, frame {frame}: expected [{string.Join(' ', expected)}], got [{string.Join(' ', actual)}]");
            Assert.Equal(reference.DirtyCount, scheduler.DirtyCount);
            if (expected.Length == 0)
            {
                return;
            }

            if (frame % 5 == 2)
            {
                MarkSome(scheduler, reference, layout, random);
            }
        }

        Assert.Fail($"scenario {scenario} did not drain in {FramesMax} frames");
    }

    private static float ChunkSideOf(Random random) => random.Next(2) == 0 ? 32f : 20f;

    private static void MarkAtDensity(UploadScheduler scheduler, Reference reference, UploadLayout layout, Random random)
    {
        var density = random.Next(3) switch { 0 => 0.02, 1 => 0.3, _ => 1.0 };
        for (var chunk = 0; chunk < layout.ChunksX * layout.ChunksZ; chunk++)
        {
            if (random.NextDouble() < density)
            {
                scheduler.MarkDirty(chunk);
                reference.MarkDirty(chunk);
            }
        }
    }

    private static void MarkSome(UploadScheduler scheduler, Reference reference, UploadLayout layout, Random random)
    {
        for (var n = 0; n < 12; n++)
        {
            var chunk = random.Next(layout.ChunksX * layout.ChunksZ);
            scheduler.MarkDirty(chunk);
            reference.MarkDirty(chunk);
        }
    }

    // The pivot inside the map, outside it, or in a corner; the box empty, partial (aligned with chunks or not) or total.
    private static UploadFocus FocusOf(UploadLayout layout, Random random)
    {
        var width = layout.ChunksX * layout.ChunkSideMetres;
        var depth = layout.ChunksZ * layout.ChunkSideMetres;
        var pivot = random.Next(4) switch
        {
            0 => new WorldPoint(RandomIn(random, 0, width), RandomIn(random, 0, depth)),
            1 => new WorldPoint(RandomIn(random, -2 * width, 3 * width), RandomIn(random, -2 * depth, 3 * depth)),
            2 => new WorldPoint(random.Next(2) * width, random.Next(2) * depth),
            _ => new WorldPoint(RandomIn(random, 0, width), RandomIn(random, 0, depth)),
        };

        return random.Next(4) switch
        {
            0 => new UploadFocus(pivot, new(-1000, -1000), new(-1000, -1000)),
            1 => new UploadFocus(pivot, new(-1e6f, -1e6f), new(1e6f, 1e6f)),
            2 => AlignedBox(pivot, layout, random),
            _ => new UploadFocus(pivot, new(RandomIn(random, 0, width), RandomIn(random, 0, depth)), new(RandomIn(random, 0, width), RandomIn(random, 0, depth))),
        };
    }

    private static UploadFocus AlignedBox(WorldPoint pivot, UploadLayout layout, Random random)
    {
        var side = layout.ChunkSideMetres;
        var minX = random.Next(layout.ChunksX) * side;
        var minZ = random.Next(layout.ChunksZ) * side;
        return new UploadFocus(pivot, new(minX, minZ), new(minX + (random.Next(1, 6) * side), minZ + (random.Next(1, 6) * side)));
    }

    private static float RandomIn(Random random, float low, float high) => low + ((float)random.NextDouble() * (high - low));

    // The rule of ADR-0017 D3 written the plain way: every dirty chunk of the chosen region ranked and sorted.
    private sealed class Reference(UploadLimits limits, UploadLayout layout)
    {
        private readonly HashSet<int> _dirty = [];
        private readonly int _regionsX = (layout.ChunksX + layout.RegionSideChunks - 1) / layout.RegionSideChunks;
        private readonly int _regionsZ = (layout.ChunksZ + layout.RegionSideChunks - 1) / layout.RegionSideChunks;

        public int DirtyCount => _dirty.Count;

        public void MarkDirty(int chunk) => _dirty.Add(chunk);

        public int[] NextBatch(UploadFocus focus)
        {
            var batch = new List<int>();
            var picked = new List<int>();
            while (picked.Count < limits.RegionsPerFrameMax && batch.Count < limits.UploadsPerFrameMax)
            {
                var region = BestRegion(focus, picked);
                if (region < 0)
                {
                    break;
                }

                picked.Add(region);
                var room = limits.UploadsPerFrameMax - batch.Count;
                var taken = _dirty.Where(chunk => RegionOf(chunk) == region)
                    .OrderBy(chunk => chunk)
                    .Select(chunk => (Chunk: chunk, InView: IsVisible(chunk, focus), Distance: Distance(ChunkCentre(chunk), focus)))
                    .OrderByDescending(item => item.InView)
                    .ThenBy(item => item.Distance)
                    .ThenBy(item => item.Chunk)
                    .Take(room)
                    .Select(item => item.Chunk)
                    .ToArray();
                batch.AddRange(taken);
                _dirty.ExceptWith(taken);
            }

            return [.. batch];
        }

        private int BestRegion(UploadFocus focus, List<int> picked) =>
            Enumerable.Range(0, _regionsX * _regionsZ)
                .Where(region => !picked.Contains(region) && _dirty.Any(chunk => RegionOf(chunk) == region))
                .Select(region => (Region: region, InView: _dirty.Any(chunk => RegionOf(chunk) == region && IsVisible(chunk, focus)), Distance: Distance(RegionCentre(region), focus)))
                .OrderByDescending(item => item.InView)
                .ThenBy(item => item.Distance)
                .ThenBy(item => item.Region)
                .Select(item => item.Region)
                .DefaultIfEmpty(-1)
                .First();

        private int RegionOf(int chunk) =>
            (chunk / layout.ChunksX / layout.RegionSideChunks * _regionsX) + (chunk % layout.ChunksX / layout.RegionSideChunks);

        private WorldPoint RegionCentre(int region)
        {
            var side = layout.RegionSideChunks;
            return new WorldPoint(
                ((region % _regionsX * side) + (side / 2f)) * layout.ChunkSideMetres,
                ((region / _regionsX * side) + (side / 2f)) * layout.ChunkSideMetres);
        }

        private WorldPoint ChunkCentre(int chunk) => new(
            ((chunk % layout.ChunksX) + 0.5f) * layout.ChunkSideMetres,
            ((chunk / layout.ChunksX) + 0.5f) * layout.ChunkSideMetres);

        private bool IsVisible(int chunk, UploadFocus focus)
        {
            var minX = chunk % layout.ChunksX * layout.ChunkSideMetres;
            var minZ = chunk / layout.ChunksX * layout.ChunkSideMetres;
            return minX < focus.VisibleMax.X && minX + layout.ChunkSideMetres > focus.VisibleMin.X
                && minZ < focus.VisibleMax.Z && minZ + layout.ChunkSideMetres > focus.VisibleMin.Z;
        }

        private static float Distance(WorldPoint point, UploadFocus focus)
        {
            var x = point.X - focus.Pivot.X;
            var z = point.Z - focus.Pivot.Z;
            return (x * x) + (z * z);
        }
    }
}
