using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The mouth of a ditch on the CPU twin (obras hidráulicas 037; CA-49 and CA-51): ground at 10 m and a trench 1 m
/// deep whose water is held, with a ditch 0.5 m wide whose beds are those of F1.
/// </summary>
[Trait("Category", "Slow")]
public sealed class ChannelMouthTests(ITestOutputHelper output)
{
    private const double WaterTolerance = 0.005;

    // Flat ditches of 100 m that start at the trench and end free.
    [Theory]
    [InlineData(3_000)]
    [InlineData(5_000)]
    public void ABedAtOrAboveTheSource_TakesNothing(int depth)
    {
        using var rig = MouthRig.FromTheTrench(depth, trenchWater: 0.5);

        rig.RunHour();

        Assert.Equal(0, rig.DitchWater);
        Assert.Equal(0, rig.Outflow);
    }

    [Theory]
    [InlineData(5_100)]
    [InlineData(6_000)]
    public void ABedUnderTheSource_TakesWater(int depth)
    {
        using var rig = MouthRig.FromTheTrench(depth, trenchWater: 0.5);

        rig.RunHour();

        Assert.True(rig.DitchWater > 0);
        rig.AssertBalance();
    }

    // In the steady state, the discharge of the backwater curve with 10 cm at the mouth.
    [Fact]
    public void TenCentimetresAtTheMouth_GiveTheDischargeOfTheBackwaterCurve()
    {
        using var rig = MouthRig.FromTheTrench(6_000, trenchWater: 0.5);
        var expected = DischargeFor(depthAtTheMouth: 0.1, metres: 100);

        var measured = rig.RunToSteady();

        output.WriteLine($"measured {measured * 1000:0.###} L/s, curve {expected * 1000:0.###} L/s");
        Assert.InRange(measured, 0.9 * expected, 1.1 * expected);
        rig.AssertBalance();
    }

    // CA-51: the last bed of a ditch that ends at the trench is as the others, and below it the trench does not count.
    [Fact]
    public void WaterThatFallsIntoTheTrench_DoesNotFeelHowDeepItIs()
    {
        using var high = MouthRig.IntoTheTrench(trenchWater: 0.3, inflowLitresPerSecond: 10);
        using var low = MouthRig.IntoTheTrench(trenchWater: 0.1, inflowLitresPerSecond: 10);

        // The same substeps in both: the planner counts the depth of the trench, which is not what is compared here.
        high.FixedSubsteps = low.FixedSubsteps = 40;
        high.Run(900);
        low.Run(900);

        Assert.True(high.MouthFlow > 0);
        Assert.Equal(high.MouthFlow, low.MouthFlow);
        Assert.Equal(high.DitchCells, low.DitchCells);
        high.AssertBalance();
        low.AssertBalance();
    }

    // Case 22: the trench above the bed backs the water up, and it comes in by that end. Still water in a closed
    // ditch keeps sloshing by some millimetres for hours (measured: ±7 mm), so it is its mean that is level.
    [Fact]
    public void ATrenchAboveTheBed_FillsADryDitchFromItsEnd()
    {
        using var rig = MouthRig.IntoTheTrench(trenchWater: 0.8, inflowLitresPerSecond: 0);

        rig.Run(7_200);

        var surfaces = rig.Surfaces();
        output.WriteLine($"{surfaces.Min():0.####} to {surfaces.Max():0.####} m");
        Assert.InRange(surfaces.Average(), 9.8 - WaterTolerance, 9.8 + WaterTolerance);
        Assert.All(surfaces, surface => Assert.InRange(surface, 9.79, 9.81));
        rig.AssertBalance();
    }

    [Fact]
    public void WithBackwater_TheSurfaceNeverRisesDownstream()
    {
        using var rig = MouthRig.IntoTheTrench(trenchWater: 0.8, inflowLitresPerSecond: 10);

        rig.Run(3_600);

        var surfaces = rig.Surfaces();
        Assert.All(
            surfaces.Zip(surfaces.Skip(1)),
            pair => Assert.True(
                pair.Second - pair.First <= WaterTolerance, $"From {pair.First} up to {pair.Second} m."));
        rig.AssertBalance();
    }

