using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.SimCli;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.SimCli;

/// <summary>The lines SimCli writes of what MVP games do not have yet (story montaje 010b).</summary>
public sealed class RunReportTests
{
    // CA-MON010b-4
    [Fact]
    public void Header_WithModsAndAbsentSystems_WritesBothInAFixedOrder()
    {
        var lines = Written(report => report.Header(
            "1",
            "hash",
            [ScriptedMod.Loaded("beta", _ => { }), ScriptedMod.Loaded("alpha", _ => { })],
            ["campsite", "founders"]));

        Assert.Contains("mods: alpha@1.0.0, beta@1.0.0", lines);
        Assert.Contains("absent_systems: campsite, founders", lines);
    }

    // CA-MON010b-5
    [Fact]
    public void ModFailures_WithTwo_WritesModAndDayInTheOrderTheyArrived()
    {
        var lines = Written(report => report.ModFailures([new ModFailure("beta", 2), new ModFailure("alpha", 3)]));

        Assert.Equal(["mod_failure: mod=beta day=2", "mod_failure: mod=alpha day=3"], lines);
    }

    // CA-MON010b-5
    [Fact]
    public void ModFailures_WithNone_SaysNone()
    {
        Assert.Equal(["mod_failure: none"], Written(report => report.ModFailures([])));
    }

    // CA-MON010b-7
    [Fact]
    public void Violations_WithOne_WritesStepKindAndResource()
    {
        var violation = new ConservationViolation(
            ConservationViolationKind.Balance, "resource.stone", new LotVariant(0, [], []));

        var lines = Written(report => report.Violations([new RecordedViolation(4, violation)]));

        Assert.Equal(["conservation_violation: step=4 kind=Balance resource=resource.stone"], lines);
    }

    // CA-MON010b-7
    [Fact]
    public void Violations_WithNone_SaysNone()
    {
        Assert.Equal(["conservation_violation: none"], Written(report => report.Violations([])));
    }

    private static string[] Written(Action<RunReport> write)
    {
        using var output = new StringWriter();
        write(new RunReport(output, perSystem: false));
        return output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    }
}
