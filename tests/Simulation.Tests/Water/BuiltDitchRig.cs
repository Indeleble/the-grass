using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>One traced ditch of a <see cref="BuiltMap"/>: straight stretches between the centres of these cells.
/// </summary>
internal sealed record Trace(GridCell[] Through)
{
    public int WidthCm { get; init; } = 50;

    public double Depth { get; init; } = 0.3;

    public double Slope { get; init; }

    public bool OpensAtStart { get; init; }

    public bool OpensAtEnd { get; init; }

    /// <summary>The points of its stroke in mm, instead of the centres of <see cref="Through"/>.</summary>
    public Mm2[]? Points { get; init; }
}

/// <summary>The terrain of a <see cref="BuiltDitchRig"/> and what is built on it.</summary>
internal sealed record BuiltMap
{
    public int Width { get; init; } = 80;

    public int Height { get; init; } = 16;

    /// <summary>Metres of the ground of each cell, before anything is dug.</summary>
    public Func<int, int, double> Ground { get; init; } = (_, _) => 10;

    /// <summary>Cells dug down to <see cref="TrenchBed"/>, as earthworks do.</summary>
    public GridCell[] Trench { get; init; } = [];

    public double TrenchBed { get; init; } = 9;

    /// <summary>Cells of the trench filled back up to these metres.</summary>
    public (GridCell Cell, double To)[] Filled { get; init; } = [];

    /// <summary>All of one <c>ditches.build</c> order.</summary>
    public required Trace[] Traces { get; init; }

    /// <summary>Metres of water each cell starts with.</summary>
    public Func<int, int, double>? Water { get; init; }
}

/// <summary>
/// Ditches built by the order of the game over a terrain with its trenches, and the CPU twin that runs them with the
/// substeps the game would plan (obras hidráulicas 031 and 032).
/// </summary>
internal sealed class BuiltDitchRig : IDisposable
{
    public const int StepSeconds = 2;

    private const int ElevationPerMetre = 10_000;
    private const int CellMm = GridResolve.CellSizeMm;
    private const int ChunkSide = 16;

    // The shortest face for the water, as data/ has it.
    private const int MinFaceCm = 100;

    private readonly TerrainGrid _grid;
    private readonly PlannedByTheGame _planner;
    private readonly WaterSimulation _water;
    private readonly Dictionary<FaceIndex, int> _widths;
    private readonly SortedDictionary<int, double> _held = [];
    private IReadOnlyList<ChannelEdit> _pending;
    private long _added;
    private long _step = 1;

    public BuiltDitchRig(BuiltMap map, int threads = 1)
    {
        Shape = new GridShape(map.Width, map.Height, ChunkSide);
        _grid = Terrain(Shape, map);
        var faces = Order(_grid, map.Traces);
        var edits = new WaterChannelEdits(MinFaceCm).Of(_grid, faces, [], everyChannel: true);
        _widths = edits.Where(edit => edit.Channel is not null)
            .ToDictionary(edit => edit.Face, edit => (int)edit.Channel!.Value.WidthCm);
        Solver = new ChannelTestSolver(
            Shape,
            (x, z) => _grid.Effective(Cell(x, z)).Units / (double)ElevationPerMetre,
            map.Water,
            WaterTestValley.Parameters with { StepSeconds = StepSeconds },
            new PartitionRunner(threads));
        _added = Solver.InitialTotal;

        // The ditches go in with a first step, so that the simulation starts with a summary that knows them. The first
        // input brings them again, as after a load: the planner only counts the faces that the inputs have brought.
        _pending = ChannelTestSolver.Edits(edits).ChannelEdits;
        Solver.Solver.BeginStep(0, ChannelTestSolver.Edits(edits), 1);
        Solver.Solver.Advance(1);
        var summary = Solver.Solver.WaitSummary(0);
        _planner = new PlannedByTheGame(Solver.Solver, () => FixedSubsteps);
        _water = new WaterSimulation(
            _planner, Solver.Parameters, new WaterSnapshot(_step, Solver.Solver.ExportState(), [summary]));
    }

