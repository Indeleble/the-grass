using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Drainage, pieces and the correction log (generacion-del-mapa 012).</summary>
public sealed class FinishingTests
{
    // A small relief that falls to a channel along its west edge, with a flat bank beside it.
    private const int Side = 8;
    private const int Base = 1000;
    private const int Rise = 200;
    private const int Cells = Side * Side;

    private static readonly DrainSteps Steps = DrainSteps.Of(MapTestData.Base.Valley.MinDrainageSlopeDeg);

    private static readonly Dictionary<string, Finished> Maps = [];

    [Fact]
    public void DrainSteps_RiseTheDrainageSlopeOverACellAndItsDiagonal()
    {
        Assert.Equal(new DrainSteps(105, 149), DrainSteps.Of(0.3));
    }

    // CA-13a: a counter-slope beside the bank of the channel.
    [Fact]
    public void CounterSlopeBesideTheBank_IsRaisedOverIt()
    {
        var ground = Slope();
        Column(ground, 2, Base + Rise - 50);

        var after = Drain(ground, Bank());

        Assert.All(Enumerable.Range(0, Side), row => Assert.InRange(
            after[At(2, row)], Base + Rise + Steps.Along, Base + Rise + Steps.Diagonal));
        Assert.All(Enumerable.Range(0, Cells).Where(cell => cell % Side != 2), c => Assert.Equal(ground[c], after[c]));
    }

    // CA-13a: a bump beside the start flat closes a hollow against it.
    [Fact]
    public void HollowClosedByABumpBesideTheFlat_IsFilledAndTheFlatIsNotTouched()
    {
        var ground = Slope();
        var pieces = Bank();
        for (var cell = 0; cell < Cells; cell++)
        {
            if (cell % Side >= 5)
            {
                ground[cell] = 2500;
                pieces[cell] = true;
            }
        }

        foreach (var (column, row) in new[] { (3, 2), (3, 3), (3, 4), (3, 5), (3, 6), (4, 2), (4, 6) })
        {
            ground[At(column, row)] = 1900;
        }

        var after = Drain(ground, pieces);

        Assert.All(Enumerable.Range(3, 3), row => Assert.InRange(
            after[At(4, row)], 1900 + Steps.Along, 1900 + (2 * Steps.Diagonal)));
        Assert.All(Enumerable.Range(0, Cells).Where(c => pieces[c]), c => Assert.Equal(ground[c], after[c]));
        AssertNoSinks(after, ChannelForms(), Side);
    }

    // CA-13a and CA-13d: a hollow without a way out, and nothing else changes.
    [Fact]
    public void Hollow_IsFilledToItsOutflowAndNothingElseChanges()
    {
        var ground = Slope();
        ground[At(4, 4)] = Base;

        var after = Drain(ground, Bank());

        Assert.Equal(Base + (3 * Rise) + Steps.Diagonal, after[At(4, 4)]);
        Assert.All(Enumerable.Range(0, Cells).Where(c => c != At(4, 4)), c => Assert.Equal(ground[c], after[c]));
        var row = Assert.Single(CorrectionLog.Add([], ground, after, CorrectionKind.Drainage));
        Assert.Equal(new Correction(At(4, 4), after[At(4, 4)] - Base, CorrectionKind.Drainage), row);
    }

    // CA-13a: a piece is never touched, even lower than all around it.
    [Fact]
    public void LowPieceCell_IsNotRaised()
    {
        var ground = Slope();
        ground[At(4, 4)] = Base;
        var pieces = Bank();
        pieces[At(4, 4)] = true;

        Assert.Equal(ground, Drain(ground, pieces));
    }

    // CA-13b.
    [Fact]
    public void SameRelief_GivesTheSameCorrections()
    {
        var ground = Slope();
        ground[At(4, 4)] = Base;
        ground[At(6, 1)] = Base;

        Assert.Equal(Drain(ground, Bank()), Drain(ground, Bank()));
    }

    [Fact]
    public void Log_KeepsTheEarlierRowsInCellOrder()
    {
        Correction[] clips = [new(1, -5, CorrectionKind.HeightClip), new(3, -2, CorrectionKind.HeightClip)];

        var rows = CorrectionLog.Add(clips, [10, 10, 10, 10], [11, 10, 10, 14], CorrectionKind.Drainage);

        Assert.Equal(
            [new(0, 1, CorrectionKind.Drainage), clips[0], clips[1], new(3, 4, CorrectionKind.Drainage)], rows);
    }

