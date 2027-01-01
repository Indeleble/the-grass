using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <param name="Slope">Fall per metre along the trace.</param>
/// <param name="Degrees">0, along the grid, or 45, a staircase of faces.</param>
/// <param name="FlowPercent">Of the full section.</param>
/// <param name="Gush">The inflow of a step enters whole at its start, not shared among its substeps.</param>
/// <param name="LeastSubsteps">Those of a step that other water of the map asks for.</param>
internal sealed record NarrowCase(
    double Width, double Depth, double Slope, int Degrees, int FlowPercent, int StepSeconds = 2,
    int SubstepFactor = 1, bool UpToArrival = false, bool Gush = false, int LeastSubsteps = 0)
{
    public override string ToString() =>
        $"{Width}x{Depth} S={Slope} {Degrees}deg {FlowPercent}% dt={StepSeconds}s{(Gush ? " gush" : "")}";
}

/// <summary>What a run gives; the arrays are those of the faces at 50, 100 and 150 m.</summary>
internal sealed class NarrowMeasure
{
    public required NarrowCase Case { get; init; }
    public required double Inflow { get; init; }
    public required double[] Discharge { get; init; }
    public required double[] Level { get; init; }
    public required double[] Swing { get; init; }
    public required double[] Curve { get; init; }
    public required double ArrivalMinute { get; init; }
    public required double Hours { get; init; }
    public required bool Settled { get; init; }
    public required double Courant { get; init; }

    /// <summary>Without the first seconds, when the water enters a dry ditch.</summary>
    public required double LaterCourant { get; init; }

    public required double CappedShare { get; init; }
    public required long Imbalance { get; init; }
    public required int LowestCell { get; init; }

    /// <summary>The most out of the cells of the ditch at the end of any step.</summary>
    public required double OutsideLitres { get; init; }

    public required int MostSubsteps { get; init; }

    public bool Trembles => Enumerable.Range(0, 3).Any(i => Swing[i] > Math.Max(0.002, 0.05 * Level[i]));

    public double WorstDischargeError => Discharge.Max(q => Math.Abs((q / Inflow) - 1));

    public double WorstLevelError =>
        Enumerable.Range(0, 3).Select(i => (Level[i] / Curve[i]) - 1).MaxBy(Math.Abs);

    public override string ToString() =>
        $"{Case} | Q {Inflow * 1000:0.###} L/s -> {Join(Discharge, 1000, "0.###")} | h mm {Join(Level, 1000, "0.#")}"
        + $" (curve {Join(Curve, 1000, "0.#")}, worst {WorstLevelError:+0%;-0%}) | swing mm {Join(Swing, 1000, "0.##")}"
        + $" | arrival {ArrivalMinute:0.#} min | {Hours:0.#} h{(Settled ? "" : " NOT SETTLED")}"
        + $" | Courant {Courant:0.00} (later {LaterCourant:0.00}) N<={MostSubsteps}"
        + $" | capped {CappedShare:0.0%} | outside {OutsideLitres:0.#} L"
        + $" | imbalance {Imbalance} min cell {LowestCell}";

    private static string Join(double[] values, double scale, string format) =>
        string.Join("/", values.Select(value => (value * scale).ToString(format, CultureInfo.CurrentCulture)));
}

/// <summary>
/// A ditch of 200 m, dry at first, fed at its head every substep, as an intake would, and with a free outlet at its
/// end, on ground that only falls along the trace, with the substeps of the planner (obras hidráulicas 034).
/// </summary>
internal sealed class ChannelNarrowDitch : IDisposable
{
    public const double LengthMetres = 200;

    private const double Base = 100;
    private const double UnitCubicMetres = 1 / WaterKernelCoefficients.UnitsPerCubicMetre;
    private const int ChunkSide = 16;

    // The window of the story: the last 300 steps of 2 s, or the same time with longer ones.
    private const int WindowSeconds = 600;

    // While the head fills from dry, the planner still counts on the depth of the step before.
    private const int FirstSeconds = 10;

    private static readonly double[] Probes = [50, 100, 150];

