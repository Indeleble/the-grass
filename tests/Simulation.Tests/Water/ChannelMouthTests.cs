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
/// The mouth of a ditch on the CPU twin (obras hidráulicas 037; CA-49 and CA-51): ground at 10 m and a trench
/// whose water is held, 1 m deep unless a case says otherwise, with a ditch whose beds are those of F1.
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

    // A ditch deeper than the hollow it takes from, as in a shallow river: the row of its mouth is positive.
    [Theory]
    [InlineData(50, 6_000)]
    [InlineData(100, 10_000)]
    public void ABedUnderTheHollow_TakesItsWaterWithoutSpilling(int widthCm, int depth)
    {
        var setting = MouthSetting.OfTheGame with { WidthCm = widthCm, HollowUnits = 5_000 };
        using var rig = MouthRig.FromTheTrench(depth, trenchWater: 0.05, setting);

        rig.Run(30);

        output.WriteLine(rig.Measures);
        Assert.True(rig.MouthRow > 0);
        Assert.True(rig.DitchWater > 0);
        Assert.Equal(0, rig.MostOutside);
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

    // OH12 with a real mouth (obras hidráulicas 037 and 051): the game plans a step of 60 s with the summary of 8
    // steps back. With faces of 2 m the water spills because the planner leaves out the speed at which it comes in.
    // With shorter faces, of a stair at 45 degrees (1.41 m) or of the shortest length (1 m), the new ditch counts
    // from the step that puts it, with the depth it can reach, until the summary knows it.
    [Theory]
    [InlineData(50, 5_000, 0.55, 200)]
    [InlineData(50, 5_000, 1.0, 200)]
    [InlineData(50, 5_000, 1.0, 141)]
    [InlineData(100, 9_500, 0.1, 200)]
    [InlineData(100, 9_000, 1.0, 200)]
    public void ADryDitchFilledFromItsMouth_IsMeasured(int widthCm, int depth, double trenchWater, int faceCm)
    {
        var setting = MouthSetting.OfTheGame with { WidthCm = widthCm, FaceCm = faceCm };
        using var rig = MouthRig.FromTheTrench(depth, trenchWater, setting);

        rig.Run(30);

        output.WriteLine(rig.Measures);
        Assert.True(rig.DitchWater > 0);
        rig.AssertBalance();
    }

    [Theory]
    [InlineData(100, 9_000, 100, 300)]
    [InlineData(100, 9_000, 141, 400)]
    [InlineData(50, 5_000, 100, 60)]
    public void ADitchOfShortFacesJustOpened_HardlySpills(int widthCm, int depth, int faceCm, int litres)
    {
        var setting = MouthSetting.OfTheGame with { WidthCm = widthCm, FaceCm = faceCm };
        using var rig = MouthRig.FromTheTrench(depth, trenchWater: 1, setting);

        rig.Run(30);

        output.WriteLine(rig.Measures);
        Assert.True(rig.DitchWater > 0);
        Assert.InRange(rig.MostOutside / 10.0, 0, litres);
        rig.AssertBalance();
    }

    // The mouth opened on its own, or with the faces next to it, once the summary has long brought the rest dry. With a
    // trench shallower than the ditch the row of the mouth is above 0.
    [Theory]
    [InlineData(100, 9_000, 100, 10_000, 1, 300)]
    [InlineData(100, 9_000, 100, 10_000, 2, 300)]
    [InlineData(100, 9_000, 141, 10_000, 1, 400)]
    [InlineData(50, 5_000, 100, 10_000, 1, 60)]
    [InlineData(100, 9_000, 100, 8_000, 1, 300)]
    public void ADryDitchWhoseMouthIsOpenedLast_HardlySpills(
        int widthCm, int depth, int faceCm, int hollow, int facesLeft, int litres)
    {
        var setting = MouthSetting.OfTheGame with { WidthCm = widthCm, FaceCm = faceCm, HollowUnits = hollow };
        using var rig = MouthRig.FromTheTrench(depth, hollow / 10_000.0, setting);
        var last = rig.LeaveOut(facesLeft);
        rig.Run(setting.DelaySteps + 4);
        Assert.Equal(0, rig.DitchWater);

        rig.Build(last);
        rig.Run(30);

        output.WriteLine(rig.Measures);
        Assert.Equal(hollow < depth, rig.MouthRow > 0);
        Assert.True(rig.DitchWater > 0);
        Assert.InRange(rig.MostOutside / 10.0, 0, litres);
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

/// <summary>The sizes and the clock of a <see cref="MouthRig"/>.</summary>
internal sealed record MouthSetting
{
    /// <summary>Steps of 60 s planned with the summary of 8 steps back.</summary>
    public static MouthSetting OfTheGame { get; } = new() { StepSeconds = 60, DelaySteps = 8 };

    public int WidthCm { get; init; } = 50;

    /// <summary>The length of every face: 141 cm is a stair at 45 degrees.</summary>
    public int FaceCm { get; init; } = 200;

    /// <summary>How far the bed of the trench is below the land, in units of elevation.</summary>
    public int HollowUnits { get; init; } = 10_000;

    public int StepSeconds { get; init; } = 2;

    public int DelaySteps { get; init; } = 1;
}

/// <summary>A straight ditch of 50 faces and a trench of one cell at one of its ends, its water held.</summary>
internal sealed class MouthRig : IDisposable
{
    private const int Faces = 50;
    private const int Row = 8;
    private const int Land = 100_000;
    private static readonly GridShape Shape = new(64, 16, 16);

    private readonly CellIndex _trench;
    private readonly bool _takesFromTheTrench;
    private readonly MouthSetting _setting;
    private readonly int _trenchBed;

    // The game's own cycle of steps, so that the substeps are those it would plan.
    private readonly PlannedByTheGame _planner;
    private readonly WaterSimulation _water;
    private List<ChannelEdit> _pending;

    // From the head of the trace to its end, the trench among them.
    private readonly CellIndex[] _trace;
    private readonly int _held;
    private readonly int _inflow;
    private readonly FaceIndex _mouth;
    private long _added;
    private long _step = 1;

    private MouthRig(
        bool fromTheTrench, int depth, double trenchWater, double inflow, MouthSetting setting,
        IPartitionRunner? runner)
    {
        (_setting, _trenchBed) = (setting, Land - setting.HollowUnits);
        var trenchColumn = fromTheTrench ? 1 : Faces + 1;
        Solver = new ChannelTestSolver(
            Shape,
            (x, z) => x == trenchColumn && z == Row ? _trenchBed / 10_000.0 : Land / 10_000.0,
            parameters: WaterTestValley.Parameters with { StepSeconds = setting.StepSeconds },
            runner: runner);
        _trace = [.. Enumerable.Range(1, Faces + 1).Select(x => Shape.IndexOf(new GridCell(x, Row)))];
        _trench = fromTheTrench ? _trace[0] : _trace[^1];
        _held = (int)Math.Round(trenchWater * ChannelTestSolver.UnitsPerMetre);
        _inflow = (int)Math.Round(inflow / 1000 * setting.StepSeconds * WaterKernelCoefficients.UnitsPerCubicMetre);
        _mouth = Solver.East(fromTheTrench ? 1 : Faces, Row);
        _takesFromTheTrench = fromTheTrench;

        // The ditch goes in with the next step, after as many steps without it as the delay, or on its own and dry at
        // once: the depth before a substep is read in the ditch. Then the first input brings it again, as after a load.
        _pending = Edits(depth);
        MouthRow = _pending.Single(edit => edit.Face == _mouth).Channel!.Value.BedUnits;
        Hold();
        var ditch = _pending;
        var summaries = new List<WaterChunkSummary>();
        if (setting.DelaySteps == 1)
        {
            Solver.Solver.BeginStep(0, ChannelTestSolver.Edits(ditch), 1);
            Solver.Solver.Advance(1);
            summaries.Add(Solver.Solver.WaitSummary(0));
            Hold();
        }
        else
        {
            for (; summaries.Count < setting.DelaySteps; _step++)
            {
                Hold();
                Solver.Solver.BeginStep(_step, new WaterStepInput(), Solver.Parameters.MinSubsteps);
                Solver.Solver.Advance(Solver.Parameters.MinSubsteps);
                summaries.Add(Solver.Solver.WaitSummary(_step));
                Outflow += summaries[^1].OutflowUnits;
            }
        }

        _planner = new PlannedByTheGame(Solver.Solver, () => FixedSubsteps);
        _water = new WaterSimulation(
            _planner, Solver.Parameters, new WaterSnapshot(_step, Solver.Solver.ExportState(), summaries));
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
        int depth, double trenchWater, MouthSetting? setting = null, IPartitionRunner? runner = null) =>
        new(true, depth, trenchWater, 0, setting ?? new MouthSetting(), runner);

    /// <summary>A flat ditch 0.3 m deep fed at its closed head that ends at the trench.</summary>
    public static MouthRig IntoTheTrench(
        double trenchWater, double inflowLitresPerSecond, IPartitionRunner? runner = null) =>
        new(false, 3_000, trenchWater, inflowLitresPerSecond, new MouthSetting(), runner);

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

    /// <summary>The bed of the mouth below the lower of its cells, in units of elevation.</summary>
    public int MouthRow { get; }

    /// <summary>What the run has measured, for the output of a test.</summary>
    public string Measures => string.Create(
        CultureInfo.InvariantCulture,
        $"{_setting.WidthCm} cm, mouth row {MouthRow}, faces of {_setting.FaceCm} cm: Courant {WorstCourant:0.00}, "
        + $"out of the ditch {MostOutside / 10.0:0.#} L, ditch {DitchWater / 10_000.0:0.##} m3, N <= {MostSubsteps}");

    /// <summary>The flow of the channel of the mouth, in m²/s.</summary>
    public double MouthFlow => Solver.State.ChannelFlowAt(_mouth);

    /// <summary>The free surface of every cell of the trace, in metres, from its head.</summary>
    public double[] Surfaces()
    {
        var state = Solver.State;

        return [.. _trace.Select(cell =>
        {
            Assert.True(Solver.Solver.Ditches.TryGet(cell, out var ditch));
            var bed = (cell == _trench ? _trenchBed : Land) * WaterKernelCoefficients.UnitsPerElevationUnit;

            return DitchLevel.Surface(bed, state.WaterAt(cell), ditch) * WaterKernelCoefficients.UnitDepthMetres;
        })];
    }

    /// <summary>Takes the first faces from the mouth out of the ditch about to be built, and returns them.</summary>
    public ChannelEdit[] LeaveOut(int faces)
    {
        ChannelEdit[] left = [.. _pending.Take(faces)];
        _pending = [.. _pending.Skip(faces)];

        return left;
    }

    /// <summary>These faces go in with the next step.</summary>
    public void Build(ChannelEdit[] faces) => _pending = [.. faces];

    public void RunHour() => Run(3_600 / _setting.StepSeconds);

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
        var halfHour = 1_800 / _setting.StepSeconds;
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
        var lengthMm = _setting.FaceCm * 10;
        var chain = new ChannelChain(
            [.. Enumerable.Range(1, Faces).Select(x => new ResolvedFace(Solver.East(x, Row), (ushort)lengthMm))],
            Faces * lengthMm,
            ChannelFault.None);
        var type = new DitchType
        {
            MinWidthCm = 20,
            MaxWidthCm = 100,
            MinDepthUnits = 2_000,
            MaxChosenDepthUnits = 10_000,
            MinIntakeDepthUnits = 500,
            WidthCm = _setting.WidthCm,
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
                face.Face,
                new ChannelFace((ushort)_setting.WidthCm, beds.BedUnits[i], (ushort)_setting.FaceCm, 1_000, false)))];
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
        _pending = [];
        _water.BeginStep(input);
        var substeps = _planner.Substeps;
        MostSubsteps = Math.Max(MostSubsteps, substeps);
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
            Watch(depths, (double)_setting.StepSeconds / substeps);
        }

        var summary = Solver.Solver.WaitSummary(_step);
        _planner.Hand(summary);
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

            var bed = (_trace[k] == _trench ? _trenchBed : Land) * WaterKernelCoefficients.UnitsPerElevationUnit;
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
                var courant = (speed + Math.Sqrt(9.81 * depths[k])) * seconds / (_setting.FaceCm / 100.0);
                WorstCourant = Math.Max(WorstCourant, courant);
            }
        }
    }
}