    [Theory]
    [InlineData(ValleyForm.Channel, true)]
    [InlineData(ValleyForm.PondConnection, true)]
    [InlineData(ValleyForm.Pond, true)]
    [InlineData(ValleyForm.AbandonedMeander, true)]
    [InlineData(ValleyForm.Wadi, false)]
    [InlineData(ValleyForm.DryBed, false)]
    [InlineData(ValleyForm.Plateau, false)]
    public void Outlets_AreTheChannelThePondAndTheMeanders(ValleyForm form, bool outlet) =>
        Assert.Equal(outlet, Drainage.IsOutlet(form));

    [Fact]
    public void Fill_Cancelled_Stops()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => new Drainage(Side, Steps).Fill(Slope(), ChannelForms(), Bank(), source.Token));
    }

    // CA-12e, on whole maps; the 100 seeds are in the explicit test below.
    [Theory]
    [InlineData("valle-1")]
    [InlineData("valle-2")]
    public void WholeMap_HasNoSinkOutsideMeandersAndPond(string seed)
    {
        var map = Of(seed);

        AssertNoSinks(map.After.Heights, map.After.Forms, map.After.SideCells);
    }

    // CA-12e over the fixed list of seeds of pruebas.md: minutes, so it is run by hand.
    [Fact(Explicit = true)]
    public void HundredSeeds_HaveNoSinkAndKeepTheirPieces()
    {
        foreach (var seed in MapTestData.Seeds)
        {
            var map = Finish(seed, null);
            AssertNoSinks(map.After.Heights, map.After.Forms, map.After.SideCells);
            AssertPiecesKept(map);
        }
    }

    // CA-13d: no piece cell changes, the start flat included.
    [Fact]
    public void WholeMap_KeepsItsPieces()
    {
        var map = Of("valle-1");

        var pieces = AssertPiecesKept(map);

        var start = map.Draft.Skeleton!.Start;
        Assert.True(pieces[(start.Row * map.After.SideCells) + start.Column]);
        Assert.Contains(Enumerable.Range(0, pieces.Length), c => pieces[c] && map.After.Forms[c] == ValleyForm.Scarp);
        Assert.Contains(Enumerable.Range(0, pieces.Length), c => pieces[c] && map.After.Forms[c] == ValleyForm.DryBed);
    }

    // CA-05g after the finishing: every change is in the log.
    [Fact]
    public void WholeMap_LogHoldsEveryChange()
    {
        var map = Of("valle-1");
        var rows = map.After.Corrections;

        var rebuilt = (int[])map.Before.Heights.Clone();
        foreach (var row in rows.Where(r => r.Kind == CorrectionKind.Drainage))
        {
            Assert.True(row.Delta > 0);
            rebuilt[row.Cell] += row.Delta;
        }

        Assert.Equal(map.After.Heights, rebuilt);
        Assert.Contains(rows, row => row.Kind == CorrectionKind.Drainage);
        Assert.Equal(rows.OrderBy(r => r.Cell).ThenBy(r => r.Kind), rows);
        Assert.Equal(
            map.Before.Corrections, rows.Where(r => r.Kind == CorrectionKind.HeightClip));
    }

    // CA-05g: with two noises, terraces and scarps only differ where the log says so.
    [Fact]
    public void TwoNoises_TerracesAndScarpsDifferOnlyWhereLogged()
    {
        var first = Finish("valle-1", new Waves(20));
        var second = Finish("valle-1", new Waves(-20));
        var logged = first.After.Corrections.Concat(second.After.Corrections).Select(r => r.Cell).ToHashSet();

        Assert.All(
            Enumerable.Range(0, first.After.Heights.Length).Where(c =>
                first.After.Forms[c] is ValleyForm.Terrace or ValleyForm.Scarp
                && first.After.Heights[c] != second.After.Heights[c]),
            cell => Assert.Contains(cell, logged));
    }

    // CA-26, the part that is measured: the band round the start flat is never too steep.
    [Fact]
    public void BlendBandRoundTheStartFlat_IsNotSteeperThanTheNaturalSlope()
    {
        var map = Of("valle-1");
        var data = MapTestData.Base;
        var start = map.Draft.Skeleton!.Start;
        var side = map.After.SideCells;
        var inner = data.Start.StartFlatRadiusM / 2;
        var outer = inner + (data.Start.FinishingBlendWidthM / 2);
        var most = Math.Tan(data.Valley.MaxNaturalSlopeDeg * Math.PI / 180) * 2 * 10_000;

        for (var row = start.Row - (int)outer; row <= start.Row + (int)outer; row++)
        {
            for (var column = start.Column - (int)outer; column <= start.Column + (int)outer; column++)
            {
                var away = Math.Sqrt(Math.Pow(row - start.Row, 2) + Math.Pow(column - start.Column, 2));
                if (away < inner || away > outer)
                {
                    continue;
                }

                var height = map.After.Heights[(row * side) + column];
                Assert.InRange(map.After.Heights[(row * side) + column + 1] - height, -most, most);
                Assert.InRange(map.After.Heights[((row + 1) * side) + column] - height, -most, most);
            }
        }
    }

    private static int At(int column, int row) => (row * Side) + column;

    private static int[] Slope() =>
        [.. Enumerable.Range(0, Cells).Select(cell => Base + (Rise * (cell % Side)))];

    private static ValleyForm[] ChannelForms() =>
    [
        .. Enumerable.Range(0, Cells)
            .Select(cell => cell % Side == 0 ? ValleyForm.Channel : ValleyForm.Floodplain),
    ];

    private static bool[] Bank() => [.. Enumerable.Range(0, Cells).Select(cell => cell % Side == 1)];

    private static void Column(int[] ground, int column, int height)
    {
        for (var row = 0; row < Side; row++)
        {
            ground[At(column, row)] = height;
        }
    }

    private static int[] Drain(int[] ground, bool[] pieces)
    {
        var heights = (int[])ground.Clone();
        new Drainage(Side, Steps).Fill(heights, ChannelForms(), pieces, CancellationToken.None);
        return heights;
    }

    // A flood without rise from the outlets: a cell it would have to raise has no way down to one.
    private static void AssertNoSinks(int[] heights, ValleyForm[] forms, int side)
    {
        var seen = new bool[heights.Length];
        var open = new PriorityQueue<int, int>();
        for (var cell = 0; cell < heights.Length; cell++)
        {
            if (Drainage.IsOutlet(forms[cell]))
            {
                seen[cell] = true;
                open.Enqueue(cell, heights[cell]);
            }
        }

        var sinks = 0;
        while (open.TryDequeue(out var cell, out var level))
        {
            var (column, row) = (cell % side, cell / side);
            for (var r = Math.Max(row - 1, 0); r <= Math.Min(row + 1, side - 1); r++)
            {
                for (var c = Math.Max(column - 1, 0); c <= Math.Min(column + 1, side - 1); c++)
                {
                    var next = (r * side) + c;
                    if (seen[next])
                    {
                        continue;
                    }

                    seen[next] = true;
                    sinks += heights[next] < level ? 1 : 0;
                    open.Enqueue(next, Math.Max(level, heights[next]));
                }
            }
        }

        Assert.Equal(0, sinks);
    }

    private static bool[] AssertPiecesKept(Finished map)
    {
        var pieces = MapFinishing.Pieces(
            map.Draft.Skeleton!, MapTestData.Base, map.Before, MapTestData.BankFlatWidthM);

        var moved = Enumerable.Range(0, pieces.Length)
            .Count(c => pieces[c] && map.Before.Heights[c] != map.After.Heights[c]);
        Assert.Equal(0, moved);
        return pieces;
    }

    private static Finished Of(string seed)
    {
        lock (Maps)
        {
            return Maps.TryGetValue(seed, out var map) ? map : Maps[seed] = Finish(seed, null);
        }
    }

    private static Finished Finish(string seed, IReliefNoise? noise)
    {
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        var data = MapTestData.Base;
        MapDraft? draft = null;
        MapRelief? before = null;
        var generator = new MapGenerator(
        [
            new SkeletonStep(purposes, MapTestData.BankFlatWidthM),
            new ReliefStep(
                d => noise ?? new GradientNoise(
                    new Rolls(new KeyedRandom(d.Seed), purposes.ForNoise), data.River.MapSizeM, data.TechnicalShape),
                Environment.ProcessorCount),
            new Probe(MapGenerationPhase.Relief, d => before = d.Relief),
            new FinishingStep(MapTestData.BankFlatWidthM),
            new Probe(MapGenerationPhase.SettlingWater, d => draft = d),
        ]);
        generator.Generate(
            new MapGenerationRequest(seed, data.River.MapSizeM, data), null, CancellationToken.None);
        return new Finished(draft!, before!, draft!.Relief!);
    }

    private sealed record Finished(MapDraft Draft, MapRelief Before, MapRelief After);

    private sealed class Waves(double height) : IReliefNoise
    {
        public NoiseSample Sample(int cellX, int cellY) =>
            new(((cellX / 3) + cellY) % 2 == 0 ? height : height / 2, 0);
    }

    private sealed class Probe(MapGenerationPhase phase, Action<MapDraft> see) : IMapGenerationStep
    {
        public MapGenerationPhase Phase => phase;

        public void Run(MapDraft draft, CancellationToken cancellation) => see(draft);
    }
}