    public GridShape Shape { get; }

    public ChannelTestSolver Solver { get; }

    /// <summary>m³/s put into each cell, substep by substep.</summary>
    public Dictionary<GridCell, double> Inflows { get; } = [];

    /// <summary>Cells emptied at every substep: the free outlets.</summary>
    public HashSet<GridCell> Outlets { get; } = [];

    public long Outflow { get; private set; }

    /// <summary>Instead of those of the planner; 0 for the planner.</summary>
    public int FixedSubsteps { get; set; }

    public int Substeps => _planner.Substeps;

    /// <summary>Metres of simulated time.</summary>
    public double Seconds => (_step - 1) * StepSeconds;

    public CellIndex Cell(int x, int z) => Shape.IndexOf(new GridCell(x, z));

    /// <summary>Keeps the free surface of these cells at a height from now on: an exit of a trench, or a source.
    /// </summary>
    public void Hold(IEnumerable<GridCell> cells, double surfaceMetres)
    {
        foreach (var cell in cells)
        {
            _held[Shape.IndexOf(cell).Value] = surfaceMetres;
        }

        ApplyHeld();
    }

    public void Release() => _held.Clear();

    /// <summary>The free surface of a cell, in metres.</summary>
    public double Surface(GridCell cell)
    {
        var index = Shape.IndexOf(cell);
        var bed = _grid.Effective(index).Units * WaterKernelCoefficients.UnitsPerElevationUnit;
        var water = Solver.Solver.Current.WaterAt(index);
        var surface = Solver.Solver.Ditches.TryGet(index, out var ditch)
            ? DitchLevel.Surface(bed, water, ditch)
            : DitchLevel.Surface(bed, water);

        return surface * WaterKernelCoefficients.UnitDepthMetres;
    }

    /// <summary>Metres of water over the floor of the ditch of a cell.</summary>
    public double Depth(GridCell cell)
    {
        Assert.True(Solver.Solver.Ditches.TryGet(Shape.IndexOf(cell), out var ditch));

        return Surface(cell) - (ditch.Floor * WaterKernelCoefficients.UnitDepthMetres);
    }

    /// <summary>The bed of the canal of a face, in metres.</summary>
    public double BedOf(FaceIndex face)
    {
        Assert.True(_grid.TryGetChannel(face, out var row));
        var ground = _grid.Effective(GridShape.CellOwning(face)).Units;
        var other = (face.Value / 2) + (face.Value % 2 == 0 ? 1 : Shape.WidthCells);
        ground = Math.Min(ground, _grid.Effective(new CellIndex(other)).Units);

        return (ground - row.BedUnits) / (double)ElevationPerMetre;
    }

    /// <summary>m³/s along the canal of a face now, positive to the east or the south.</summary>
    public double Discharge(FaceIndex face) =>
        Solver.Solver.Current.ChannelFlowAt(face) * _widths[face] / 100.0;

    public FaceIndex East(int x, int z) => new(Cell(x, z).Value * 2);

    public FaceIndex South(int x, int z) => new((Cell(x, z).Value * 2) + 1);

    /// <summary>The surface in plan of the ditch of a cell, in cm².</summary>
    public long AreaOf(GridCell cell) =>
        Solver.Solver.Ditches.TryGet(Shape.IndexOf(cell), out var ditch) ? ditch.AreaCm2 : 0;

    public long WaterOf(IEnumerable<GridCell> cells) =>
        cells.Sum(cell => (long)Solver.Solver.Current.WaterAt(Shape.IndexOf(cell)));

    public long WaterOutside(IEnumerable<GridCell> cells)
    {
        var state = Solver.State;

        return Enumerable.Range(0, Shape.CellCount).Sum(i => (long)state.WaterAt(new CellIndex(i))) - WaterOf(cells);
    }

    public void Run(int steps, Action? afterEach = null)
    {
        for (var i = 0; i < steps; i++)
        {
            Step();
            afterEach?.Invoke();
        }
    }

    public void RunSeconds(double seconds, Action? afterEach = null) =>
        Run((int)(seconds / StepSeconds), afterEach);

