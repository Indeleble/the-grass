using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>
/// Presentation and Content read no clock and draw no randomness of their own (ADR-0011, ADR-0002 D8). Floating
/// point is theirs to use.
/// </summary>
public class ClockAndRandomOutsideSimulationTests
{
    private static readonly string[] Guarded = ["TheGrass.Presentation", "TheGrass.Content"];

    // One by one and with the reason. An entry that stops matching fails, so the list can only shrink.
    private static readonly (string Type, string Api, string Reason)[] Accepted =
    [
        ("TheGrass.Content.Saves.TemporaryFileName", "System.Guid.NewGuid",
            "the temporary of an atomic write needs a name no other has; it never reaches the state (ADR-0025 D3)"),
    ];

    [Theory]
    [InlineData("TheGrass.Presentation")]
    [InlineData("TheGrass.Content")]
    public void Assembly_UsesNoClockNorRandomnessBeyondTheAcceptedOnes(string assemblyName)
    {
        var found = ForbiddenApiScanner.ScanClockAndRandom(Assembly.Load(assemblyName))
            .Where(use => !Accepted.Any(entry => Matches(entry.Type, entry.Api, use)))
            .ToList();

        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void EveryAcceptedUse_StillExists()
    {
        var found = Guarded
            .SelectMany(name => ForbiddenApiScanner.ScanClockAndRandom(Assembly.Load(name)))
            .ToList();

        var stale = Accepted.Where(entry => !found.Any(use => Matches(entry.Type, entry.Api, use))).ToList();

        Assert.True(stale.Count == 0, "Remove from 'Accepted': " + string.Join(", ", stale));
    }

    [Theory]
    [InlineData(typeof(ClockAndRandomFixture), "System.Random")]
    [InlineData(typeof(ClockAndRandomFixture), "System.DateTime")]
    [InlineData(typeof(ClockAndRandomFixture), "System.DateTimeOffset")]
    [InlineData(typeof(ClockAndRandomFixture), "System.Diagnostics.Stopwatch")]
    [InlineData(typeof(ClockAndRandomFixture), "System.TimeProvider")]
    [InlineData(typeof(ClockAndRandomFixture), "System.Security.Cryptography.RandomNumberGenerator")]
    [InlineData(typeof(ClockAndRandomFixture), "System.Guid.NewGuid")]
    [InlineData(typeof(RandomFileNameFixture), "System.IO.Path.GetRandomFileName")]
    [InlineData(typeof(ClockAndRandomFixture), "System.Environment.get_TickCount")]
    [InlineData(typeof(ClockAndRandomFixture), "System.Environment.get_TickCount64")]
    public void ASampleThatReadsAClockOrDraws_IsReported(Type sample, string api)
    {
        var found = FixtureUses(sample);

        Assert.Contains(found, use => use.Api == api);
    }

    [Theory]
    [InlineData(typeof(FloatingPointFixture))]
    [InlineData(typeof(HashCodeFixture))]
    public void ASampleWithNeitherClockNorRandomness_IsNotReported(Type sample) => Assert.Empty(FixtureUses(sample));

    private static bool Matches(string type, string api, ForbiddenUse use) =>
        use.TypeName.Split('+')[0] == type && use.Api == api;

    private static List<ForbiddenUse> FixtureUses(Type sample) =>
        ForbiddenApiScanner.ScanClockAndRandom(sample.Assembly)
            .Where(use => use.TypeName == sample.FullName)
            .ToList();
}

internal static class RandomFileNameFixture
{
    public static string Name() => Path.GetRandomFileName();
}

internal static class FloatingPointFixture
{
    public static float Half(float value) => MathF.Sin(value) / 2;
}