    // OH12, measured with a real mouth (obras hidráulicas 037): the game plans a step of 60 s with the summary of 8
    // steps back, which knows the depth of the trench but not yet that of the new channel. The figures go to the
    // story: a start from dry is accepted as it is (ADR-0020, risks), so only the balance is judged here.
    [Theory]
    [InlineData(50, 5_000, 0.55)]
    [InlineData(50, 5_000, 1.0)]
    [InlineData(100, 9_500, 0.1)]
    [InlineData(100, 9_000, 1.0)]
    public void ADryDitchFilledFromItsMouth_IsMeasured(int widthCm, int depth, double trenchWater)
    {
        using var rig = MouthRig.FromTheTrench(depth, trenchWater, widthCm: widthCm, stepSeconds: 60, delaySteps: 8);

        rig.Run(30);

        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{widthCm} cm, depth {depth}, trench {trenchWater} m: Courant {rig.WorstCourant:0.00}, out of the ditch "
            + $"{rig.MostOutside / 10.0:0.#} L, ditch {rig.DitchWater / 10_000.0:0.##} m3, N <= {rig.MostSubsteps}"));
        Assert.True(rig.DitchWater > 0);
        rig.AssertBalance();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMouth_IsTheSameWithOneAndSixteenThreads(bool fromTheTrench)
    {
        MouthRig Rig(IPartitionRunner? runner) => fromTheTrench
            ? MouthRig.FromTheTrench(6_000, trenchWater: 0.5, runner: runner)
            : MouthRig.IntoTheTrench(trenchWater: 0.8, inflowLitresPerSecond: 10, runner: runner);
        using var one = Rig(null);
        using var sixteen = Rig(new PartitionRunner(16));

        one.Run(300);
        sixteen.Run(300);

        ChannelTestSolver.AssertSameState(one.Solver.State, sixteen.Solver.State);
    }

    // Bisection on the curve, whose depth grows with the discharge.
    private static double DischargeFor(double depthAtTheMouth, double metres)
    {
        var (low, high) = (0.0, 0.05);
        for (var i = 0; i < 50; i++)
        {
            var middle = 0.5 * (low + high);
            var depth = ChannelNarrowBackwater.Depth(0.5, 0, middle, metres);
            (low, high) = depth < depthAtTheMouth ? (middle, high) : (low, middle);
        }

        return high;
    }
}

/// <summary>A straight ditch of 50 faces of 2 m and a trench of one cell at one of its ends, its water held.</summary>
internal sealed class MouthRig : IDisposable
{
    private const int Faces = 50;
    private const int Row = 8;
    private const int Land = 100_000;
    private const int TrenchBed = 90_000;
    private static readonly GridShape Shape = new(64, 16, 16);

    private readonly CellIndex _trench;
    private readonly bool _takesFromTheTrench;
    private readonly int _widthCm;
    private readonly int _stepSeconds;

    // The summaries not yet used: a step plans with the oldest once there are as many as the delay.
    private readonly Queue<WaterChunkSummary> _summaries = new();
    private readonly int _delay;
    private List<ChannelEdit> _pending;

    // From the head of the trace to its end, the trench among them.
    private readonly CellIndex[] _trace;
    private readonly int _held;
    private readonly int _inflow;
    private readonly FaceIndex _mouth;
    private long _added;
    private long _step = 1;

    private MouthRig(
        bool fromTheTrench, int depth, double trenchWater, double inflow, IPartitionRunner? runner, int widthCm = 50,
        int stepSeconds = 2, int delaySteps = 1)
    {
        (_widthCm, _stepSeconds, _delay) = (widthCm, stepSeconds, delaySteps);
        var trenchColumn = fromTheTrench ? 1 : Faces + 1;
        Solver = new ChannelTestSolver(
            Shape,
            (x, z) => x == trenchColumn && z == Row ? TrenchBed / 10_000.0 : Land / 10_000.0,
            parameters: WaterTestValley.Parameters with { StepSeconds = stepSeconds },
            runner: runner);
        _trace = [.. Enumerable.Range(1, Faces + 1).Select(x => Shape.IndexOf(new GridCell(x, Row)))];
        _trench = fromTheTrench ? _trace[0] : _trace[^1];
        _held = (int)Math.Round(trenchWater * ChannelTestSolver.UnitsPerMetre);
        _inflow = (int)Math.Round(inflow / 1000 * stepSeconds * WaterKernelCoefficients.UnitsPerCubicMetre);
        _mouth = Solver.East(fromTheTrench ? 1 : Faces, Row);
        _takesFromTheTrench = fromTheTrench;

        // The ditch goes in with the next step, after as many steps without it as the delay, or on its own and dry at
        // once: the depth before a substep is read in the ditch.
        _pending = Edits(depth);
        Hold();
        if (delaySteps == 1)
        {
            Solver.Solver.BeginStep(0, ChannelTestSolver.Edits(_pending), 1);
            Solver.Solver.Advance(1);
            _pending = [];
            _summaries.Enqueue(Solver.Solver.WaitSummary(0));
            Hold();

            return;
        }

        var ditch = _pending;
        _pending = [];
        Run(delaySteps);
        _pending = ditch;
    }