    private static readonly ConcurrentDictionary<NarrowCase, Lazy<NarrowMeasure>> Measures = new();

    private readonly NarrowCase _case;
    private readonly int _faceCm;
    private readonly FaceIndex[] _faces;
    private readonly CellIndex[] _cells;
    private readonly long[] _floors;
    private readonly long[] _beds;
    private readonly CellIndex[] _outside;

    public ChannelNarrowDitch(NarrowCase ditch, IPartitionRunner? runner = null)
    {
        _case = ditch;
        var diagonal = ditch.Degrees == 45;
        _faceCm = diagonal ? 141 : 200;
        var count = (int)Math.Ceiling(LengthMetres * 100 / _faceCm);
        var side = Chunked((diagonal ? (count + 1) / 2 : count) + 3);
        var shape = new GridShape(side, diagonal ? side : ChunkSide, ChunkSide);
        var row = diagonal ? 1 : ChunkSide / 2;

        // Metres along the trace of a cell: the columns from the head, or the steps of the staircase.
        double Along(int x, int z) => diagonal ? (x - 1 + z - 1) * _faceCm / 100.0 : (x - 1) * _faceCm / 100.0;

        Solver = new ChannelTestSolver(
            shape,
            (x, z) => Base - (ditch.Slope * Along(x, z)),
            parameters: WaterTestValley.Parameters with { StepSeconds = ditch.StepSeconds },
            runner: runner);

        _faces = new FaceIndex[count];
        _cells = new CellIndex[count + 1];
        _floors = new long[count];
        var edits = Lay(shape, row);
        _beds = [.. WaterTestValley.Bed(shape, (x, z) => Base - (ditch.Slope * Along(x, z)))
            .Select(elevation => elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit)];
        _outside = [.. Enumerable.Range(0, shape.CellCount).Select(i => new CellIndex(i)).Except(_cells)];
        PutDry(edits);
    }

    // The ditch goes in on its own, in a step 0 without water: the depth before a substep is read in the ditch, and
    // without it in place the whole depth of the channel would count as water.
    private void PutDry(List<ChannelEdit> edits)
    {
        Solver.Solver.BeginStep(0, ChannelTestSolver.Edits(edits), 1);
        Solver.Solver.Advance(1);
        Solver.Solver.WaitSummary(0);
    }

    // Fills the cells and the faces of the trace from its head, and gives the edits that put the ditch there.
    private List<ChannelEdit> Lay(GridShape shape, int row)
    {
        var diagonal = _case.Degrees == 45;
        var edits = new List<ChannelEdit>();
        for (var k = 0; k <= _faces.Length; k++)
        {
            var (x, z) = diagonal ? (1 + ((k + 1) / 2), row + (k / 2)) : (1 + k, row);
            _cells[k] = shape.IndexOf(new GridCell(x, z));
            if (k == _faces.Length)
            {
                break;
            }

            _faces[k] = diagonal && k % 2 == 1 ? Solver.South(x, z) : Solver.East(x, z);
            var bed = Base - (_case.Slope * (k + 0.5) * _faceCm / 100.0) - _case.Depth;
            var edit = Solver.Channel(_faces[k], bed, (int)Math.Round(_case.Width * 100), _faceCm);
            edits.Add(edit);
            _floors[k] = (long)(Solver.FaceGround(_faces[k]) - edit.Channel!.Value.BedUnits)
                * WaterKernelCoefficients.UnitsPerElevationUnit;
        }

        return edits;
    }

    public ChannelTestSolver Solver { get; }

    public static NarrowMeasure Measure(NarrowCase ditch) => Measures.GetOrAdd(ditch, key => new(() =>
    {
        using var rig = new ChannelNarrowDitch(key);

        return rig.Run();
    })).Value;

