using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

/// <summary>
/// Cost of applying a large edit (ADR-0008, risks). It times the machine, so it is explicit and the normal
/// run leaves it out. Build in Release and run the test executable with
/// <c>-explicit only -class TheGrass.Simulation.Tests.World.Terrain.TerrainEditPerformanceTests -showLiveOutput</c>,
/// with <c>DOTNET_TieredCompilation=0</c>.
/// </summary>
public sealed class TerrainEditPerformanceTests(ITestOutputHelper output)
{
    private const int ChunkSide = 16;
    private const int Side = 256;
    private const int Cells = Side * Side;
    private const int EditedCells = 10_000;
    private const int Rounds = 7;
    private const int Level = 100_000;

    // Rows of the pile after the edited cells: each new row has to move all of them.
    [Theory(Explicit = true)]
    [InlineData(0)]
    [InlineData(1_000)]
    [InlineData(10_000)]
    [InlineData(50_000)]
    public void Apply_TenThousandCells(int rowsAfter)
    {
        var cells = Enumerable.Range(0, EditedCells)
            .Select(cell => new CellThickness(new CellIndex(cell), 100))
            .ToArray();

        // The first round only warms the code up.
        var rounds = Enumerable.Range(0, Rounds + 1).Select(_ => Time(cells, rowsAfter)).Skip(1).ToArray();

        Report("fill that adds rows", rowsAfter, rounds.Select(round => round.Fill).ToArray());
        Report("fill that merges", rowsAfter, rounds.Select(round => round.Merge).ToArray());
        Report("excavation that removes rows", rowsAfter, rounds.Select(round => round.Dig).ToArray());
    }

    private static (double Fill, double Merge, double Dig) Time(CellThickness[] cells, int rowsAfter)
    {
        var grid = new TerrainGrid(Terrain(rowsAfter));
        var editor = new TerrainEditor(grid);
        var fill = TerrainEdit.Fill(cells, substrate: 0, hasSoil: false);
        var dig = TerrainEdit.Excavation(cells.Select(cell => cell with { Units = 200 }).ToArray());

        var times = (Milliseconds(editor, fill), Milliseconds(editor, fill), Milliseconds(editor, dig));

        Assert.Equal(Level, grid.Surface(new CellIndex(0)).Units);

        return times;
    }

    private static double Milliseconds(TerrainEditor editor, TerrainEdit edit)
    {
        var watch = Stopwatch.StartNew();
        editor.Apply(edit);

        return watch.Elapsed.TotalMilliseconds;
    }

    private static InitialTerrain Terrain(int rowsAfter)
    {
        var levels = Enumerable.Repeat(Level, Cells).ToArray();

        return new InitialTerrain
        {
            Shape = new GridShape(Side, Side, ChunkSide),
            SubstrateIds = ["substrate.top"],
            Surface = levels,
            ReferenceSurface = levels,
            TopLayerSubstrate = new byte[Cells],
            BottomSubstrate = new byte[Cells],
            BottomTop = levels,
            Occupancy = new byte[Cells],
            FillStrata = Enumerable.Range(EditedCells, rowsAfter)
                .Select(cell => new FillStratumRow(new CellIndex(cell), 0, 1, HasSoil: true))
                .ToArray(),
        };
    }

    private void Report(string measure, int rowsAfter, double[] milliseconds)
    {
        var ordered = milliseconds.Order().ToArray();
        output.WriteLine(
            $"{measure}, {rowsAfter} rows after: median {ordered[ordered.Length / 2]:F2} ms, "
            + $"min {ordered[0]:F2} ms, max {ordered[^1]:F2} ms");
    }
}