/// <summary>
/// The twin under a <see cref="WaterSimulation"/>, for a rig that runs the substeps one by one: it keeps the number
/// planned and hands the simulation the summary the rig has taken.
/// </summary>
internal sealed class PlannedByTheGame(CpuWaterSolver inner, Func<int> fixedSubsteps) : IWaterSolver
{
    private WaterChunkSummary? _summary;

    public int Substeps { get; private set; }

    // The rig's solver already holds the state the simulation starts from.
    public void Load(WaterState state)
    {
    }

    public void BeginStep(long worldStep, WaterStepInput input, int substeps)
    {
        Substeps = fixedSubsteps() > 0 ? fixedSubsteps() : substeps;
        inner.BeginStep(worldStep, input, Substeps);
    }

    public void Hand(WaterChunkSummary summary) => _summary = summary;

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
    {
        (summary, _summary) = (_summary!, null);

        return summary is not null;
    }

    public WaterChunkSummary WaitSummary(long worldStep) =>
        TryTakeSummary(worldStep, out var summary) ? summary : throw new InvalidOperationException("No summary yet.");

    public int Advance(int maxSubsteps) => inner.Advance(maxSubsteps);

    public void RequestSheet(long worldStep) => inner.RequestSheet(worldStep);

    public bool TryTakeSheet(out WaterSheet sheet) => inner.TryTakeSheet(out sheet);

    public WaterSheet WaitSheet(long worldStep) => inner.WaitSheet(worldStep);

    public WaterState ExportState() => inner.ExportState();

    public void Dispose()
    {
    }
}