    /// <summary>The mean of each of these discharges over the last ten minutes, once that of none of them changes
    /// 1 % in half an hour.</summary>
    public double[] RunToRegime(params Func<double>[] discharges)
    {
        const int halfHour = 1_800 / StepSeconds;
        const int lastTenMinutes = 600 / StepSeconds;
        var previous = Enumerable.Repeat(double.NaN, discharges.Length).ToArray();
        for (var half = 0; half < 12; half++)
        {
            var sums = new double[discharges.Length];
            var step = 0;
            Run(halfHour, () =>
            {
                if (++step <= halfHour - lastTenMinutes)
                {
                    return;
                }

                for (var i = 0; i < sums.Length; i++)
                {
                    sums[i] += discharges[i]();
                }
            });
            double[] means = [.. sums.Select(sum => sum / lastTenMinutes)];

            // A branch that takes nothing is in regime too: what has not moved 0.1 L/s has not moved.
            if (means.Zip(previous).All(pair =>
                Math.Abs(pair.First - pair.Second) <= Math.Max(0.000_1, 0.01 * Math.Abs(pair.First))))
            {
                return means;
            }

            previous = means;
        }

        throw new InvalidOperationException($"Not in regime after 6 h: {string.Join(", ", previous)} m3/s.");
    }

    /// <summary>What came in is what is stored or has left, to the unit, and no cell is below none.</summary>
    public void AssertBalance()
    {
        var state = Solver.State;
        var water = Enumerable.Range(0, Shape.CellCount).Select(i => state.WaterAt(new CellIndex(i))).ToArray();
        Assert.Equal(_added, water.Sum(units => (long)units) + Outflow);
        Assert.All(water, units => Assert.True(units >= 0, $"A cell has {units} units."));
    }

    public void Dispose() => Solver.Dispose();

    // What is held takes or gives what it must, and that is counted.
    private void ApplyHeld()
    {
        var current = Solver.Solver.Current;
        foreach (var (index, surface) in _held)
        {
            var cell = new CellIndex(index);
            var depth = surface - (_grid.Effective(cell).Units / (double)ElevationPerMetre);
            var units = (int)Math.Round(Math.Max(0, depth) * ChannelTestSolver.UnitsPerMetre);
            _added += units - current.WaterAt(cell);
            current.SetWater(cell, units);
        }
    }

    // One step, its inflows and held cells substep by substep.
    private void Step()
    {
        // A deposit of nothing keeps the chunks of what is fed or held awake.
        var fed = Inflows.Keys.Select(cell => Shape.IndexOf(cell).Value).Concat(_held.Keys).Distinct().Order();
        _water.BeginStep(new WaterStepInput
        {
            ChannelEdits = _pending,
            RiverInflows = [.. fed.Select(index => new WaterDeposit(new CellIndex(index), 0))],
            Outlets = [.. Outlets.Select(Shape.IndexOf).OrderBy(cell => cell.Value)],
        });
        _pending = [];
        var substeps = _planner.Substeps;
        for (var i = 0; i < substeps; i++)
        {
            foreach (var (cell, flow) in Inflows)
            {
                Feed(Shape.IndexOf(cell), flow, i, substeps);
            }

            ApplyHeld();
            Solver.Solver.Advance(1);
        }

        var summary = Solver.Solver.WaitSummary(_step);
        _planner.Hand(summary);
        Outflow += summary.OutflowUnits;
        _step++;
    }

    private void Feed(CellIndex cell, double flow, int substep, int substeps)
    {
        var perStep = (long)Math.Round(flow * StepSeconds * WaterKernelCoefficients.UnitsPerCubicMetre);
        var share = (perStep * (substep + 1) / substeps) - (perStep * substep / substeps);
        var current = Solver.Solver.Current;
        current.SetWater(cell, current.WaterAt(cell) + (int)share);
        _added += share;
    }

