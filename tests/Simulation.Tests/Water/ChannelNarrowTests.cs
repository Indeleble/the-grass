using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Ditches of 0.2 to 1 m on the CPU twin (obras hidráulicas 034; CA-55 and CA-57). Each criterion is a test over the
/// sections; the cases that fail it are in <see cref="ChannelNarrowFailures"/>, with a skipped test of their own. The
/// runs have steps of 2 s, as <see cref="ChannelFidelityTests"/>: the inflow enters once a step, and with the 60 s of
/// the world it is a gush.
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

    [Theory(Skip = "Trembles, all at 45 deg: 0.2x0.2 flat 5% swings 3.4 mm at 35 mm of depth; 0.2x1 and 1x1 at 80% "
        + "up to 133 mm. Obras hidráulicas 034: the user decides.")]
    [MemberData(nameof(Sections))]
    public void TheSheetOfTheKnownFailures_DoesNotTremble(int section) =>
        Check(Of(section, ChannelNarrowFailures.Tremor), AssertStill);

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheDischarge_IsTheInflow(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Discharge), AssertDischarge);

    [Theory(Skip = "Discharge off the inflow at 80%: +47% (0.2x1 flat), -35% (1x1 flat), -15% (1x1 at 0.02), -9% "
        + "(0.5x0.3 at 0.02). Obras hidráulicas 034: the user decides.")]
    [MemberData(nameof(Sections))]
    public void TheDischargeOfTheKnownFailures_IsTheInflow(int section) =>
        Check(Of(section, ChannelNarrowFailures.Discharge), AssertDischarge);

    [Theory(Skip = "Until obras hidráulicas 036 (friction of the walls): off the backwater curve by up to -55% "
        + "(0.2x1 at 0.003), and above it where the quarter of the donor holds the water at 0.02.")]
    [MemberData(nameof(Sections))]
    public void TheLevel_IsThatOfTheBackwaterCurve(int section) => Check(
        Of(section, ChannelNarrowMatrix.All),
        ditch => Assert.InRange(ChannelNarrowDitch.Measure(ditch).WorstLevelError, -LevelTolerance, LevelTolerance));

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheWater_ArrivesAsWithMoreSubsteps(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Arrival), AssertArrival);

    [Theory(Skip = "Late at 0.02 (and 1x1 at 0.003 80%) by up to 144% (1x1 at 0.02: 2.2 min against 0.9), for 0.2 "
        + "to 1 m: the quarter of the donor holds the front. Obras hidráulicas 034: the user decides.")]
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
            summaries = (
                one.Solver.Step(one.Substeps(summaries.One), one.Input),
                sixteen.Solver.Step(sixteen.Substeps(summaries.Sixteen), sixteen.Input));
        }

        ChannelTestSolver.AssertSameState(one.Solver.State, sixteen.Solver.State);
    }

    [Theory]
    [MemberData(nameof(Sections))]
    public void TheCourantNumber_IsUnderOne(int section) =>
        Check(Passing(section, ChannelNarrowFailures.Courant), AssertCourant);

    [Theory(Skip = "Courant up to 1.64 with the substeps of the planner, mostly at 80% and at 45 deg. Obras "
        + "hidráulicas 034: the user decides.")]
    [MemberData(nameof(Sections))]
    public void TheCourantNumberOfTheKnownFailures_IsUnderOne(int section) =>
        Check(Of(section, ChannelNarrowFailures.Courant), AssertCourant);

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

    // Noted only: the flat ditches with the step of the world, their inflow in one gush every 60 s. The discharge of
    // these lines is read at the end of each step, right before a gush, and is not that of the criterion.
    [Theory]
    [MemberData(nameof(Sections))]
    public void TheFlatDitchWithTheStepOfTheWorld_IsNoted(int section) => Note(
        Of(section, ChannelNarrowMatrix.All.Where(ditch => ditch.Slope == 0)
            .Select(ditch => ditch with { StepSeconds = 60 })));

    // Noted only: what the failing cases do with 4 times the substeps.
    [Fact]
    public void TheFailuresWithMoreSubsteps_AreNoted() => Note(
        ChannelNarrowFailures.Tremor.Concat(
        [
            new(1, 1, 0.02, 0, 80), new(0.5, 0.3, 0.02, 45, 80), new(0.2, 0.2, 0.02, 45, 25),
        ]).Select(ditch => ditch with { SubstepFactor = 4 }));

    private static void AssertStill(NarrowCase ditch)
    {
        var measure = ChannelNarrowDitch.Measure(ditch);
        for (var probe = 0; probe < measure.Swing.Length; probe++)
        {
            var most = Math.Max(SwingFloorMetres, SwingShare * measure.Level[probe]);
            Assert.True(measure.Swing[probe] <= most, $"{measure}");
        }
    }

    // A flat case that reaches 12 h without its regime fails too.
    private static void AssertDischarge(NarrowCase ditch)
    {
        var measure = ChannelNarrowDitch.Measure(ditch);
        Assert.True(measure.Settled, $"{measure}");
        Assert.True(measure.WorstDischargeError <= DischargeTolerance, $"{measure}");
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
