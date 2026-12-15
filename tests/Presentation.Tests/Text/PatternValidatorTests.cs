using System;
using System.IO;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class PatternValidatorTests
{
    private static readonly PatternSource Entry = new("es.po", 12, "colonist.hungry");

    private readonly PatternValidator _validator = new();

    [Theory]
    [InlineData("Plain text")]
    [InlineData("{x}")]
    [InlineData("{x, number}")]
    [InlineData("{a_1} and {b2}")]
    [InlineData("{n, plural, =0 {none} one {one} other {many}}")]
    [InlineData("{n, plural, =0 {none} =12 {a dozen} few {few} many {many} two {two} zero {zero} other {x}}")]
    [InlineData("{g, select, female {her} male {him} other {them}}")]
    [InlineData("{g, select, female {{n, plural, one {a} other {b}}} other {{n, plural, one {c} other {d}}}}")]
    [InlineData("{n, plural, one {{g, select, female {a} other {b}}} other {c}}")]
    [InlineData("{n, plural, one {{x, number} item} other {{x, number} items}}")]
    [InlineData("It''s {x}")]
    [InlineData("'{'literal'}' {x}")]
    public void ValidPattern_HasNoIssues(string pattern)
    {
        Assert.Empty(_validator.Validate(Entry, pattern));
    }

    [Theory]
    [InlineData("{d, date}", PatternIssueKind.UnsupportedConstruct)]
    [InlineData("{d, time}", PatternIssueKind.UnsupportedConstruct)]
    [InlineData("{n, selectordinal, one {a} other {b}}", PatternIssueKind.UnsupportedConstruct)]
    [InlineData("{x, foo}", PatternIssueKind.UnsupportedConstruct)]
    [InlineData("{n, plural, offset:1 one {a} other {b}}", PatternIssueKind.UnsupportedExtension)]
    [InlineData("{n, number, percent}", PatternIssueKind.UnsupportedNumberStyle)]
    [InlineData("{n, number, currency}", PatternIssueKind.UnsupportedNumberStyle)]
    [InlineData("{n, number, integer}", PatternIssueKind.UnsupportedNumberStyle)]
    [InlineData("{n, number, foo}", PatternIssueKind.UnsupportedNumberStyle)]
    [InlineData("{n, plural, one {# item} other {# items}}", PatternIssueKind.PoundInPlural)]
    [InlineData("{n, plural, other {{g, select, other {#}}}}", PatternIssueKind.PoundInPlural)]
    [InlineData("{x", PatternIssueKind.UnbalancedBraces)]
    [InlineData("{n, plural, other {a}", PatternIssueKind.UnbalancedBraces)]
    [InlineData("{Name}", PatternIssueKind.InvalidParameterName)]
    [InlineData("{n, plural, =1.5 {a} other {b}}", PatternIssueKind.InvalidPluralKey)]
    [InlineData("{n, plural, onee {a} other {b}}", PatternIssueKind.InvalidPluralKey)]
    [InlineData("{n, plural, one {a}}", PatternIssueKind.MissingOther)]
    [InlineData("{g, select, female {a}}", PatternIssueKind.MissingOther)]
    public void RejectedPattern_ReportsItsKind(string pattern, PatternIssueKind expected)
    {
        var issues = _validator.Validate(Entry, pattern);

        Assert.Contains(issues, issue => issue.Kind == expected);
    }

    [Theory]
    [InlineData("{g, select, other {{d, date}}}", PatternIssueKind.UnsupportedConstruct)]
    [InlineData("{n, plural, one {{g, select, a {x}}} other {y}}", PatternIssueKind.MissingOther)]
    [InlineData("{n, plural, other {{g, select, other {{Name}}}}}", PatternIssueKind.InvalidParameterName)]
    public void ErrorInsideNestedBranch_IsFoundWithTheEntrySource(string pattern, PatternIssueKind expected)
    {
        var issue = Assert.Single(_validator.Validate(Entry, pattern), found => found.Kind == expected);

        Assert.Equal(Entry, issue.Source);
    }

    // The library throws from the branch parser for these: the validator must report, never throw.
    [Theory]
    [InlineData("{n, plural, {a} other {c}}")]
    [InlineData("{}")]
    [InlineData("{, }")]
    public void MalformedBranches_AreReportedAsUnparseable(string pattern)
    {
        var issues = _validator.Validate(Entry, pattern);

        Assert.Contains(issues, issue => issue.Kind == PatternIssueKind.Unparseable);
    }

    [Fact]
    public void Describe_NamesFileLineAndKeyInEnglish()
    {
        var issue = Assert.Single(_validator.Validate(Entry, "{d, date}"));

        var text = issue.Describe();

        Assert.Contains("es.po", text, StringComparison.Ordinal);
        Assert.Contains("12", text, StringComparison.Ordinal);
        Assert.Contains("colonist.hungry", text, StringComparison.Ordinal);
        Assert.Contains("'date'", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Issue_IsNeverTheDefaultValue()
    {
        var issues = _validator.Validate(Entry, "{d, date}{n, number, percent}");

        Assert.NotEmpty(issues);
        Assert.All(issues, issue =>
        {
            Assert.NotNull(issue);
            Assert.NotNull(issue.Source);
            Assert.False(string.IsNullOrEmpty(issue.Text));
        });
    }

    [Fact]
    public void SeveralProblems_AreAllReported()
    {
        var issues = _validator.Validate(Entry, "{d, date} {Name} {n, plural, one {# a}}");

        var kinds = issues.Select(issue => issue.Kind).ToHashSet();

        Assert.Contains(PatternIssueKind.UnsupportedConstruct, kinds);
        Assert.Contains(PatternIssueKind.InvalidParameterName, kinds);
        Assert.Contains(PatternIssueKind.MissingOther, kinds);
        Assert.Contains(PatternIssueKind.PoundInPlural, kinds);
    }

    // The validator runs only at start-up. What matters is that its cost does not blow up with the size of the
    // pattern, so the test counts allocated bytes (deterministic, unlike wall-clock time under load) and
    // compares a pattern with another eight times longer: linear growth passes, quadratic growth does not.
    [Fact]
    public void Cost_GrowsLinearlyWithThePatternLength()
    {
        const string unit = "{n, plural, =0 {none} one {{g, select, female {her} other {them}}} other {{x, number} items}} ";
        const int shortRepeats = 50;
        const int longFactor = 8;
        const double linearTolerance = 1.5;

        var shortBytes = AllocatedBy(string.Concat(Enumerable.Repeat(unit, shortRepeats)));
        var longBytes = AllocatedBy(string.Concat(Enumerable.Repeat(unit, shortRepeats * longFactor)));

        Assert.True(shortBytes > 0, "nothing was measured");
        Assert.True(longBytes <= shortBytes * longFactor * linearTolerance, $"{shortBytes} B -> {longBytes} B");
    }

    private long AllocatedBy(string pattern)
    {
        _validator.Validate(Entry, pattern);
        var before = GC.GetAllocatedBytesForCurrentThread();
        _validator.Validate(Entry, pattern);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    [Fact]
    public void OnlyPresentationReferencesTheMessageFormatPackage()
    {
        var root = FindRepositoryRoot();

        Assert.Contains(
            "<PackageReference Include=\"MessageFormat\" Version=\"[8.0.0]\"",
            File.ReadAllText(Path.Combine(root, "src", "Presentation", "Presentation.csproj")),
            StringComparison.Ordinal);
        foreach (var other in new[] { "Simulation", "ModApi", "Content" })
        {
            var project = File.ReadAllText(Path.Combine(root, "src", other, other + ".csproj"));
            Assert.DoesNotContain("MessageFormat", project, StringComparison.Ordinal);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("TheGrass.sln not found above the test binaries.");
    }
}
