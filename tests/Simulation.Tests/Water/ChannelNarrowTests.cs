using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;
using Xunit;
using Xunit.Sdk;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Ditches of 0.2 to 1 m on the CPU twin (obras hidráulicas 034; CA-55 and CA-57). Each criterion is a test over the
/// sections; the cases that fail it are in <see cref="ChannelNarrowFailures"/>, with a skipped test of their own and
/// another that has them still fail. The runs have steps of 2 s, as <see cref="ChannelFidelityTests"/>, and the
/// inflow enters every substep, as from an intake.
/// </summary>
[Trait("Category", "Slow")]
public sealed class ChannelNarrowTests(ITestOutputHelper output)
{
    private const double SwingFloorMetres = 0.002;
    private const double SwingShare = 0.05;
    private const double DischargeTolerance = 0.05;
    private const double LevelTolerance = 0.10;
    private const double ArrivalTolerance = 0.15;
    private const int ReferenceSubstepFactor = 8;

    public static TheoryData<int> Sections => [.. Enumerable.Range(0, ChannelNarrowMatrix.Sections.Length)];

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheSheet_DoesNotTremble(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Tremor), AssertStill);

    [Theory(Skip = "Trembles, both at 45 deg: 0.2x0.2 flat 5% swings 2.7 mm at 34 mm of depth (substeps of 1 s; "
        + "none with the walls of obras hidráulicas 036); 1x1 at 0.003 80%, 32 mm (the quarter of the donor: 050).")]
    [MemberData(nameof(Sections))]
    public void TheSheetOfTheKnownFailures_DoesNotTremble(int section) =>
        Check(Of(section, ChannelNarrowFailures.Tremor), AssertStill);

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheDischarge_IsTheInflow(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Discharge), AssertDischarge);

    [Theory(Skip = "At 0.02 80% the quarter of the donor raises the water over the banks of 0.5 to 1 m, up to "
        + "300 m3 out and -15% (obras hidráulicas 050); 0.2x0.2 flat 5% at 45 deg does not settle, -10% (036).")]
    [MemberData(nameof(Sections))]
    public void TheDischargeOfTheKnownFailures_IsTheInflow(int section) =>
        Check(Of(section, ChannelNarrowFailures.Discharge), AssertDischarge);

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheLevel_IsThatOfTheBackwaterCurve(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Level), AssertLevel);

    [Theory(Skip = "Off the backwater curve: as low as -54% (0.2x1 at 0.003) without the friction of the walls (obras "
        + "hidráulicas 036), and up to +59% at 0.02, where the quarter of the donor holds the water (050).")]
    [MemberData(nameof(Sections))]
    public void TheLevelOfTheKnownFailures_IsThatOfTheBackwaterCurve(int section) =>
        Check(Of(section, ChannelNarrowFailures.Level), AssertLevel);

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheWater_ArrivesAsWithMoreSubsteps(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Arrival), AssertArrival);

    [Theory(Skip = "Late at 0.02, and at 80% at 0.003, by up to 126% (1x1 at 0.02 25%: 2.9 min against 1.3): the "
        + "quarter of the donor holds the front. Until obras hidráulicas 050.")]
    [MemberData(nameof(Sections))]
    public void TheWaterOfTheKnownFailures_ArrivesAsWithMoreSubsteps(int section) =>
        Check(Of(section, ChannelNarrowFailures.Arrival), AssertArrival);

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheMass_IsExact_AndNoCellGoesNegative(int section) => Check(
        Of(section, ChannelNarrowMatrix.All),
        ditch =>
        {
            var measure = ChannelNarrowDitch.Measure(ditch);
            Assert.Equal(0, measure.Imbalance);
            Assert.True(measure.LowestCell >= 0, $"{measure}");
        });

    // Ten minutes of the staircase of each section, with water going down it.
    [Theory]
    [MemberData(nameof(Sections))]
    public void TheWater_IsTheSameWithOneAndSixteenThreads(int section)
    {
        var (width, depth) = ChannelNarrowMatrix.Sections[section];
        var ditch = new NarrowCase(width, depth, 0.003, 45, 25);
        using var one = new ChannelNarrowDitch(ditch);
        using var sixteen = new ChannelNarrowDitch(ditch, new PartitionRunner(16));
        var summaries = (One: one.Start(), Sixteen: sixteen.Start());

        for (var step = 0; step < 300; step++)
        {
            summaries = (one.Next(summaries.One), sixteen.Next(summaries.Sixteen));
        }

        ChannelTestSolver.AssertSameState(one.Solver.State, sixteen.Solver.State);
    }

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheCourantNumber_IsUnderOne(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Courant), AssertCourant);

    [Theory(Skip = "Courant up to 2.87 (1x1 at 0.02 45 deg 80%), at the head and in the first 10 s: the ditch is dry "
        + "and the planner counts on the depth of the step before. To be seen with a real intake, hidráulicas 037.")]
    [MemberData(nameof(Sections))]
    public void TheCourantNumberOfTheKnownFailures_IsUnderOne(int section) =>
        Check(Of(section, ChannelNarrowFailures.Courant), AssertCourant);

    // The failures above are of the first seconds alone: from then on, every face of every case is under one.
    [Theory]
    [MemberData(nameof(Sections))]
    public void TheCourantNumber_OnceTheHeadIsWet_IsUnderOne(int section) => Check(
        Of(section, ChannelNarrowMatrix.All),
        ditch =>
        {
            var measure = ChannelNarrowDitch.Measure(ditch);
            Assert.True(measure.LaterCourant <= 1, $"{measure}");
        });

    // A skipped test says nothing when its cases get better: this one does, and then the case leaves its list.
    [Theory]
    [MemberData(nameof(Sections))]
    public void TheKnownFailures_StillFail(int section)
    {
        AssertStillFail(section, nameof(ChannelNarrowFailures.Tremor), ChannelNarrowFailures.Tremor, AssertStill);
        AssertStillFail(
            section, nameof(ChannelNarrowFailures.Discharge), ChannelNarrowFailures.Discharge, AssertDischarge);
        AssertStillFail(section, nameof(ChannelNarrowFailures.Level), ChannelNarrowFailures.Level, AssertLevel);
        AssertStillFail(section, nameof(ChannelNarrowFailures.Arrival), ChannelNarrowFailures.Arrival, AssertArrival);
        AssertStillFail(section, nameof(ChannelNarrowFailures.Courant), ChannelNarrowFailures.Courant, AssertCourant);
    }

    // The datum of the story: at 0.02 the quarter of the donor holds the faces, but the ditch of 0.2 m ends up
    // carrying its inflow, deeper.
    [Fact]
    public void ADitchOf20Cm_AtTwoInAHundred_LosesNoDischarge() => Check(
        ChannelNarrowMatrix.All.Where(ditch => ditch.Width == 0.2 && ditch.Slope == 0.02),
        ditch =>
        {
            var measure = ChannelNarrowDitch.Measure(ditch);
            Assert.True(measure.Discharge.Min() >= 0.95 * measure.Inflow, $"{measure}");
        });

    // Noted only: the flat ditches with the step of the world, and the inflow still in every substep.
    [Theory]
    [MemberData(nameof(Sections))]
    public void TheFlatDitchWithTheStepOfTheWorld_IsNoted(int section) => Note(
        Of(section, ChannelNarrowMatrix.All.Where(ditch => ditch.Slope == 0)
            .Select(ditch => ditch with { StepSeconds = 60 })));

    // Noted only: the inflow of each step in one gush makes these tremble by itself. No intake pours like that.
    [Fact]
    public void AGushEveryStep_IsNoted() => Note(new NarrowCase[]
    {
        new(0.2, 0.2, 0, 45, 5), new(0.2, 1, 0, 45, 80), new(0.2, 1, 0.003, 45, 80),
        new(1, 1, 0, 45, 80), new(1, 1, 0.001, 45, 80),
    }.Select(ditch => ditch with { Gush = true }));

    // Noted only: what the failing cases do with 4 times the substeps.
    [Fact]
    public void TheFailuresWithMoreSubsteps_AreNoted() => Note(
        ChannelNarrowFailures.Tremor.Concat(ChannelNarrowFailures.Discharge).Distinct()
            .Select(ditch => ditch with { SubstepFactor = 4 }));

    private static void AssertStill(NarrowCase ditch)
    {
        var measure = ChannelNarrowDitch.Measure(ditch);
        for (var probe = 0; probe < measure.Swing.Length; probe++)
        {
            var most = Math.Max(SwingFloorMetres, SwingShare * measure.Level[probe]);
            Assert.True(measure.Swing[probe] <= most, $"{measure}");
        }
    }

    // A flat case that reaches 12 h without its regime fails too, and so does one that spills over its banks.
    private static void AssertDischarge(NarrowCase ditch)
    {
        var measure = ChannelNarrowDitch.Measure(ditch);
        Assert.True(measure.Settled, $"{measure}");
        Assert.True(measure.OutsideLitres == 0, $"{measure}");
        Assert.True(measure.WorstDischargeError <= DischargeTolerance, $"{measure}");
    }

    private static void AssertLevel(NarrowCase ditch)
    {
        var measure = ChannelNarrowDitch.Measure(ditch);
        Assert.True(Math.Abs(measure.WorstLevelError) <= LevelTolerance, $"{measure}");
    }

    private static void AssertArrival(NarrowCase ditch)
    {
        var arrival = ChannelNarrowDitch.Measure(ditch).ArrivalMinute;
        var reference = ChannelNarrowDitch
            .Measure(ditch with { SubstepFactor = ReferenceSubstepFactor, UpToArrival = true }).ArrivalMinute;

        Assert.True(
            Math.Abs((arrival / reference) - 1) <= ArrivalTolerance,
            $"{ditch}: arrival {arrival:0.0} min against {reference:0.0}");
    }

    private static void AssertCourant(NarrowCase ditch)
    {
        var measure = ChannelNarrowDitch.Measure(ditch);
        Assert.True(measure.Courant <= 1, $"{measure}");
    }

    private static void AssertStillFail(
        int section, string criterion, NarrowCase[] failures, Action<NarrowCase> assert)
    {
        var cases = Of(section, failures).ToList();
        Parallel.ForEach(cases, ditch => ChannelNarrowDitch.Measure(ditch));
        var passing = cases.Where(ditch => Record.Exception(() => assert(ditch)) is not XunitException).ToList();

        Assert.True(passing.Count == 0, $"{criterion}: out of the list, they pass: {string.Join(", ", passing)}");
    }

    private static IEnumerable<NarrowCase> Of(int section, IEnumerable<NarrowCase> cases) => cases.Where(ditch =>
        (ditch.Width, ditch.Depth) == ChannelNarrowMatrix.Sections[section]);

    private static IEnumerable<NarrowCase> Passing(int section, NarrowCase[] failures) =>
        Of(section, ChannelNarrowMatrix.All.Except(failures));

    // Every case is run and written before the first one that fails throws.
    private void Check(IEnumerable<NarrowCase> cases, Action<NarrowCase> assert)
    {
        var all = cases.ToList();
        Note(all);
        Assert.All(all, assert);
    }

    private void Note(IEnumerable<NarrowCase> cases)
    {
        var all = cases.ToList();
        var measures = new NarrowMeasure[all.Count];
        Parallel.For(0, all.Count, i => measures[i] = ChannelNarrowDitch.Measure(all[i]));
        foreach (var measure in measures)
        {
            output.WriteLine($"x{measure.Case.SubstepFactor} {measure}");
            Assert.Equal(0, measure.Imbalance);
        }
    }
}