    public double WorstCourant { get; private set; }

    public long MostOutside { get; private set; }

    public int MostSubsteps { get; private set; }

    public ChannelTestSolver Solver { get; }

    public long Outflow { get; private set; }

    /// <summary>Instead of those of the planner; 0 for the planner.</summary>
    public int FixedSubsteps { get; set; }

    /// <summary>A flat ditch that takes from the trench and ends free.</summary>
    public static MouthRig FromTheTrench(
        int depth, double trenchWater, IPartitionRunner? runner = null, int widthCm = 50, int stepSeconds = 2,
        int delaySteps = 1) =>
        new(true, depth, trenchWater, 0, runner, widthCm, stepSeconds, delaySteps);

    /// <summary>A flat ditch 0.3 m deep fed at its closed head that ends at the trench.</summary>
    public static MouthRig IntoTheTrench(
        double trenchWater, double inflowLitresPerSecond, IPartitionRunner? runner = null) =>
        new(false, 3_000, trenchWater, inflowLitresPerSecond, runner);

    /// <summary>The water of the cells of the ditch, the trench aside.</summary>
    public int[] DitchCells
    {
        get
        {
            var state = Solver.State;

            return [.. _trace.Where(cell => cell != _trench).Select(state.WaterAt)];
        }
    }

    public long DitchWater => DitchCells.Sum(units => (long)units);

    /// <summary>The flow of the channel of the mouth, in m²/s.</summary>
    public double MouthFlow => Solver.State.ChannelFlowAt(_mouth);

    /// <summary>The free surface of every cell of the trace, in metres, from its head.</summary>
    public double[] Surfaces()
    {
        var state = Solver.State;

        return [.. _trace.Select(cell =>
        {
            Assert.True(Solver.Solver.Ditches.TryGet(cell, out var ditch));
            var bed = (cell == _trench ? TrenchBed : Land) * WaterKernelCoefficients.UnitsPerElevationUnit;

            return DitchLevel.Surface(bed, state.WaterAt(cell), ditch) * WaterKernelCoefficients.UnitDepthMetres;
        })];
    }

    public void RunHour() => Run(3_600 / _stepSeconds);

