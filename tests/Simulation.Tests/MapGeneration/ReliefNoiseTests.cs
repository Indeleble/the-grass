using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Masked noise, the clip to the maximum height and thread independence (generacion-del-mapa 011).</summary>
public sealed class ReliefNoiseTests
{
    private const double UnitsPerMetre = 10_000;

    // One chunk of every so many: spread over the whole map without computing all of it.
    private const int ChunkStride = 7;

    private static readonly MapGenerationData Data = MapTestData.Base;

    private static readonly Lazy<MapDraft> Draft = new(() => MapTestData.Draft("valle-1"));

    private static MapSkeleton Skeleton => Draft.Value.Skeleton!;

    private static int Side => ChunkRelief.SideCellsOf(Data);

    private static int Chunks => Side / ChunkRelief.ChunkSideCells * (Side / ChunkRelief.ChunkSideCells);

    private static bool IsFree(ValleyForm form) =>
        form is ValleyForm.Floodplain or ValleyForm.Hillside or ValleyForm.Plateau;

    // CA-05g, before the finishing: the noise never reaches terraces or scarps.
    [Trait("Category", "Slow")]
    [Fact]
    public void TerracesAndScarps_AreTheSameWithTwoNoises()
    {
        var pairs = Compare(new Waves(20, 1), new Waves(-20, 3)).ToList();

        var level = pairs.Where(p => p.A.Form is ValleyForm.Terrace or ValleyForm.Scarp && p.B.Form == p.A.Form)
            .ToList();
        Assert.True(level.Count > 1000, $"only {level.Count} cells");
        Assert.All(level, p => Assert.Equal(p.A.Height, p.B.Height));
        Assert.True(pairs.Count(p => IsFree(p.A.Form) && p.A.Height != p.B.Height) > 1000);
    }

    // CA-13e: pieces and exact forms do not move, however large the noise.
    [Trait("Category", "Slow")]
    [Fact]
    public void ExactForms_AreNotTouchedByTheNoise()
    {
        Assert.All(
            Compare(null, new Waves(20, 1)).Where(p => !IsFree(p.A.Form) || !IsFree(p.B.Form)),
            p => Assert.Equal(p.A, p.B));
    }

    // CA-13e: nothing free ends above the maximum height, and every clip is in the log.
    [Trait("Category", "Slow")]
    [Fact]
    public void FreeGroundOverTheMaximum_IsClippedAndLogged()
    {
        var relief = new ChunkRelief(Skeleton, Data, new Flat(100));
        var maximum = Units(Data.River.MaxHeightM);
        var logged = new HashSet<int>();

        for (var chunk = 0; chunk < Chunks; chunk += ChunkStride)
        {
            var cells = relief.Compute(chunk);
            Assert.All(cells.Heights, height => Assert.True(height <= maximum));
            foreach (var row in cells.Corrections)
            {
                Assert.Equal(CorrectionKind.HeightClip, row.Kind);
                Assert.True(row.Delta < 0);
                Assert.True(logged.Add(row.Cell));
            }

            for (var i = 0; i < cells.Heights.Length; i++)
            {
                var clipped = IsFree(cells.Forms[i]) && cells.Heights[i] == maximum;
                Assert.Equal(clipped, logged.Contains(ChunkRelief.CellOf(chunk, i, Side)));
            }
        }

        Assert.NotEmpty(logged);
    }

