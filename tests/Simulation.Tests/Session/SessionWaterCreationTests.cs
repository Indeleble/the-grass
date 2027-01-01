using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What a new game takes of the water from its host (hydrology 029e, D91).</summary>
public sealed class SessionWaterCreationTests
{
    private const int ReadDelaySteps = 8;

    // CA-HID029e-1 (D91): the one entry of the host into the ports is the solver of the water.
    [Fact]
    public void ANewGame_WithTheWaterSolverOfItsHost_MountsThatOne()
    {
        WaterSolverFactory host = HostSolver;

        var ports = SessionCreation.PortsOf(Request() with { WaterSolver = host });

        Assert.Same(host, ports.WaterSolver);
    }

    [Fact]
    public void ANewGame_WithoutAWaterSolverOfItsHost_KeepsThatOfItsPorts()
    {
        var request = Request();

        var ports = SessionCreation.PortsOf(request);

        Assert.Same(request.Ports, ports);
    }

    // D104: a game is created with its river unless it is asked otherwise.
    [Fact]
    public void ANewGame_HasItsRiverByDefault()
    {
        var request = Request();

        Assert.True(request.River);
        Assert.Same(request.Ports, SessionCreation.PortsOf(request));
    }

    // D104: without its river, the solver gets every input of a step but the water of the river.
    [Fact]
    public void ANewGameWithoutItsRiver_GivesItsSolverEveryInputButTheRiver()
    {
        var seen = new SeenInputs();
        var request = Request() with { WaterSolver = seen.Make, River = false };
        using var solver = SessionCreation.PortsOf(request).WaterSolver(Shape, [], Parameters);
        var input = Input();

        solver.BeginStep(1, input, substeps: 1);

        var given = Assert.Single(seen.Inputs);
        Assert.Empty(given.RiverInflows);
        Assert.Equal(input.ElevationEdits, given.ElevationEdits);
        Assert.Equal(input.Withdrawals, given.Withdrawals);
        Assert.Equal(input.Transfers, given.Transfers);
        Assert.Equal(input.Deposits, given.Deposits);
        Assert.Equal(input.Rain, given.Rain);
        Assert.Equal(input.Outlets, given.Outlets);
    }

    // D104: without its river, the solver of the ports, the CPU twin unless the host gives another.
    [Fact]
    public void ANewGameWithoutItsRiver_KeepsTheSolverOfItsPortsUnderneath()
    {
        var seen = new SeenInputs();
        var request = Request() with { Ports = new SessionPorts { WaterSolver = seen.Make }, River = false };
        using var solver = SessionCreation.PortsOf(request).WaterSolver(Shape, [], Parameters);

        solver.BeginStep(1, Input(), substeps: 1);

        Assert.Empty(Assert.Single(seen.Inputs).RiverInflows);
    }

    // D104: the valley of a new game without its river stays dry, so a long run of it ends.
    [Trait("Category", "Slow")]
    [Fact]
    public void AnHourOfANewGameWithoutItsRiver_LeavesTheMapDry()
    {
        var request = new NewGameRequest(SessionFixture.Content, "valle-1", OfferedSizeM, ReadDelaySteps)
        {
            River = false,
        };
        var session = SessionCreation.Create(request).Session!;

        SessionFixture.Run(session, StepsPerHour);

        var summary = session.Water.Publication.Summary!;
        Assert.All(
            Enumerable.Range(0, summary.ChunkCount),
            chunk => Assert.Equal(0, summary.At(new TerrainChunk(chunk)).WetCells));
    }

    private const int StepsPerHour = 60;

    private static readonly int OfferedSizeM = MapTestData.Base.River.MapSizeM;

    private static readonly GridShape Shape = new(2, 2, 2);

    // Never read by the solvers of these tests: those of data/, so that the record is valid.
    private static readonly WaterSolverParameters Parameters = ParametersOfData();

    private static WaterSolverParameters ParametersOfData()
    {
        var core = SessionBase.TableOf<WaterCoreParameters>(SessionFixture.Content).Get(0);
        return new WaterSolverParameters
        {
            StepSeconds = 60,
            CflAlpha = core.CflAlpha,
            CflSurfaceFactor = core.CflSurfaceFactor,
            CflChannelFactor = core.CflChannelFactor,
            MinSubsteps = core.MinSubsteps,
            ActivationPeriodSubsteps = core.ActivationPeriodSubsteps,
            DiffusionTheta = core.DiffusionTheta,
            ManningRoughness = SessionBase.TableOf<HydrologyParameters>(SessionFixture.Content).Get(0)
                .Settlement.ManningN,
            MinFlowDepthMetres = core.MinFlowDepthMetres,
            MinChannelFaceLengthMetres = core.MinChannelFaceLengthMetres,
        };
    }

    private static WaterStepInput Input() => new()
    {
        ElevationEdits = [new BedElevationEdit(new CellIndex(0), new Elevation(3))],
        Withdrawals = [new WaterWithdrawal(new CellIndex(0), 1, 2, 3)],
        Transfers = [new WaterTransfer(new CellIndex(0), new CellIndex(1), 1, 2, 3)],
        Deposits = [new WaterDeposit(new CellIndex(1), 4)],
        Rain = [new RegionalRain(0, 5)],
        RiverInflows = [new WaterDeposit(new CellIndex(2), 6)],
        Outlets = [new CellIndex(3)],
    };

    private static NewGameRequest Request() => new(SessionFixture.Content, "valle-1", 0, ReadDelaySteps);

    private static IWaterSolver HostSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        throw new System.InvalidOperationException("never made here");

    /// <summary>A solver that only keeps the inputs of its steps.</summary>
    private sealed class SeenInputs : IWaterSolver
    {
        public List<WaterStepInput> Inputs { get; } = [];

        public WaterSolverFactory Make => (_, _, _) => this;

        public void Load(WaterState state)
        {
        }

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) => Inputs.Add(input);

        public int Advance(int maxSubsteps) => 0;

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            throw new System.NotSupportedException();

        public WaterChunkSummary WaitSummary(long worldStep) => throw new System.NotSupportedException();

        public void RequestSheet(long worldStep)
        {
        }

        public bool TryTakeSheet(out WaterSheet sheet) => throw new System.NotSupportedException();

        public WaterSheet WaitSheet(long worldStep) => throw new System.NotSupportedException();

        public WaterState ExportState() => throw new System.NotSupportedException();

        public void Dispose()
        {
        }
    }
}
