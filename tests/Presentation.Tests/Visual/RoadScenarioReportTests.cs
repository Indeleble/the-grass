using System;
using System.Linq;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Visual;

/// <summary>
/// CA-H064-4 and findings 1 to 3 of the independent review: what the run of the scenarios tells and how it exits.
/// Only a run where every scenario was played and matches its reference exits 0.
/// </summary>
public class RoadScenarioReportTests
{
    private const string Context = "day 1 06:00, paused";

    [Fact]
    public void AllMatching_ExitsZeroAndSaysOk()
    {
        var report = new RoadScenarioReport(["a", "b"], approve: false);
        report.Add("a", ScenarioVerdict.Matches, "0 % of pixels differ");
        report.Add("b", ScenarioVerdict.Matches, "0 % of pixels differ");

        Assert.Equal(RoadScenarioReport.ExitMatches, report.ExitCode);
        Assert.StartsWith("# Road scenarios: OK", report.Lines(Context)[0], StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutReference_IsNotOkAndExitsOne()
    {
        var report = new RoadScenarioReport(["a"], approve: false);
        report.Add("a", ScenarioVerdict.NoReference, "no reference");

        Assert.Equal(RoadScenarioReport.ExitFails, report.ExitCode);
        Assert.DoesNotContain("OK", report.Lines(Context)[0], StringComparison.Ordinal);
        Assert.Contains("- NO REFERENCE (1): a", report.Lines(Context));
    }

    [Fact]
    public void WithApproval_AScenarioWithoutReference_ExitsZero()
    {
        var report = new RoadScenarioReport(["a"], approve: true);
        report.Add("a", ScenarioVerdict.NoReference, "no reference");

        Assert.Equal(RoadScenarioReport.ExitMatches, report.ExitCode);
        Assert.Contains("- NO REFERENCE, approved now (1): a", report.Lines(Context));
    }

    [Fact]
    public void ATimeout_FailsEvenWithApproval()
    {
        var report = new RoadScenarioReport(["a"], approve: true);
        report.Add("a", ScenarioVerdict.TimedOut, "still working after 600 frames");

        Assert.Equal(RoadScenarioReport.ExitFails, report.ExitCode);
        Assert.Contains(report.Lines(Context), line => line.StartsWith("- TIMEOUT", StringComparison.Ordinal) && line.EndsWith("(1): a", StringComparison.Ordinal));
    }

    [Fact]
    public void ADifferingScenario_HasItsOwnLineWithItsDetail()
    {
        var report = new RoadScenarioReport(["a"], approve: false);
        report.Add("a", ScenarioVerdict.Differs, "4.8 % of pixels differ; pieces: expected 2, got 3");

        Assert.Equal(RoadScenarioReport.ExitFails, report.ExitCode);
        Assert.Contains("- a: differs, 4.8 % of pixels differ; pieces: expected 2, got 3", report.Lines(Context));
    }

    [Fact]
    public void AnError_ExitsTwoAndTheOtherScenariosAreStillTold()
    {
        var report = new RoadScenarioReport(["a", "b"], approve: false);
        report.Add("a", ScenarioVerdict.Failed, "the reference is not an image");
        report.Add("b", ScenarioVerdict.Matches, "0 % of pixels differ");

        Assert.Equal(RoadScenarioReport.ExitCannotRun, report.ExitCode);
        Assert.Contains("- a: error, the reference is not an image", report.Lines(Context));
        Assert.Contains("- OK (1): b (0 % of pixels differ)", report.Lines(Context));
    }

    [Fact]
    public void AScenarioThatWasNotPlayed_ExitsTwoAndIsNamed()
    {
        var report = new RoadScenarioReport(["a", "b"], approve: false);
        report.Add("a", ScenarioVerdict.Matches, "0 % of pixels differ");

        Assert.Equal(RoadScenarioReport.ExitCannotRun, report.ExitCode);
        Assert.Contains("- NOT PLAYED (1): b", report.Lines(Context));
    }

    [Fact]
    public void ManyScenariosWithoutReferenceOrTimedOut_FitInFifteenLines()
    {
        var ids = Enumerable.Range(0, 30).Select(index => $"s{index}").ToList();
        var report = new RoadScenarioReport(ids, approve: false);
        foreach (var id in ids)
        {
            report.Add(id, int.Parse(id[1..], System.Globalization.CultureInfo.InvariantCulture) % 2 == 0 ? ScenarioVerdict.TimedOut : ScenarioVerdict.NoReference, "x");
        }

        Assert.InRange(report.Lines(Context).Count, 1, 15);
    }

    [Fact]
    public void TheWorstVerdict_IsTheMostSevere()
    {
        Assert.Equal(ScenarioVerdict.Failed, RoadScenarioReport.Worst(ScenarioVerdict.Matches, ScenarioVerdict.Failed, ScenarioVerdict.TimedOut));
        Assert.Equal(ScenarioVerdict.TimedOut, RoadScenarioReport.Worst(ScenarioVerdict.Differs, ScenarioVerdict.TimedOut));
        Assert.Equal(ScenarioVerdict.Differs, RoadScenarioReport.Worst(ScenarioVerdict.NoReference, ScenarioVerdict.Differs));
        Assert.Equal(ScenarioVerdict.NoReference, RoadScenarioReport.Worst(ScenarioVerdict.Matches, ScenarioVerdict.NoReference));
    }
}