    // The noise shapes the free ground, within its amplitude, and fades in from the exact forms.
    [Trait("Category", "Slow")]
    [Fact]
    public void GameNoise_ShapesFreeGroundAndFadesInFromTheExactForms()
    {
        var pairs = Compare(null, GameNoise(Draft.Value)).Where(p => IsFree(p.A.Form)).ToList();

        Assert.Contains(pairs, p => p.A.Form == ValleyForm.Plateau && Math.Abs(p.A.Height - p.B.Height) > Units(1));
        Assert.All(
            pairs.Where(p => p.A.Form == ValleyForm.Floodplain),
            p => Assert.InRange(p.B.Height - p.A.Height, -Units(0.4), Units(0.4)));
        Assert.All(pairs, p => Assert.InRange(p.B.Height - p.A.Height, -Units(15.1), Units(15.1)));
        AssertFadesIn(GameNoise(Draft.Value));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Chunks_AreTheSameInAnyOrder()
    {
        var rows = Enumerable.Range(0, Chunks / ChunkStride).Select(i => i * ChunkStride).ToArray();
        var shuffled = rows.OrderBy(chunk => chunk * 2654435761L % 100_003).ToArray();
        var relief = new ChunkRelief(Skeleton, Data, GameNoise(Draft.Value));
        var expected = rows.ToDictionary(chunk => chunk, chunk => relief.Compute(chunk).Heights);

        foreach (var order in new[] { rows.Reverse(), shuffled })
        {
            var again = new ChunkRelief(Skeleton, Data, GameNoise(Draft.Value));
            Assert.All(order, chunk => Assert.Equal(expected[chunk], again.Compute(chunk).Heights));
        }
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void ReliefStep_GivesTheSameWithAnyNumberOfThreads()
    {
        var one = Whole(1);

        foreach (var threads in new[] { 8, Environment.ProcessorCount })
        {
            var many = Whole(threads);
            Assert.Equal(one.Heights, many.Heights);
            Assert.Equal(one.Forms, many.Forms);
            Assert.Equal(one.Corrections, many.Corrections);
        }
    }

    [Fact]
    public void GameNoise_DependsOnlyOnTheSeedAndTheCell()
    {
        var cells = Enumerable.Range(0, 2000).Select(i => (X: i * 37 % 2000, Y: i * 91 % 2000)).ToList();
        var first = cells.Select(c => GameNoise(Draft.Value).Sample(c.X, c.Y)).Take(20).ToList();
        var noise = GameNoise(Draft.Value);
        var other = GameNoise(MapTestData.Draft("valle-2"));

        Assert.Equal(first, cells.Take(20).Select(c => noise.Sample(c.X, c.Y)));
        Assert.NotEqual(first, cells.Take(20).Select(c => other.Sample(c.X, c.Y)));
        Assert.All(cells.Select(c => noise.Sample(c.X, c.Y)), s =>
        {
            Assert.InRange(s.Coarse, -1, 1);
            Assert.InRange(s.Fine, -1, 1);
        });
    }

    // Next to an exact form the noise has barely begun.
    private static void AssertFadesIn(IReliefNoise noise)
    {
        var bare = new ChunkRelief(Skeleton, Data);
        var rough = new ChunkRelief(Skeleton, Data, noise);
        var seen = 0;
        for (var chunk = 0; chunk < Chunks; chunk += ChunkStride)
        {
            var (a, b) = (bare.Compute(chunk), rough.Compute(chunk));
            for (var i = 0; i < a.Heights.Length; i++)
            {
                if ((i % ChunkRelief.ChunkSideCells) == 0 || IsFree(a.Forms[i]) || !IsFree(a.Forms[i - 1]))
                {
                    continue;
                }

                seen++;
                Assert.InRange(b.Heights[i - 1] - a.Heights[i - 1], -Units(0.1), Units(0.1));
            }
        }

        Assert.True(seen > 100, $"only {seen} edges");
    }

    private static IEnumerable<(Cell A, Cell B)> Compare(IReliefNoise? first, IReliefNoise? second)
    {
        var a = new ChunkRelief(Skeleton, Data, first);
        var b = new ChunkRelief(Skeleton, Data, second);
        for (var chunk = 0; chunk < Chunks; chunk += ChunkStride)
        {
            var (left, right) = (a.Compute(chunk), b.Compute(chunk));
            for (var i = 0; i < left.Heights.Length; i++)
            {
                yield return (new Cell(left.Heights[i], left.Forms[i]), new Cell(right.Heights[i], right.Forms[i]));
            }
        }
    }

    private static GradientNoise GameNoise(MapDraft draft)
    {
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        return new GradientNoise(
            new Rolls(new KeyedRandom(draft.Seed), purposes.ForNoise), Data.River.MapSizeM, Data.TechnicalShape);
    }

    private static MapRelief Whole(int threads)
    {
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        MapRelief? relief = null;
        var generator = new MapGenerator(
        [
            new SkeletonStep(purposes, MapTestData.BankFlatWidthM),
            new ReliefStep(GameNoise, threads),
            new Probe(draft => relief = draft.Relief),
        ]);
        generator.Generate(new MapGenerationRequest("valle-1", Data.River.MapSizeM, Data), null, CancellationToken.None);
        return relief!;
    }

    private static int Units(double metres) => (int)Math.Floor((metres * UnitsPerMetre) + 0.5);

    private sealed record Cell(int Height, ValleyForm Form);

    // A substitute noise of large amplitude, in bands so that two of them differ everywhere.
    private sealed class Waves(double height, int period) : IReliefNoise
    {
        public NoiseSample Sample(int cellX, int cellY) =>
            new(((cellX / period) + cellY) % 2 == 0 ? height : height / 2, 0);
    }

    private sealed class Flat(double height) : IReliefNoise
    {
        public NoiseSample Sample(int cellX, int cellY) => new(height, 0);
    }

    private sealed class Probe(Action<MapDraft> see) : IMapGenerationStep
    {
        public MapGenerationPhase Phase => MapGenerationPhase.SettlingWater;

        public void Run(MapDraft draft, CancellationToken cancellation) => see(draft);
    }
}
