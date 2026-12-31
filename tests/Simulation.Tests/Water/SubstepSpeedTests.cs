using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The depth of a sloping ditch does not depend on the substeps (obras hidráulicas 054): that of the step of the
/// world, of 60 s, with the substeps of the planner, against some 32 substeps in every 2 s.
/// </summary>
[Trait("Category", "Slow")]
public sealed class SubstepSpeedTests(ITestOutputHelper output)
{
    private const double Tolerance = 0.05;
    private const int WorldStepSeconds = 60;

    // The planner gives 2 or 3 substeps in 2 s to these ditches.
    private const int ReferenceFactor = 16;

    private static readonly (double Width, double Depth)[] Sections = [(0.5, 0.3), (1, 0.5)];
    private static readonly int[] FlowPercents = [5, 15, 25];

    [Theory]
    [InlineData(0.01)]
    [InlineData(0.02)]
    [InlineData(0.05)]
    public void ASlopingDitch_IsAsDeepAsWithManySubsteps(double slope)
    {
        var cases = Sections
            .SelectMany(section => FlowPercents
                .Select(percent => new NarrowCase(section.Width, section.Depth, slope, 0, percent)))
            .ToArray();
        var runs = cases.Select(ditch => ditch with { StepSeconds = WorldStepSeconds })
            .Concat(cases.Select(ditch => ditch with { SubstepFactor = ReferenceFactor }))
            .ToArray();
        var measures = new NarrowMeasure[runs.Length];
        Parallel.For(0, runs.Length, i => measures[i] = ChannelNarrowDitch.Measure(runs[i]));
        foreach (var measure in measures)
        {
            output.WriteLine($"{measure}");
        }

        Assert.All(measures.Zip(measures.Skip(cases.Length)), pair =>
        {
            var worst = pair.First.Level.Zip(pair.Second.Level, (level, exact) => Math.Abs((level / exact) - 1)).Max();
            Assert.True(worst <= Tolerance, $"{worst:0.0%} off: {pair.First} | {pair.Second}");
            Assert.Equal(0, pair.First.OutsideLitres);
        });
    }
}