    public void Run(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            Step();
        }
    }

    /// <summary>The discharge at the outlet, in m³/s, once it changes under 1 % in half an hour.</summary>
    public double RunToSteady()
    {
        var halfHour = 1_800 / _stepSeconds;
        var last = 0.0;
        for (var half = 0; half < 24; half++)
        {
            var before = Outflow;
            Run(halfHour);
            var discharge = (Outflow - before) / WaterKernelCoefficients.UnitsPerCubicMetre / 1_800;
            if (discharge > 0 && Math.Abs(discharge - last) < 0.01 * discharge)
            {
                return discharge;
            }

            last = discharge;
        }

        throw new InvalidOperationException(
            string.Create(CultureInfo.InvariantCulture, $"Not steady after 12 h: {last} m3/s."));
    }

    /// <summary>What came in, by the source and the trench, is what is stored or has left.</summary>
    public void AssertBalance()
    {
        var state = Solver.State;
        var stored = Enumerable.Range(0, Shape.CellCount).Sum(i => (long)state.WaterAt(new CellIndex(i)));
        Assert.Equal(_added, stored + Outflow);
        Assert.All(_trace, cell => Assert.True(state.WaterAt(cell) >= 0));
    }

    public void Dispose() => Solver.Dispose();

    // F1 over the trace: every face on the land, and the row of the mouth below the trench.
    private List<ChannelEdit> Edits(int depth)
    {
        var chain = new ChannelChain(
            [.. Enumerable.Range(1, Faces).Select(x => new ResolvedFace(Solver.East(x, Row), 2_000))],
            Faces * 2_000,
            ChannelFault.None);
        var type = new DitchType
        {
            WidthCm = _widthCm,
            DepthUnits = depth,
            MaxDepthUnits = 15_000,
            DefaultSlope = new Ratio(0, 1),
            MinCurveRadiusMm = 2_000,
        };
        Elevation[] grounds = [.. Enumerable.Repeat(new Elevation(Land), Faces)];
        Elevation[] references = [.. chain.Faces.Select(face => new Elevation(Solver.FaceGround(face.Face)))];
        var beds = DitchBed.Resolve(chain, grounds, references, type, type.DefaultSlope, []);

        return [.. chain.Faces.Select((face, i) =>
            new ChannelEdit(
                face.Face, new ChannelFace((ushort)_widthCm, beds.BedUnits[i], 200, 1_000, false)))];
    }

    // The trench keeps its water: what it gave or took is counted.
    private void Hold()
    {
        var current = Solver.Solver.Current;
        _added += _held - current.WaterAt(_trench);
        current.SetWater(_trench, _held);
    }

    // One step, its inflow and the held trench substep by substep.
    private void Step()
    {
        var input = new WaterStepInput
        {
            ChannelEdits = ChannelTestSolver.Edits(_pending).ChannelEdits,
            RiverInflows = [new WaterDeposit(_trace[0], 0)],
            Outlets = _takesFromTheTrench ? [_trace[^1]] : [],
        };
        var planned = _summaries.Count < _delay
            ? Solver.Parameters.MinSubsteps
            : WaterSubstepPlanner.Plan(_summaries.Dequeue(), Solver.Parameters, 200);
        var substeps = FixedSubsteps > 0 ? FixedSubsteps : planned;
        MostSubsteps = Math.Max(MostSubsteps, substeps);
        _pending = [];
        Solver.Solver.BeginStep(_step, input, substeps);
        for (var i = 0; i < substeps; i++)
        {
            var share = ((long)_inflow * (i + 1) / substeps) - ((long)_inflow * i / substeps);
            if (share > 0)
            {
                var current = Solver.Solver.Current;
                current.SetWater(_trace[0], current.WaterAt(_trace[0]) + (int)share);
                _added += share;
            }

            Hold();
            var depths = FaceDepths();
            Solver.Solver.Advance(1);
            Watch(depths, (double)_stepSeconds / substeps);
        }

        var summary = Solver.Solver.WaitSummary(_step);
        _summaries.Enqueue(summary);
        Outflow += summary.OutflowUnits;
        var state = Solver.State;
        MostOutside = Math.Max(MostOutside, Enumerable.Range(0, Shape.CellCount)
            .Select(i => new CellIndex(i)).Except(_trace).Sum(cell => (long)state.WaterAt(cell)));
        _step++;
    }

    // Metres of water over the bed of each face of the trace before a substep; 0 before the ditch is in.
    private double[] FaceDepths()
    {
        var current = Solver.Solver.Current;
        var floor = double.MaxValue;
        var surfaces = new double[_trace.Length];
        for (var k = 0; k < _trace.Length; k++)
        {
            if (!Solver.Solver.Ditches.TryGet(_trace[k], out var ditch))
            {
                return new double[Faces];
            }

            var bed = (_trace[k] == _trench ? TrenchBed : Land) * WaterKernelCoefficients.UnitsPerElevationUnit;
            surfaces[k] = DitchLevel.Surface(bed, current.WaterAt(_trace[k]), ditch);
            if (_trace[k] != _trench)
            {
                floor = Math.Min(floor, ditch.Floor);
            }
        }

        // The beds of these runs are flat.
        return [.. Enumerable.Range(0, Faces).Select(k =>
            Math.Max(0, Math.Max(surfaces[k], surfaces[k + 1]) - floor) * WaterKernelCoefficients.UnitDepthMetres)];
    }

    private void Watch(double[] depths, double seconds)
    {
        var current = Solver.Solver.Current;
        for (var k = 0; k < Faces; k++)
        {
            var flow = current.ChannelFlowAt(Solver.East(k + 1, Row));
            if (flow != 0 && depths[k] > 0.0001)
            {
                var speed = Math.Abs(flow) / depths[k];
                WorstCourant = Math.Max(WorstCourant, (speed + Math.Sqrt(9.81 * depths[k])) * seconds / 2);
            }
        }
    }
}