    private static TerrainGrid Terrain(GridShape shape, BuiltMap map)
    {
        var surface = Enumerable.Range(0, shape.CellCount)
            .Select(i => shape.CellAt(new CellIndex(i)))
            .Select(cell => Units(map.Ground(cell.X, cell.Z)))
            .ToArray();
        var zero = new byte[shape.CellCount];
        var grid = new TerrainGrid(new InitialTerrain
        {
            Shape = shape,
            SubstrateIds = ["substrate.earth"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = zero,
            BottomSubstrate = zero,
            BottomTop = surface.Select(_ => Units(5)).ToArray(),
            Occupancy = zero,
        });
        if (map.Trench.Length > 0)
        {
            Apply(grid, TerrainEdit.Excavation(map.Trench.Select(cell => new CellThickness(
                shape.IndexOf(cell), grid.Surface(shape.IndexOf(cell)).Units - Units(map.TrenchBed))).ToArray()));
        }

        foreach (var (cell, to) in map.Filled)
        {
            var index = shape.IndexOf(cell);
            Apply(grid, TerrainEdit.Fill(
                new[] { new CellThickness(index, Units(to) - grid.Surface(index).Units) }, 0, hasSoil: true));
        }

        return grid;
    }

    private static void Apply(TerrainGrid grid, TerrainEdit edit)
    {
        var editor = new TerrainEditor(grid);
        Assert.True(editor.CanApply(edit, out var reason), $"{reason}");
        editor.Apply(edit);
    }

    // The order `ditches.build` of the game, through its queue, and the faces it took.
    private static FaceIndex[] Order(TerrainGrid grid, Trace[] traces)
    {
        var table = new DitchTypes();
        var types = new CommandTypeRegistry();
        BuildDitches.Register(types);
        var queue = new CommandQueue(types, new EmitterTable([], []));
        var faces = new DitchFaceUse(grid, _ => false, new WorkOrders(), _ => false);
        queue.RegisterHandler(new BuildDitchHandler(
            new Ditches(table, grid), table, grid, new TerrainEditor(grid), faces));
        var orders = traces.Select(trace => OrderOf(grid.Shape, trace)).ToArray();

        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), 1);
        queue.Enqueue(ticket, BuildDitches.CommandOf(orders));
        queue.ApplyPending(1);

        Assert.True(queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.True(outcome.Applied, $"{outcome.Reason}");

        return [.. orders.SelectMany(order => order.Faces)];
    }

    private static DitchTraceOrder OrderOf(GridShape shape, Trace trace)
    {
        var centres = trace.Through.Select(
            cell => new Mm2((cell.X * CellMm) + (CellMm / 2), (cell.Z * CellMm) + (CellMm / 2)));
        var points = (trace.Points ?? [.. centres]).Select(point => new StrokePoint(point)).ToArray();
        var stroke = new Stroke(points, new Primitive[points.Length - 1]);
        var chain = ChannelResolve.ResolveChannel(stroke, shape.WidthCells, shape.HeightCells, new Bare());

        return BuildDitches.TraceOf(
            stroke, 0,
            new DitchProfile(trace.WidthCm, Units(trace.Depth), trace.OpensAtStart, trace.OpensAtEnd),
            new Ratio((long)Math.Round(trace.Slope * 100_000), 100_000), [],
            [.. chain.Faces.Select(face => face.Face)]);
    }

    private static int Units(double metres) => (int)Math.Round(metres * ElevationPerMetre);

    private sealed class Bare : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }

    // The earth ditch of data/, whose width and depth each order chooses.
    private sealed class DitchTypes : IContentTable<DitchType>
    {
        public int Count => 1;

        public bool Contains(int id) => id == 0;

        public int IdOf(string textId) => 0;

        public string TextIdOf(int id) => "earth";

        public string OriginOf(int id) => "base";

        public DitchType Get(int id) => new()
        {
            MinWidthCm = 20,
            MaxWidthCm = 100,
            MinDepthUnits = 2_000,
            MaxChosenDepthUnits = 10_000,
            MinIntakeDepthUnits = 500,
            WidthCm = 50,
            DepthUnits = 5_000,
            MaxDepthUnits = 15_000,
            DefaultSlope = new Ratio(0, 1),
            MinCurveRadiusMm = 2_000,
        };
    }
}
