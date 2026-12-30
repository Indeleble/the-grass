using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 041: the stretches of a chain of cells that stay out of the holes.</summary>
public sealed class DitchMouthsTests
{
    private const int Land = 100;
    private const int Low = 50;

    // A chain is told a letter per cell: L land, h a lower cell of water or trench, f one filled back to the land.
    [Theory]
    [InlineData("LLLhhh", "0+3>")]
    [InlineData("hhhLLL", "<2+3")]
    [InlineData("LLhLL", "0+2>,<2+2")]
    [InlineData("LhLhL", "0+1>,<1+2>,<3+1")]
    [InlineData("hhLhh", "<1+2>")]
    [InlineData("hhhh", "")]
    [InlineData("LLLL", "0+3")]
    [InlineData("LLfffLL", "0+6")]
    public void Split_GivesTheStretchesOfLandWithTheirMouths(string cells, string expected)
    {
        var chain = cells.Select((_, i) => new CellIndex(i)).ToList();
        var candidates = chain.Where(cell => cells[cell.Value] != 'L').ToHashSet();

        var stretches = DitchMouths.Split(chain, candidates, cell => cells[cell.Value] == 'h' ? Low : Land);

        Assert.Equal(expected, string.Join(",", stretches.Select(Told)));
    }

    // "<" is a mouth at the start, ">" one at the end; then the first face and how many.
    private static string Told(DitchStretch stretch) =>
        $"{(stretch.OpensAtStart ? "<" : string.Empty)}{stretch.FirstFace}+{stretch.FaceCount}" +
        (stretch.OpensAtEnd ? ">" : string.Empty);
}
