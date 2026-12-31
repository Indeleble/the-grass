using System;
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

    // Those that the pond of the valley asks for at the start of a game (channel-valley-cost, seed 1).
    private const int SubstepsOfTheValley = 170;

    // With nothing but the ditch on the map.
    [Theory]
    [InlineData(0.01)]
    [InlineData(0.02)]
    public void ASlopingDitch_IsAsDeepAsWithManySubsteps(double slope) => AssertAsDeep(
        leastSubsteps: 0,
        [
            new(0.5, 0.3, slope, 0, 5), new(0.5, 0.3, slope, 0, 15), new(0.5, 0.3, slope, 0, 25),
            new(1, 0.5, slope, 0, 5), new(1, 0.5, slope, 0, 15), new(1, 0.5, slope, 0, 25),
        ]);

    // Alone, such a ditch passes half of the length of its faces in a substep and is still 28 to 41 % too deep (104 to
    // 126 % with a quarter of the donor). With more water than here, that of 1 m makes waves with any substeps.
    [Fact]
    public void ASteepDitchOfTheValley_IsAsDeepAsWithManySubsteps() => AssertAsDeep(
        SubstepsOfTheValley,
        [
            new(0.5, 0.3, 0.05, 0, 5), new(0.5, 0.3, 0.05, 0, 15), new(0.5, 0.3, 0.05, 0, 25),
            new(1, 0.5, 0.05, 0, 5),
        ]);

    private void AssertAsDeep(int leastSubsteps, NarrowCase[] cases)
    {
        var runs = cases
            .Select(ditch => ditch with { StepSeconds = WorldStepSeconds, LeastSubsteps = leastSubsteps })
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
        });
    }
}