    /// <summary>The full section: Manning with walls, or on flat ground the most that fits 200 m.</summary>
    public static double FullDischarge(double width, double depth, double slope) =>
        slope > 0
            ? ChannelNarrowBackwater.Discharge(width, depth, slope)
            : (width, depth) switch
            {
                (0.2, 0.2) => 0.0031,
                (0.2, 1) => 0.045,
                (0.5, 0.3) => 0.023,
                (0.5, 0.5) => 0.056,
                (1, 1) => 0.493,
                _ => throw new ArgumentOutOfRangeException(nameof(width)),
            };

    public int UnitsPerStep => (int)Math.Round(
        FullDischarge(_case.Width, _case.Depth, _case.Slope) * _case.FlowPercent / 100 * _case.StepSeconds
        * WaterKernelCoefficients.UnitsPerCubicMetre);

    // Without a gush the head is still named, so that its chunk is computed from the first substep.
    private WaterStepInput Input => new()
    {
        RiverInflows = [new WaterDeposit(_cells[0], _case.Gush ? UnitsPerStep : 0)],
        Outlets = [_cells[^1]],
    };

    /// <summary>The first step, into the dry ditch.</summary>
    public WaterChunkSummary Start() =>
        Step(1, Solver.Parameters.MinSubsteps, Input, () => Solver.Solver.Advance(1));

    /// <summary>The step after that of the summary.</summary>
    public WaterChunkSummary Next(WaterChunkSummary summary) =>
        Step(summary.Step + 1, Substeps(summary), Input, () => Solver.Solver.Advance(1));

    private int Substeps(WaterChunkSummary summary) => Math.Max(
        WaterSubstepPlanner.Plan(summary, Solver.Parameters, _faceCm) * _case.SubstepFactor, _case.LeastSubsteps);

    public void Dispose() => Solver.Dispose();

    private static int Chunked(int cells) => (cells + ChunkSide - 1) / ChunkSide * ChunkSide;

    /// <summary>
    /// Two hours with a slope; on flat ground until the discharge at 150 m changes under 1 % in 30 min, 12 h at
    /// most. A run for the arrival time stops there.
    /// </summary>
    private NarrowMeasure Run()
    {
        var stepsPerHour = 3600 / _case.StepSeconds;
        var halfHour = stepsPerHour / 2;
        var last = _case.Slope > 0 ? 2 * stepsPerHour : 12 * stepsPerHour;
        var inflow = UnitsPerStep * UnitCubicMetres / _case.StepSeconds;
        var probes = Probes.Select(at => (int)Math.Ceiling(at * 100 / _faceCm) - 1).ToArray();
        var window = WindowSeconds / _case.StepSeconds;
        var tail = new Tail(probes.Length, window);
        var at150 = new List<double>();
        var (outflow, lowestCell, outside) = (0L, 0, 0L);
        var arrival = double.NaN;
        var settled = _case.Slope > 0;

        // As Start, but watched: the dry ditch takes its worst Courant number here.
        var summary = Watch(1, Solver.Parameters.MinSubsteps, probes, tail, 0);
        var step = 1;
        outflow += summary.OutflowUnits;
        while (step < last)
        {
            var slot = step % window;
            step++;
            summary = Watch(step, Substeps(summary), probes, tail, slot);
            outflow += summary.OutflowUnits;
            outside = Math.Max(outside, _outside.Sum(cell => (long)Solver.Solver.Current.WaterAt(cell)));
            lowestCell = Math.Min(lowestCell, _cells.Min(cell => Solver.Solver.Current.WaterAt(cell)));
            if (double.IsNaN(arrival) && tail.Discharge[2][slot] >= inflow / 2)
            {
                arrival = step * _case.StepSeconds / 60.0;
                if (_case.UpToArrival)
                {
                    break;
                }
            }

            if (_case.Slope == 0 && step % halfHour == 0)
            {
                at150.Add(tail.Discharge[2].Average());
                settled = HasSettled(at150);
                if (settled)
                {
                    break;
                }
            }
        }

        var state = Solver.State;
        var all = Enumerable.Range(0, Solver.Shape.CellCount).Select(i => new CellIndex(i)).ToArray();
        var levels = probes.Select((_, p) => (tail.Lowest[p].Min() + tail.Highest[p].Max()) / 2).ToArray();

        return new NarrowMeasure
        {
            Case = _case,
            Inflow = inflow,
            Discharge = [.. tail.Discharge.Select(values => values.Average())],
            Level = levels,
            Swing = [.. probes.Select((_, p) => tail.Highest[p].Max() - tail.Lowest[p].Min())],
            Curve = [.. probes.Select(face => ChannelNarrowBackwater.Depth(
                _case.Width, _case.Slope, inflow, (_faces.Length - face - 0.5) * _faceCm / 100.0))],
            ArrivalMinute = arrival,
            Hours = (double)step / stepsPerHour,
            Settled = settled,
            Courant = tail.Courant,
            LaterCourant = tail.LaterCourant,
            CappedShare = tail.Capped.Sum() / (double)Math.Max(1, tail.Moving.Sum()),
            Imbalance = ((long)UnitsPerStep * step) - outflow - all.Sum(cell => (long)state.WaterAt(cell)),
            LowestCell = Math.Min(lowestCell, all.Min(state.WaterAt)),
            OutsideLitres = outside / 10.0,
            MostSubsteps = tail.MostSubsteps,
        };
    }

