using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// Digging and filling with exact volume (ADR-0008 D3 and D7).
public class TerrainEditTests
{
    private const int ChunkSide = 16;
    private const int Cells = ChunkSide * ChunkSide;

    // The levels of the worked example of ADR-0008 D3, in units of 0.1 mm.
    private const int Reference = 100_000;
    private const int BottomTop = 97_000;
    private const int FullTopLayer = Reference - BottomTop;

    private const long CubicCentimetresPerUnit = 400;

    private const byte Top = 0;
    private const byte Bottom = 1;
    private const byte Rock = 2;
    private const byte Earth = 3;
    private const int SubstrateCount = 4;

    private static readonly GridShape Shape = new(ChunkSide, ChunkSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    // A flat map without fills.
    private static InitialTerrain Flat() => new()
    {
        Shape = Shape,
        SubstrateIds = ["substrate.top", "substrate.bottom", "substrate.rock", "substrate.earth"],
        Surface = Filled(Reference),
        ReferenceSurface = Filled(Reference),
        TopLayerSubstrate = Filled(Top),
        BottomSubstrate = Filled(Bottom),
        BottomTop = Filled(BottomTop),
        Occupancy = Filled((byte)0),
    };

    private static CellThickness On(int cell, int units) => new(new CellIndex(cell), units);

    private static FillStratumRow Row(int cell, int thickness, byte substrate = Earth, bool hasSoil = false) =>
        new(new CellIndex(cell), substrate, thickness, hasSoil);

    private static MaterialVolume Material(byte substrate, bool hasSoil, int units) =>
        new(substrate, hasSoil, new Volume(units * CubicCentimetresPerUnit));

    private static TerrainEdit Dig(params CellThickness[] cells) => TerrainEdit.Excavation(cells);

    private static TerrainEdit Lay(byte substrate, bool hasSoil, params CellThickness[] cells) =>
        TerrainEdit.Fill(cells, substrate, hasSoil);

    private static IReadOnlyList<MaterialVolume> Applied(TerrainEditor editor, TerrainEdit edit)
    {
        Assert.True(editor.CanApply(edit, out var reason));
        Assert.Equal(ReasonCode.None, reason);

        return editor.Apply(edit);
    }

    // The fills of a cell from top to bottom, as the column shows them.
    private static List<FillStratumRow> Pile(TerrainGrid grid, int cell)
    {
        var column = grid.Column(new CellIndex(cell));
        var pile = new List<FillStratumRow>();
        for (var depth = 0; depth < column.FillCount; depth++)
        {
            pile.Add(column.FillFromTop(depth));
        }

        return pile;
    }

    private static void AssertCell(
        TerrainGrid grid, int cell, int surface, int topLayer, int bottomTop, params FillStratumRow[] topToBottom)
    {
        var column = grid.Column(new CellIndex(cell));

        Assert.Equal(new Elevation(surface), grid.Surface(new CellIndex(cell)));
        Assert.Equal(topLayer, column.TopLayerThickness);
        Assert.Equal(new Elevation(bottomTop), column.BottomTop);
        Assert.Equal(topToBottom, Pile(grid, cell));
    }

    [Fact]
    public void Apply_TheWorkedExample_MatchesItsTableStepByStep()
    {
        var grid = new TerrainGrid(Flat());
        var editor = new TerrainEditor(grid);

        var first = Applied(editor, Dig(On(0, 2000)));

        Assert.Equal([Material(Top, true, 2000)], first);
        AssertCell(grid, 0, surface: 98_000, topLayer: 1000, BottomTop);

        var second = Applied(editor, Lay(Earth, false, On(0, 5000)));

        Assert.Equal([Material(Earth, false, 5000)], second);
        AssertCell(grid, 0, surface: 103_000, topLayer: 1000, BottomTop, Row(0, 5000));

        var third = Applied(editor, Dig(On(0, 6000)));

        Assert.Equal([Material(Top, true, 1000), Material(Earth, false, 5000)], third);
        AssertCell(grid, 0, surface: 97_000, topLayer: 0, BottomTop);

        // What came out goes back in the order it lay: the layer first, then X.
        var layer = Applied(editor, Lay(Top, true, On(0, 1000)));
        var earth = Applied(editor, Lay(Earth, false, On(0, 5000)));

        Assert.Equal([Material(Top, true, 1000)], layer);
        Assert.Equal([Material(Earth, false, 5000)], earth);
        AssertCell(grid, 0, surface: 103_000, topLayer: 0, BottomTop, Row(0, 5000), Row(0, 1000, Top, true));
        AssertCell(grid, 1, Reference, FullTopLayer, BottomTop);
    }

    [Fact]
    public void Apply_ADig_TakesThePileFromTheTop()
    {
        var grid = new TerrainGrid(Flat() with
        {
            Surface = Filled(Reference + 3000),
            FillStrata = [Row(0, 2000, Rock), Row(0, 300, Earth, true), Row(0, 700)],
        });

        var taken = Applied(new TerrainEditor(grid), Dig(On(0, 800)));

        Assert.Equal([Material(Earth, false, 700), Material(Earth, true, 100)], taken);
        AssertCell(grid, 0, Reference + 2200, FullTopLayer, BottomTop, Row(0, 200, Earth, true), Row(0, 2000, Rock));
    }

    [Fact]
    public void Apply_ADigPastTheTopLayer_TakesTheBottomLayerWithoutSoil()
    {
        var grid = new TerrainGrid(Flat());

        var taken = Applied(new TerrainEditor(grid), Dig(On(0, FullTopLayer + 500)));

        Assert.Equal([Material(Top, true, FullTopLayer), Material(Bottom, false, 500)], taken);
        AssertCell(grid, 0, surface: BottomTop - 500, topLayer: 0, bottomTop: BottomTop - 500);
    }

    [Fact]
    public void Apply_ADigThroughAnOutcrop_TakesItsRockAndThenTheBottomLayer()
    {
        var grid = new TerrainGrid(Flat() with
        {
            Surface = Filled(Reference + 20_000),
            BottomTop = Filled(Reference),
            FillStrata = [Row(0, 20_000, Rock)],
        });

        var taken = Applied(new TerrainEditor(grid), Dig(On(0, 20_001)));

        Assert.Equal([Material(Bottom, false, 1), Material(Rock, false, 20_000)], taken);
        AssertCell(grid, 0, surface: Reference - 1, topLayer: 0, bottomTop: Reference - 1);
    }

    [Fact]
    public void Apply_SeveralCells_AddsTheVolumesOfEachMaterial()
    {
        var grid = new TerrainGrid(Flat());

        var taken = Applied(new TerrainEditor(grid), Dig(On(3, 100), On(0, FullTopLayer + 1), On(17, 250)));

        Assert.Equal([Material(Top, true, FullTopLayer + 350), Material(Bottom, false, 1)], taken);
    }

    [Theory]
    [InlineData(Earth, false, Earth, false, 1)]
    [InlineData(Earth, true, Earth, true, 1)]
    [InlineData(Earth, false, Earth, true, 2)]
    [InlineData(Earth, true, Earth, false, 2)]
    [InlineData(Earth, false, Rock, false, 2)]
    public void Apply_AFill_MergesWithTheStratumOnTopOnlyIfItIsAlike(
        byte first, bool firstSoil, byte second, bool secondSoil, int strata)
    {
        var grid = new TerrainGrid(Flat());
        var editor = new TerrainEditor(grid);

        Applied(editor, Lay(first, firstSoil, On(0, 300)));
        Applied(editor, Lay(second, secondSoil, On(0, 200)));

        FillStratumRow[] expected = strata == 1
            ? [Row(0, 500, first, firstSoil)]
            : [Row(0, 200, second, secondSoil), Row(0, 300, first, firstSoil)];
        AssertCell(grid, 0, Reference + 500, FullTopLayer, BottomTop, expected);
    }

    [Fact]
    public void Apply_AFill_NeverMergesPastTheStratumOnTop()
    {
        var grid = new TerrainGrid(Flat());
        var editor = new TerrainEditor(grid);

        Applied(editor, Lay(Earth, false, On(0, 1)));
        Applied(editor, Lay(Rock, false, On(0, 2)));
        Applied(editor, Lay(Earth, false, On(0, 3)));

        Assert.Equal([Row(0, 3), Row(0, 2, Rock), Row(0, 1)], Pile(grid, 0));
    }

    [Fact]
    public void Apply_AFill_DoesNotMergeWithThePileOfTheCellBefore()
    {
        var grid = new TerrainGrid(Flat());
        var editor = new TerrainEditor(grid);

        Applied(editor, Lay(Earth, false, On(4, 10)));
        Applied(editor, Lay(Earth, false, On(5, 20)));

        Assert.Equal([Row(4, 10)], Pile(grid, 4));
        Assert.Equal([Row(5, 20)], Pile(grid, 5));
    }

    private static List<FillStratumRow> TableOf(TerrainGrid grid)
    {
        var rows = new List<FillStratumRow>();
        foreach (var row in grid.FillStrata(new TerrainChunk(0)))
        {
            rows.Add(row);
        }

        return rows;
    }

    // Piles of cells 1, 3 and 5, so that the edited cells fall before, between, on and after them.
    private static InitialTerrain WithScatteredPiles()
    {
        var surfaces = Filled(Reference);
        surfaces[1] = Reference + 150;
        surfaces[3] = Reference + 200;
        surfaces[5] = Reference + 300;

        return Flat() with
        {
            Surface = surfaces,
            FillStrata = [Row(1, 100), Row(1, 50, Rock), Row(3, 200), Row(5, 300, Rock)],
        };
    }

    [Fact]
    public void Apply_AFillOfSeveralCells_KeepsTheTableSortedAroundTheOtherPiles()
    {
        var grid = new TerrainGrid(WithScatteredPiles());

        Applied(new TerrainEditor(grid), Lay(Earth, false, On(6, 4), On(0, 1), On(2, 2), On(3, 3), On(5, 5)));

        Assert.Equal(
            [
                Row(0, 1), Row(1, 100), Row(1, 50, Rock), Row(2, 2), Row(3, 203), Row(5, 300, Rock), Row(5, 5),
                Row(6, 4),
            ],
            TableOf(grid));
    }

    [Fact]
    public void Apply_ADigOfSeveralCells_DropsOnlyTheEmptiedStrata()
    {
        var grid = new TerrainGrid(WithScatteredPiles());

        var taken = Applied(new TerrainEditor(grid), Dig(On(5, 300), On(1, 120), On(2, 10)));

        Assert.Equal([Row(1, 30), Row(3, 200)], TableOf(grid));
        Assert.Equal(
            [Material(Top, true, 10), Material(Rock, false, 350), Material(Earth, false, 70)], taken);
    }

    private const int BlockedCell = 9;

    // A map with one cell of a ditch (N1) and one that is only closed to building and sowing.
    private static InitialTerrain WithABlockedCell()
    {
        var occupancy = Filled((byte)0);
        occupancy[BlockedCell] = (byte)CellOccupancy.ChannelCell;
        occupancy[BlockedCell + 1] = (byte)(CellOccupancy.NoBuilding | CellOccupancy.NoSowing);

        return Flat() with
        {
            Surface = Filled(Reference + 700),
            Occupancy = occupancy,
            FillStrata = [Row(0, 700), Row(2, 700)],
        };
    }

    private static void AssertRefused(TerrainEdit edit, ReasonCode expected)
    {
        var grid = new TerrainGrid(WithABlockedCell());

        Assert.False(new TerrainEditor(grid).CanApply(edit, out var reason));

        Assert.Equal(expected, reason);
        for (var cell = 0; cell < Cells; cell++)
        {
            Assert.Equal(new Elevation(Reference + 700), grid.Surface(new CellIndex(cell)));
        }

        Assert.Equal([Row(0, 700)], Pile(grid, 0));
        Assert.Equal([Row(2, 700)], Pile(grid, 2));
    }

    [Theory]
    [InlineData(Cells, 100)]
    [InlineData(int.MaxValue, 100)]
    public void CanApply_ACellOffTheMap_RefusesTheWholeEdit(int cell, int units)
    {
        AssertRefused(Dig(On(0, 100), On(cell, units)), TerrainEditReasons.OffMap);
        AssertRefused(Lay(Earth, false, On(0, 100), On(cell, units)), TerrainEditReasons.OffMap);
    }

    [Fact]
    public void CanApply_ABlockedCell_RefusesTheWholeEdit()
    {
        AssertRefused(Dig(On(0, 100), On(BlockedCell, 100)), TerrainEditReasons.CellBlocked);
        AssertRefused(Lay(Earth, false, On(0, 100), On(BlockedCell, 100)), TerrainEditReasons.CellBlocked);
    }

    [Fact]
    public void CanApply_ACellClosedOnlyToBuildingAndSowing_IsAccepted()
    {
        var editor = new TerrainEditor(new TerrainGrid(WithABlockedCell()));

        Assert.True(editor.CanApply(Dig(On(BlockedCell + 1, 100)), out _));
    }

    [Fact]
    public void CanApply_ARepeatedCell_RefusesTheWholeEdit()
    {
        AssertRefused(Dig(On(2, 100), On(0, 100), On(2, 100)), TerrainEditReasons.RepeatedCell);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CanApply_AThicknessThatIsNotPositive_RefusesTheWholeEdit(int units)
    {
        AssertRefused(Dig(On(0, 100), On(1, units)), TerrainEditReasons.ThicknessNotPositive);
        AssertRefused(Lay(Earth, false, On(0, 100), On(1, units)), TerrainEditReasons.ThicknessNotPositive);
    }

    [Fact]
    public void CanApply_AFillOfAnUnknownSubstrate_IsRefused()
    {
        AssertRefused(Lay(SubstrateCount, false, On(0, 100)), TerrainEditReasons.UnknownSubstrate);
    }

    [Theory]
    [InlineData(int.MaxValue - Reference, true, true)]
    [InlineData(int.MaxValue - Reference + 1, true, false)]
    [InlineData(int.MaxValue, false, true)]
    public void CanApply_AtTheLimitOfTheElevations_RefusesOnlyWhatDoesNotFit(int units, bool fill, bool fits)
    {
        var editor = new TerrainEditor(new TerrainGrid(Flat()));
        var edit = fill ? Lay(Earth, false, On(0, units)) : Dig(On(0, units));

        Assert.Equal(fits, editor.CanApply(edit, out var reason));

        Assert.Equal(fits ? ReasonCode.None : TerrainEditReasons.ElevationOutOfRange, reason);
    }

    [Fact]
    public void CanApply_ADigBelowTheLowestElevation_IsRefused()
    {
        var surfaces = Filled(Reference);
        surfaces[0] = int.MinValue + 10;
        var editor = new TerrainEditor(new TerrainGrid(Flat() with { Surface = surfaces }));

        Assert.False(editor.CanApply(Dig(On(0, 11)), out var reason));
        Assert.Equal(TerrainEditReasons.ElevationOutOfRange, reason);
    }

    // Whatever is accepted must apply: the derived thickness of the layers must not overflow either.
    [Fact]
    public void Apply_DownToTheLowestElevation_DoesNotFail()
    {
        var grid = new TerrainGrid(Flat());
        var editor = new TerrainEditor(grid);
        const int first = int.MaxValue;
        const int rest = (int)(Reference - (long)int.MinValue - first);

        Applied(editor, Dig(On(0, first)));
        var taken = Applied(editor, Dig(On(0, rest)));

        Assert.Equal([Material(Bottom, false, rest)], taken);
        AssertCell(grid, 0, int.MinValue, topLayer: 0, bottomTop: int.MinValue);
    }

    [Fact]
    public void CanApply_AnAcceptableEdit_ChangesNothing()
    {
        var grid = new TerrainGrid(Flat());

        Assert.True(new TerrainEditor(grid).CanApply(Dig(On(0, 100)), out _));

        AssertCell(grid, 0, Reference, FullTopLayer, BottomTop);
    }

    // Determinism: the cells are walked by index, so the first fault by index is the one reported.
    [Fact]
    public void CanApply_SeveralFaults_ReportsThatOfTheLowestCellInAnyArrivalOrder()
    {
        CellThickness[] low = [On(1, 0), On(BlockedCell, 100)];
        CellThickness[] reversed = [On(BlockedCell, 100), On(1, 0)];

        AssertRefused(Dig(low), TerrainEditReasons.ThicknessNotPositive);
        AssertRefused(Dig(reversed), TerrainEditReasons.ThicknessNotPositive);
    }

    [Fact]
    public void Apply_TheSameCellsInAnyOrder_LeavesTheSameRowsAndVolumes()
    {
        CellThickness[][] orders =
        [
            [On(0, 10), On(17, 20), On(200, 30)],
            [On(200, 30), On(0, 10), On(17, 20)],
            [On(17, 20), On(200, 30), On(0, 10)],
        ];

        foreach (var cells in orders)
        {
            var grid = new TerrainGrid(Flat());
            var editor = new TerrainEditor(grid);
            var given = cells.ToArray();

            var laid = Applied(editor, Lay(Earth, false, cells));

            Assert.Equal([Material(Earth, false, 60)], laid);
            var rows = new List<FillStratumRow>();
            foreach (var row in grid.FillStrata(new TerrainChunk(0)))
            {
                rows.Add(row);
            }

            Assert.Equal([Row(0, 10), Row(17, 20), Row(200, 30)], rows);

            // The editor sorts a copy: the edit of the caller stays as it was.
            Assert.Equal(given, cells);
        }
    }
}
