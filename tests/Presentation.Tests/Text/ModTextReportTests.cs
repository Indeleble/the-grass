using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>Grouping of text failures by mod (story textos-traducibles 016, ADR-0027 D9).</summary>
public class ModTextReportTests
{
    private const string Base = "base";
    private const string First = "mod:first";
    private const string Second = "mod:second";
    private const string Third = "mod:third";

    [Fact]
    public void DefaultReport_IsEmpty() => Assert.Empty(default(ModTextReport).Mods);

    [Fact]
    public void ABuilderWithoutFailures_GivesAnEmptyReport() => Assert.Empty(Builder().Build().Mods);

    [Fact]
    public void Mods_FollowTheLoadOrder_NotTheOrderOfTheFailures()
    {
        var report = Builder().Add([Warning(Third), Warning(First), Warning(Second)]).Build();

        Assert.Equal([First, Second, Third], report.Mods.Select(mod => mod.Origin));
    }

    [Fact]
    public void ErrorsAndWarnings_AreSplitWithinEachMod()
    {
        var report = Builder().Add([Warning(First, "a"), Error(First, "b"), Warning(First, "c")]).Build();

        var mod = Assert.Single(report.Mods);
        Assert.Equal(["b"], mod.Errors.Select(issue => issue.Key));
        Assert.Equal(["a", "c"], mod.Warnings.Select(issue => issue.Key));
        Assert.Equal(3, mod.FailureCount);
    }

    [Fact]
    public void ARepeatedFailure_CountsOnce()
    {
        var report = Builder().Add([Error(First), Error(First)]).Add([Error(First)]).Build();

        Assert.Equal(1, Assert.Single(report.Mods).FailureCount);
    }

    [Fact]
    public void ABaseGameFailure_NeverMakesAModEntry()
    {
        var report = Builder()
            .Add([Error(Base), Warning(Base)])
            .Add([Diagnostic(Base, TextSeverity.Error)])
            .Build();

        Assert.Empty(report.Mods);
    }

    // Runtime diagnostics of the catalogue carry no origin: they cannot be blamed on a mod.
    [Fact]
    public void AFailureWithoutOrigin_NeverMakesAModEntry() =>
        Assert.Empty(Builder().Add([Diagnostic(string.Empty, TextSeverity.Warning)]).Build().Mods);

    [Fact]
    public void AModMissingFromTheLoadOrder_GoesLastInsteadOfBeingLost()
    {
        var report = Builder().Add([Error("mod:zeta"), Error("mod:alpha"), Error(Third)]).Build();

        Assert.Equal([Third, "mod:alpha", "mod:zeta"], report.Mods.Select(mod => mod.Origin));
    }

    [Fact]
    public void ADiagnostic_KeepsItsDataAndItsEnglishDetail()
    {
        var report = Builder().Add([Diagnostic(First, TextSeverity.Warning)]).Build();

        var issue = Assert.Single(Assert.Single(report.Mods).Warnings);
        Assert.Equal(
            new ModTextIssue(First, TextSeverity.Warning, "UnknownParameter", "es/a.po", 7, "ui.a", "the detail"),
            issue);
    }

    [Fact]
    public void ABuiltReport_IsReadOnlyAndDoesNotChangeWithTheBuilder()
    {
        var builder = Builder().Add([Error(First, "a")]);
        var report = builder.Build();

        builder.Add([Error(First, "b"), Error(Second)]);

        var mod = Assert.Single(report.Mods);
        Assert.Equal(1, mod.FailureCount);
        Assert.Throws<NotSupportedException>(() => ((IList<ModTextSection>)report.Mods).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<ModTextIssue>)mod.Errors).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<ModTextIssue>)mod.Warnings).Add(Warning(First)));
    }

    private static ModTextReportBuilder Builder() => new(Base, [Base, First, Second, Third]);

    private static ModTextIssue Error(string origin, string key = "ui.a") => Issue(origin, TextSeverity.Error, key);

    private static ModTextIssue Warning(string origin, string key = "ui.a") => Issue(origin, TextSeverity.Warning, key);

    private static ModTextIssue Issue(string origin, TextSeverity severity, string key) =>
        new(origin, severity, "FormError", "es/a.po", 3, key, "the detail");

    private static TextDiagnostic Diagnostic(string origin, TextSeverity severity) =>
        new(TextDiagnosticKind.UnknownParameter, origin, "es/a.po", 7, "ui.a", "the detail", BlocksStartup: false, severity);
}
