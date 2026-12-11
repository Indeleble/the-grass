using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

// entidades 009, CA-E009-2: saving and loading half way changes nothing of what happens afterwards.
public class TableContinuityTests
{
    private const int Steps = 200;

    [Theory]
    [InlineData(Steps / 2)]
    [InlineData(1)]
    [InlineData(Steps - 1)]
    public void ImportingHalfWay_GivesTheHashOfTheContinuousRun(int savedAt)
    {
        var continuous = new Households();
        var first = new Households();
        var issued = new HashSet<long>();
        for (var step = 1; step <= savedAt; step++)
        {
            continuous.Step(step);
            first.Step(step);
            Record(first, issued);
        }

        var loaded = new Households();
        loaded.Import(new CanonicalReader(first.Export()), Households.FullContext());
        var lastBefore = loaded.Table.NextId;

        for (var step = savedAt + 1; step <= Steps; step++)
        {
            continuous.Step(step);
            loaded.Step(step);
            foreach (var id in loaded.Table.Ids)
            {
                // An id issued after the load is a new one.
                Assert.True(id.Value >= lastBefore || issued.Contains(id.Value));
            }
        }

        Assert.Equal(Hash(continuous), Hash(loaded));
    }

    private static void Record(Households households, HashSet<long> issued)
    {
        foreach (var id in households.Table.Ids)
        {
            issued.Add(id.Value);
        }
    }

    private static ulong Hash(Households households)
    {
        var writer = new CanonicalWriter();
        writer.Write(households.Export());
        return writer.ComputeHash();
    }
}
