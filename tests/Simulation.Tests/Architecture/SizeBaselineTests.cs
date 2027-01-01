using System;
using System.Collections.Generic;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>What the baseline of sizes accepts, and what its failures say (calidad-de-codigo 001).</summary>
public sealed class SizeBaselineTests
{
    private static readonly string[] Written =
        ["class-lines Z 301", "method-lines B 32", "method-lines b 31", "parameters B 5"];

    // CA-H001-3
    [Fact]
    public void Baseline_WithTheSameFigure_Passes() =>
        Assert.Empty(SizeBaseline.Compare(["method-lines N.C.M() 31"], Offences(31)));

    [Fact]
    public void Baseline_Outgrown_Fails() =>
        Assert.Contains("32", Assert.Single(SizeBaseline.Compare(["method-lines N.C.M() 31"], Offences(32))),
            StringComparison.Ordinal);

    [Fact]
    public void Baseline_ShrunkButStillOver_Passes() =>
        Assert.Empty(SizeBaseline.Compare(["method-lines N.C.M() 40"], Offences(31)));

    [Theory]
    [InlineData("method-lines N.C.Gone() 31")]
    [InlineData("parameters N.C.M() 5")]
    public void Baseline_LineThatNoLongerApplies_Fails(string line) =>
        Assert.Contains(line, Assert.Single(SizeBaseline.Compare(["method-lines N.C.M() 31", line], Offences(31))),
            StringComparison.Ordinal);

    [Theory]
    [InlineData("method-lines N.C.M()")]
    [InlineData("method-lines N.C.M() 31")]
    public void Baseline_MalformedOrRepeatedLine_Fails(string line) =>
        Assert.Single(SizeBaseline.Compare(["method-lines N.C.M() 31", line], Offences(31)));

    [Fact]
    public void Baseline_IsWrittenInAStableOrder()
    {
        SizeOffence[] offences =
        [
            new(SizeKind.Parameters, "B", 5, []),
            new(SizeKind.MethodLines, "b", 31, []),
            new(SizeKind.MethodLines, "B", 32, []),
            new(SizeKind.ClassLines, "Z", 301, []),
        ];

        Assert.Equal(Written, SizeBaseline.Format(offences));
    }

    private static IReadOnlyList<SizeOffence> Offences(int lines) =>
        [new(SizeKind.MethodLines, "N.C.M()", lines, ["a.cs"])];
}
