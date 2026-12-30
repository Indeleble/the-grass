using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// A ditch opens towards the lower ground its ends and corners touch (obras hidráulicas 046; rule 3, CA-58 to CA-61).
/// </summary>
public sealed class DitchOpenEndsTests
{
    private const int Side = 12;
    private const double Land = 10;
    private const double Hole = 9;
    private const double Bed = 9.7;
    private const double PlugTolerance = 0.3;
    private const int InflowPerStep = 300;

    // 0.15 m of water in a ditch of 0.5 x 2 m, over its cell of 4 m².
    private const double DitchWater = 0.0375;

    // ----- Which faces open (no water) -----

    [Theory]
    [InlineData(6, 5, true)]
    [InlineData(6, 6, false)]
    [InlineData(7, 5, false)]
    public void End_OpensOnlyTowardsAHoleThatSharesAFace(int holeX, int holeZ, bool opens)
    {
        using var rig = new Rig((x, z) => x == holeX && z == holeZ ? Hole : Land);
        rig.Build(EastRow(2, 5, 3));

        var open = rig.OpenFaces();

        Assert.Equal(opens ? [East(5, 5)] : [], open);
    }

    [Fact]
    public void End_WithAHoleOnItsThreeSides_OpensThreeFaces_AndTheFirstEndAsTheLast()
    {
        using var rig = new Rig((x, z) =>
            (x, z) is (6, 5) or (5, 4) or (5, 6) or (1, 5) ? Hole : Land);
        rig.Build(EastRow(2, 5, 3));

        Assert.Equal(Sorted(East(1, 5), South(5, 4), East(5, 5), South(5, 5)), rig.OpenFaces());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StraightCellAndJunction_OpenNothing(bool junction)
    {
        using var rig = new Rig((x, z) => (x, z) == (3, 4) ? Hole : Land);
        rig.Build(junction ? [.. EastRow(2, 5, 3), South(3, 5)] : EastRow(2, 5, 3));

        Assert.Empty(rig.OpenFaces());
    }

    [Fact]
    public void EndOnTheBorderOfTheMap_OpensNothingBeyondIt()
    {
        using var rig = new Rig((_, _) => Land);
        rig.Build(EastRow(Side - 4, 5, 3));

        Assert.Empty(rig.OpenFaces());
    }

    [Theory]
    [InlineData(9.71, 0, false)]
    [InlineData(9.70, 0, false)]
    [InlineData(9.69, 0, true)]
    [InlineData(9.50, 1, false)]
    public void End_OpensOnlyBelowTheBed_CountingTheWall(double ground, double wall, bool opens)
    {
        using var rig = new Rig((x, z) => (x, z) == (6, 5) ? ground : Land);
        rig.RaiseObstacle(6, 5, wall);
        rig.Build(EastRow(2, 5, 3));

        Assert.Equal(opens ? [East(5, 5)] : [], rig.OpenFaces());
    }

    [Fact]
    public void Corner_OpensItsTwoOuterFaces()
    {
        using var rig = new Rig((x, z) => (x, z) is (7, 2) or (6, 1) ? 9.5 : Land);
        rig.Build([.. EastRow(1, 2, 5), .. Enumerable.Range(2, 5).Select(z => South(6, z))]);

        Assert.Equal(Sorted(South(6, 1), East(6, 2)), rig.OpenFaces());
    }

    // The steps the grid draws a diagonal or an open curve with are not corners.
    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, -1)]
    [InlineData(3, 1)]
    [InlineData(3, -1)]
    public void Staircase_OpensOnlyAtItsEnds(int eastPerSouth, int side)
    {
        var (faces, cells) = Staircase(eastPerSouth);
        bool IsBeside(int x, int z)
        {
            var rows = cells.Where(cell => cell.X == x).Select(cell => cell.Z).ToArray();

            return rows.Length > 0 && (side > 0 ? z > rows.Max() : z < rows.Min());
        }

        using var rig = new Rig((x, z) => IsBeside(x, z) ? 9.5 : Land);
        rig.Build(faces);

        var ends = new[] { cells[0], cells[^1] }.Select(cell => Cell(cell.X, cell.Z).Value).ToArray();
        Assert.All(rig.OpenFaces(), face => Assert.True(
            ends.Any(end => Touches(face, end)), $"face {face.Value} is not of an end"));
        Assert.NotEmpty(rig.OpenFaces());
    }

    [Fact]
    public void HoleCellOfAMouth_OpensNothing()
    {
        using var rig = new Rig((x, z) => (x, z) == (1, 5) ? Hole : (x, z) == (0, 5) ? 8.5 : Land);
        rig.Build(EastRow(1, 5, 4), intake: East(1, 5));

        Assert.Empty(rig.OpenFaces());
    }

    [Fact]
    public void AnotherDitchThroughTheOpenFace_TakesItsPlace_AndRemovingItOpensItAgain()
    {
        using var rig = new Rig((x, z) => (x, z) == (6, 5) ? Hole : Land);
        rig.Build(EastRow(2, 5, 3));
        rig.Run(1);

        rig.Build([East(5, 5)]);
        var built = rig.Run(1);
        rig.Remove(East(5, 5));
        var removed = rig.Run(1);

        Assert.False(Assert.Single(built.ChannelEdits, edit => edit.Face == East(5, 5)).Channel!.Value.IsOpenEnd);
        Assert.True(Assert.Single(removed.ChannelEdits, edit => edit.Face == East(5, 5)).Channel!.Value.IsOpenEnd);
    }

    // ----- With water -----

    [Fact]
    public void SlopeBeyondTheEnd_CarriesAwayWhatComesIn()
    {
        using var one = Slope(1);
        using var sixteen = Slope(16);
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(one.Cell(1, 1), InflowPerStep)],
            Outlets = [.. Enumerable.Range(0, 3).Select(z => one.Cell(one.Shape.WidthCells - 1, z))],
        };

        long added = 0, drained = 0, inRegime = 0;
        const int steps = 5_000;
        const int regime = 500;
        for (var step = 1; step <= steps; step++)
        {
            var out1 = one.Run(input);
            var out16 = sixteen.Run(input);
            Assert.Equal(out1, out16);
            added += InflowPerStep;
            drained += out1;
            inRegime += step > steps - regime ? out1 : 0;
        }

        Assert.InRange(inRegime, (long)(regime * InflowPerStep * 0.95), (long)(regime * InflowPerStep * 1.05));
        Assert.InRange(one.SurfaceAt(51, 1), Bed, 9.80);
        Assert.Equal(0, one.WaterWhere((x, z) => x <= 51 && z != 1));
        Assert.Equal(added - drained, one.Water.Total);
        Assert.All(Enumerable.Range(0, one.Shape.CellCount), i => Assert.True(
            one.Water.State.WaterAt(new CellIndex(i)) >= 0));
        ChannelTestSolver.AssertSameState(one.Water.State, sixteen.Water.State);
    }

    // 100 m of ditch along the middle of three rows, the ground falling beyond its end.
    private static Rig Slope(int threads)
    {
        var rig = new Rig(
            (x, _) => x <= 51 ? Land : 9.5 - (0.02 * (x - 52)), width: 80, height: 4, threads: threads);
        rig.Build(Enumerable.Range(1, 50).Select(x => rig.EastOf(x, 1)).ToArray());

        return rig;
    }

    [Fact]
    public void WithoutInflow_TheDitchEmptiesByItsEnd()
    {
        using var rig = new Rig(
            (x, _) => x <= 11 ? Land : 9.5 - (0.02 * (x - 12)), width: 32, height: 4,
            depth: (x, z) => x is >= 1 and <= 11 && z == 1 ? DitchWater : 0);
        rig.Build(Enumerable.Range(1, 10).Select(x => rig.EastOf(x, 1)).ToArray());

        rig.Run(1_800);

        Assert.True(rig.Water.DitchDepth(11, 1) < 0.01, $"{rig.Water.DitchDepth(11, 1)} m left");
        Assert.Equal(rig.Water.InitialTotal - rig.Drained, rig.Water.Total);
    }

    [Theory]
    [InlineData(9.71, 0)]
    [InlineData(9.70, 0)]
    [InlineData(9.50, 1)]
    public void PluggedEnd_LetsNothingOutUntilTheDitchOverflows(double ground, double wall)
    {
        using var rig = new Rig((x, z) => (x, z) == (8, 5) ? ground : Land, width: 16, height: 8);
        rig.RaiseObstacle(8, 5, wall);
        var ditch = Enumerable.Range(2, 5).Select(x => rig.EastOf(x, 5)).ToArray();
        rig.Build(ditch);
        var input = new WaterStepInput { RiverInflows = [new WaterDeposit(rig.Cell(2, 5), InflowPerStep)] };

        var out0 = 0L;
        var steps = 0;
        while (out0 == 0 && steps++ < 600)
        {
            var full = Enumerable.Range(2, 6).Max(x => rig.SurfaceAt(x, 5));
            rig.Run(input);
            out0 = rig.WaterWhere((x, z) => z != 5 || x < 2 || x > 7);
            Assert.True(out0 == 0 || full > Land - PlugTolerance / 10, $"{out0} units out at {full} m");
        }

        Assert.True(out0 > 0, "it never overflows");
    }

    [Fact]
    public void DiggingBesideTheEndLater_LetsTheWaterOut_OnlyBelowTheBed()
    {
        using var rig = Full();
        rig.Run(20);

        rig.Excavate(8, 5, 9.8);
        rig.Run(20);
        var shallow = rig.WaterWhere((x, z) => x == 8 && z == 5);
        rig.Excavate(8, 5, 9.0);
        rig.Run(1);

        Assert.Equal(0, shallow);
        Assert.True(rig.WaterWhere((x, z) => x == 8 && z == 5) > 0);
    }

    [Fact]
    public void CoveringTheHoleLater_StopsTheFlowInTheNextStep_AndDiggingItAgainResumesIt()
    {
        using var rig = Full();
        rig.Excavate(8, 5, 9.0);
        rig.Run(5);
        var face = rig.EastOf(7, 5);
        Assert.NotEqual(0, rig.Water.State.ChannelFlowAt(face));

        rig.Fill(8, 5, 9.75);
        rig.Run(1);
        var flow = rig.Water.State.ChannelFlowAt(face);
        var stored = rig.WaterWhere((x, z) => x == 8 && z == 5);
        rig.Run(5);

        Assert.Equal(0, flow);
        Assert.Equal(stored, rig.WaterWhere((x, z) => x == 8 && z == 5));
        rig.Excavate(8, 5, 9.0);
        rig.Run(2);
        Assert.NotEqual(0, rig.Water.State.ChannelFlowAt(face));
    }

    [Fact]
    public void WaterOutsideAboveTheBed_BacksUpIntoTheDitch()
    {
        static bool InPool(int x, int z) => x >= 8 && z >= 1;
        using var rig = new Rig(
            (x, z) => InPool(x, z) ? 9.0 : Land, width: 32, height: 24,
            depth: (x, z) => InPool(x, z) ? 0.85 : 0);
        rig.Build(Enumerable.Range(2, 5).Select(x => rig.EastOf(x, 5)).ToArray());

        rig.Run(900);

        Assert.InRange(rig.SurfaceAt(7, 5), 9.84, 9.86);
        Assert.Equal(rig.Water.InitialTotal, rig.Water.Total);
    }

    // A ditch from x = 2 to 7 on flat land with 0.15 m of water.
    private static Rig Full()
    {
        var rig = new Rig(
            (_, _) => Land, width: 16, height: 8, depth: (x, z) => x is >= 2 and <= 7 && z == 5 ? DitchWater : 0);
        rig.Build(Enumerable.Range(2, 5).Select(x => rig.EastOf(x, 5)).ToArray());

        return rig;
    }

    private static (FaceIndex[] Faces, (int X, int Z)[] Cells) Staircase(int eastPerSouth)
    {
        var faces = new List<FaceIndex>();
        var cells = new List<(int X, int Z)> { (1, 2) };
        for (var k = 0; k < 9; k++)
        {
            var (x, z) = cells[^1];
            var south = k % (eastPerSouth + 1) == eastPerSouth;
            faces.Add(south ? South(x, z) : East(x, z));
            cells.Add(south ? (x, z + 1) : (x + 1, z));
        }

        return ([.. faces], [.. cells]);
    }

    private static bool Touches(FaceIndex face, int cell) =>
        face.Value / 2 == cell || (face.Value / 2) + (face.Value % 2 == 0 ? 1 : Side) == cell;

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static FaceIndex East(int x, int z) => new(Cell(x, z).Value * 2);

    private static FaceIndex South(int x, int z) => new((Cell(x, z).Value * 2) + 1);

    private static FaceIndex[] EastRow(int from, int z, int count) =>
        [.. Enumerable.Range(from, count).Select(x => East(x, z))];

    private static FaceIndex[] Sorted(params FaceIndex[] faces) => [.. faces.OrderBy(face => face.Value)];

    /// <summary>A grid and the CPU twin over it, fed with what the inputs of the water would send it.</summary>
    private sealed class Rig : IDisposable
    {
        private const int ElevationPerMetre = 10_000;
        private const int Substeps = 8;
        private readonly TerrainGrid _grid;
        private readonly WaterChannelEdits _channels = new(100);
        private readonly List<FaceIndex> _faces = [];
        private readonly List<CellIndex> _cells = [];

        public Rig(
            Func<int, int, double> ground, int width = Side, int height = Side,
            Func<int, int, double>? depth = null, int threads = 1)
        {
            Shape = new GridShape(width, height, 4);
            var surface = Enumerable.Range(0, Shape.CellCount)
                .Select(i => Shape.CellAt(new CellIndex(i)))
                .Select(cell => Units(ground(cell.X, cell.Z)))
                .ToArray();
            var zero = new byte[Shape.CellCount];
            _grid = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["substrate.earth"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = zero,
                BottomSubstrate = zero,
                BottomTop = surface.Select(_ => Units(5)).ToArray(),
                Occupancy = zero,
            });
            Water = new ChannelTestSolver(
                Shape, ground, depth, WaterTestValley.Parameters with { StepSeconds = 2 },
                new PartitionRunner(threads));
        }

        public GridShape Shape { get; }

        public ChannelTestSolver Water { get; }

        public long Drained { get; private set; }

        public CellIndex Cell(int x, int z) => Shape.IndexOf(new GridCell(x, z));

        public FaceIndex EastOf(int x, int z) => Shape.EastFace(Cell(x, z));

        public void Build(FaceIndex[] faces, FaceIndex? intake = null)
        {
            var rows = faces
                .OrderBy(face => face.Value)
                .Select(face => new FaceChannelRow(
                    face, 50, face == intake ? BedOfTheMouth(face) : 3_000, 2_000, 1_000, false, face == intake))
                .ToArray();
            Apply(TerrainEdit.ChannelPlacement(rows));
            _faces.AddRange(faces);
        }

        public void Remove(FaceIndex face)
        {
            Apply(TerrainEdit.ChannelRemoval(new[] { face }));
            _faces.Add(face);
        }

        public void RaiseObstacle(int x, int z, double metres)
        {
            if (metres > 0)
            {
                Apply(TerrainEdit.ObstacleRise(new[] { new CellThickness(Cell(x, z), Units(metres)) }));
                _cells.Add(Cell(x, z));
            }
        }

        public void Excavate(int x, int z, double toMetres)
        {
            var cell = Cell(x, z);
            var depth = _grid.Surface(cell).Units - Units(toMetres);
            Apply(TerrainEdit.Excavation(new[] { new CellThickness(cell, depth) }));
            _cells.Add(cell);
        }

        public void Fill(int x, int z, double toMetres)
        {
            var cell = Cell(x, z);
            var height = Units(toMetres) - _grid.Surface(cell).Units;
            Apply(TerrainEdit.Fill(new[] { new CellThickness(cell, height) }, 0, hasSoil: true));
            _cells.Add(cell);
        }

        /// <summary>The faces the first input of a map would open.</summary>
        public FaceIndex[] OpenFaces() =>
        [
            .. new WaterChannelEdits(100).Of(_grid, [], [], everyChannel: true)
                .Where(edit => edit.Channel!.Value.IsOpenEnd)
                .Select(edit => edit.Face),
        ];

        /// <returns>The input of the last of the steps.</returns>
        public WaterStepInput Run(int steps)
        {
            var input = new WaterStepInput();
            for (var i = 0; i < steps; i++)
            {
                input = NextInput(new WaterStepInput());
                Step(input);
            }

            return input;
        }

        /// <returns>The units that left by the outlets in the step.</returns>
        public long Run(WaterStepInput sources) => Step(NextInput(sources));

        public double SurfaceAt(int x, int z) =>
            (Water.DitchDepth(x, z) + (_grid.Effective(Cell(x, z)).Units / (double)ElevationPerMetre)) - 0.3;

        public long WaterWhere(Func<int, int, bool> where)
        {
            var state = Water.State;

            return Enumerable.Range(0, Shape.CellCount)
                .Where(i => where(i % Shape.WidthCells, i / Shape.WidthCells))
                .Sum(i => (long)state.WaterAt(new CellIndex(i)));
        }

        public void Dispose() => Water.Dispose();

        private static int Units(double metres) => (int)Math.Round(metres * ElevationPerMetre);

        // 0.3 m under the land, the higher of the two cells.
        private int BedOfTheMouth(FaceIndex face)
        {
            var (owner, neighbour) = (face.Value / 2, (face.Value / 2) + (face.Value % 2 == 0 ? 1 : Shape.WidthCells));
            var (first, second) = (
                _grid.Surface(new CellIndex(owner)).Units, _grid.Surface(new CellIndex(neighbour)).Units);

            return Math.Min(first, second) - (Math.Max(first, second) - 3_000);
        }

        private WaterStepInput NextInput(WaterStepInput sources)
        {
            var input = sources with
            {
                ElevationEdits = WaterElevationEdits.From(_grid, [.. _cells]),
                ChannelEdits = _channels.Of(_grid, [.. _faces.Distinct()], [.. _cells], everyChannel: false),
            };
            _faces.Clear();
            _cells.Clear();

            return input;
        }

        private long Step(WaterStepInput input)
        {
            var drained = Water.Step(Substeps, input).OutflowUnits;
            Drained += drained;

            return drained;
        }

        private void Apply(TerrainEdit edit)
        {
            var editor = new TerrainEditor(_grid);
            Assert.True(editor.CanApply(edit, out var reason), $"{reason}");
            Assert.Empty(editor.Apply(edit));
        }
    }
}
