using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The visible water that does not reach the river (story montaje 047), on maps drawn by hand.</summary>
public sealed class IsolatedWaterTests
{
    private const int Visible = 10;

    // 'R' is a cell of the river with visible water, '#' visible water, '.' a film under it and ' ' dry.
    [Fact]
    public void Water_JoinedWithTheRiver_IsNotIsolated() =>
        Assert.Equal(0, Search("R#  ", " #  ", " ###", "    ").Bodies);

    [Fact]
    public void Water_Apart_IsCountedWithWhereTheLargestIs()
    {
        var found = Search("R  #", "    ", "##  ", "#  #");

        Assert.Equal(new IsolatedWaterFound(3, 5, 5 * Visible, new GridCell(0, 2), 3 * Visible), found);
    }

    // CA-H047M-3: water crosses the sides of a cell, never its corners.
    [Fact]
    public void Water_ThatOnlyTouchesTheRiverByACorner_IsIsolated() =>
        Assert.Equal((1, 1), Counted(Search("R   ", " #  ", "    ", "    ")));

    // A film joins nothing the player sees joined.
    [Fact]
    public void Water_JoinedOnlyByAFilm_IsIsolated() =>
        Assert.Equal((1, 2), Counted(Search("R.##", "    ", "    ", "    ")));

    // The last cell of a row and the first of the next one are not neighbours.
    [Fact]
    public void Water_AtBothEndsOfTheMap_IsNotJoinedAcrossIt() =>
        Assert.Equal((1, 1), Counted(Search("   R", "#   ", "    ", "    ")));

    [Fact]
    public void ADryRiver_JoinsNothing() => Assert.Equal((1, 2), Counted(Search("r## ", "    ", "    ", "    ")));

    // It keeps its buffers: what it found before is no longer there.
    [Fact]
    public void Search_Twice_ForgetsTheFirstSheet()
    {
        string[] apart = ["R  #", "    ", "    ", "    "];
        var search = SearchOf(apart);

        search.In(Sheet(apart));

        Assert.Equal(0, search.In(Sheet(["R   ", "    ", "    ", "    "])).Bodies);
        Assert.Equal((1, 1), Counted(search.In(Sheet(apart))));
    }

    private static (int Bodies, int Cells) Counted(IsolatedWaterFound found) => (found.Bodies, found.Cells);

    private static IsolatedWaterFound Search(params string[] rows) => SearchOf(rows).In(Sheet(rows));

    private static IsolatedWater SearchOf(string[] rows)
    {
        var cells = string.Concat(rows);
        var river = Enumerable.Range(0, cells.Length).Where(cell => cells[cell] is 'R' or 'r').Select(cell => new CellIndex(cell));
        return new IsolatedWater(new GridShape(4, 4, 4), [.. river], Visible);
    }

    private static WaterSheet Sheet(string[] rows) =>
        new(1, string.Concat(rows).Select(mark => mark switch { 'R' or '#' => Visible, '.' => Visible - 1, _ => 0 }).ToArray());
}