    private static bool HasSettled(List<double> at150) =>
        at150.Count > 1 && at150[^1] > 0 && Math.Abs(at150[^1] - at150[^2]) < 0.01 * at150[^1];

    // One step, taken substep by substep: its inflow, whole at the start or shared among them, and what each does.
    private WaterChunkSummary Step(long step, int substeps, WaterStepInput input, Action advance)
    {
        Solver.Solver.BeginStep(step, input, substeps);
        for (var i = 0; i < substeps; i++)
        {
            if (!_case.Gush)
            {
                var share = ((long)UnitsPerStep * (i + 1) / substeps) - ((long)UnitsPerStep * i / substeps);
                var current = Solver.Solver.Current;
                current.SetWater(_cells[0], current.WaterAt(_cells[0]) + (int)share);
            }

            advance();
        }

        return Solver.Solver.WaitSummary(step);
    }

    // A step with the Courant number, the discharge and the swing of each substep.
    private WaterChunkSummary Watch(long step, int substeps, int[] probes, Tail tail, int slot)
    {
        tail.Open(slot, substeps);

        return Step(step, substeps, Input, () =>
        {
            var (worst, held, moving) = Advance((double)_case.StepSeconds / substeps);
            tail.Courant = Math.Max(tail.Courant, worst);
            if (step * _case.StepSeconds > FirstSeconds)
            {
                tail.LaterCourant = Math.Max(tail.LaterCourant, worst);
            }

            tail.Capped[slot] += held;
            tail.Moving[slot] += moving;
            for (var p = 0; p < probes.Length; p++)
            {
                var level = Level(probes[p]);
                tail.Lowest[p][slot] = Math.Min(tail.Lowest[p][slot], level);
                tail.Highest[p][slot] = Math.Max(tail.Highest[p][slot], level);
                tail.Discharge[p][slot] += Flow(probes[p]) / substeps;
            }
        });
    }

    // One substep: the worst Courant number of its faces, those held by the share of the donor and those moving.
    private (double Courant, int Capped, int Moving) Advance(double seconds)
    {
        var depths = new double[_faces.Length];
        var donors = new (int From, int To)[_faces.Length];
        var current = Solver.Solver.Current;
        for (var k = 0; k < _faces.Length; k++)
        {
            var (from, to) = (current.WaterAt(_cells[k]), current.WaterAt(_cells[k + 1]));
            donors[k] = (from, to);
            depths[k] = (Math.Max(Surface(k, from), Surface(k + 1, to)) - _floors[k])
                * WaterKernelCoefficients.UnitDepthMetres;
        }

        Solver.Solver.Advance(1);
        current = Solver.Solver.Current;
        var (worst, held, moving) = (0.0, 0, 0);
        for (var k = 0; k < _faces.Length; k++)
        {
            var flow = current.ChannelFlowAt(_faces[k]);
            if (flow == 0 || depths[k] <= 0.0001)
            {
                continue;
            }

            moving++;
            var speed = Math.Abs(flow) / depths[k];
            worst = Math.Max(worst, (speed + Math.Sqrt(9.81 * depths[k])) * seconds / (_faceCm / 100.0));
            // The share of the donor is for the channel and the sheet over the ground together.
            var discharge = (flow * _case.Width)
                + (current.FlowAt(_faces[k]) * (WaterKernelCoefficients.CellSideMetres - _case.Width));
            var share = flow > 0 ? ChannelShare(k, donors[k].From) : ChannelShare(k + 1, donors[k].To);
            var most = share * UnitCubicMetres / seconds;
            held += Math.Abs(discharge) >= most * (1 - 1e-9) ? 1 : 0;
        }

        return (worst, held, moving);
    }

    // The most that a face takes from its cell: its share of the water in the ditch and a quarter of that over it.
    private long ChannelShare(int k, int water)
    {
        Assert.True(Solver.Solver.Ditches.TryGet(_cells[k], out var ditch));
        var inTheDitch = Math.Min(water, DitchLevel.Capacity(_beds[_cells[k].Value], ditch));

        return (inTheDitch / ditch.Carriers) + ((water - inTheDitch) / WaterKernelCoefficients.DonorShare);
    }

    private long Surface(int k, int water) =>
        Solver.Solver.Ditches.TryGet(_cells[k], out var ditch)
            ? DitchLevel.Surface(_beds[_cells[k].Value], water, ditch)
            : _beds[_cells[k].Value] + water;

    /// <summary>Puts the same depth of water, in metres, in every cell of the ditch.</summary>
    public void Fill(double depth)
    {
        const double cellSideCm = WaterKernelCoefficients.CellSideMetres * 100;
        foreach (var cell in _cells)
        {
            Assert.True(Solver.Solver.Ditches.TryGet(cell, out var ditch));
            var units = depth / WaterKernelCoefficients.UnitDepthMetres * ditch.AreaCm2 / (cellSideCm * cellSideCm);
            Solver.Solver.Current.SetWater(cell, (int)Math.Round(units));
        }
    }

    /// <summary>The depth at a face: the mean of its two cells, each over the floor of its own ditch, in metres.
    /// </summary>
    public double Level(int face) => (Depth(face) + Depth(face + 1)) / 2;

    private double Depth(int k)
    {
        Assert.True(Solver.Solver.Ditches.TryGet(_cells[k], out var ditch));

        return (Surface(k, Solver.Solver.Current.WaterAt(_cells[k])) - ditch.Floor)
            * WaterKernelCoefficients.UnitDepthMetres;
    }

    // Along the channel and over the rest of the side of the cell, in m³/s.
    private double Flow(int face)
    {
        var current = Solver.Solver.Current;

        return (current.ChannelFlowAt(_faces[face]) * _case.Width)
            + (current.FlowAt(_faces[face]) * (WaterKernelCoefficients.CellSideMetres - _case.Width));
    }

    /// <summary>What is kept of the last steps of a run, and the worst of all of them.</summary>
    private sealed class Tail(int probes, int window)
    {
        public double[][] Discharge { get; } = Ring(probes, window);

        public double[][] Lowest { get; } = Ring(probes, window);

        public double[][] Highest { get; } = Ring(probes, window);

        public int[] Capped { get; } = new int[window];

        public int[] Moving { get; } = new int[window];

        public double Courant { get; set; }

        public double LaterCourant { get; set; }

        public int MostSubsteps { get; private set; }

        public void Open(int slot, int substeps)
        {
            MostSubsteps = Math.Max(MostSubsteps, substeps);
            (Capped[slot], Moving[slot]) = (0, 0);
            for (var p = 0; p < Lowest.Length; p++)
            {
                (Lowest[p][slot], Highest[p][slot], Discharge[p][slot]) = (double.MaxValue, double.MinValue, 0);
            }
        }

        private static double[][] Ring(int probes, int window) =>
            [.. Enumerable.Range(0, probes).Select(_ => new double[window])];
    }
}
