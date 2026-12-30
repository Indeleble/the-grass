using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A ditch of 30 m from a cell of the river of the valley of seed 1 (CA-01, CA-02 and CA-24).
/// </summary>
[Trait("Category", "Slow")]
public sealed class SessionDitchesValleyTests(ITestOutputHelper output)
{
    private const int LengthMm = 30_000;

    [Fact]
    public void ADitchFromTheRiver_IsOnTheGridInTheNextStepAndSurvivesASave()
    {
        var valley = SessionValley.Generate(
            new ValleyRequest(
                SessionFixture.Content, "1", MapTestData.Base.River.MapSizeM, GameSession.ValidatePurposes()),
            progress: null,
            CancellationToken.None);
        var inputs = new List<WaterStepInput>();
        SessionRequest Request() => new(
            SessionFixture.Content, "1", [],
            new SessionPorts
            {
                WaterSolver = (shape, bed, parameters) =>
                new RecordingSolver(new SessionPorts().WaterSolver(shape, bed, parameters), inputs)
            },
            valley.Terrain, 8);
        var session = GameSession.Build(Request());
        // The first step of a game hands every canal to the water; only a later one proves that a new ditch reaches it.
        SessionFixture.Run(session, 1);
        var surface = SurfaceOf(session);
        var stroke = FromTheRiver(session, valley.Terrain.StaticWater.Channel);

        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, stroke));

        var ditches = SessionDitchesTests.DitchesOf(session);
        var id = Assert.Single(ditches.Ids.ToArray());
        var faces = ditches.FacesOf(id).Select(face => face.Face).ToArray();
        Assert.All(faces, face => Assert.True(session.Terrain.TryGetChannel(face, out _)));
        Assert.Equal(
            faces.Select(face => face.Value).Order(), inputs[^1].ChannelEdits.Select(edit => edit.Face.Value));
        Assert.Equal(surface, SurfaceOf(session));

        var loaded = SessionDitchesTests.Load(session, Request);

        Assert.True(loaded.Result.Status == LoadStatus.Loaded, $"{loaded.Result}");
        Assert.Equal(ditches.FacesOf(id), SessionDitchesTests.DitchesOf(loaded.Session!).FacesOf(id));
        Assert.Equal(session.World.ComputeHash().Total, loaded.Session!.World.ComputeHash().Total);
    }

    // Obras hidráulicas 009: nobody orders it, the water of the river runs into the ditch. The cap is generous: the
    // time it takes is only noted.
    [Fact]
    public void TheWaterOfTheRiver_ReachesTheEndOfTheDitchWithinTwoDays()
    {
        const int stepsPerDay = 1_440;
        const double arrivalMetres = 0.010;
        var valley = SessionValley.Generate(
            new ValleyRequest(
                SessionFixture.Content, "1", MapTestData.Base.River.MapSizeM, GameSession.ValidatePurposes()),
            progress: null,
            CancellationToken.None);
        CpuWaterSolver? twin = null;
        var session = GameSession.Build(new(
            SessionFixture.Content, "1", [],
            new SessionPorts
            {
                WaterSolver = (shape, bed, parameters) =>
                    twin = (CpuWaterSolver)new SessionPorts().WaterSolver(shape, bed, parameters),
            },
            valley.Terrain, 8));
        SessionFixture.Run(session, 1);
        var stroke = FromTheRiver(session, valley.Terrain.StaticWater.Channel);
        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, stroke));
        var ditches = SessionDitchesTests.DitchesOf(session);
        var faces = ditches.FacesOf(Assert.Single(ditches.Ids.ToArray()));
        var end = EndOf(session.Terrain.Shape, faces);

        var minutes = 0;
        var depth = DepthOf(twin!, session, end);
        while (depth < arrivalMetres && minutes < 2 * stepsPerDay)
        {
            SessionFixture.Run(session, 10);
            minutes += 10;
            depth = DepthOf(twin!, session, end);
        }

        output.WriteLine($"{depth:0.000} m at the end of the ditch after {minutes} steps.");
        Assert.True(depth >= arrivalMetres, $"{depth:0.000} m after {minutes} steps.");
    }

    // The cell of the last face that the one before it does not touch.
    private static CellIndex EndOf(GridShape shape, IReadOnlyList<ResolvedFace> faces)
    {
        var cells = new FaceChannels(shape);
        var (first, second) = cells.CellsOf(faces[^1].Face);
        var (beforeFirst, beforeSecond) = cells.CellsOf(faces[^2].Face);

        return first == beforeFirst || first == beforeSecond ? second : first;
    }

    private static double DepthOf(CpuWaterSolver twin, GameSession session, CellIndex cell)
    {
        if (!twin.Ditches.TryGet(cell, out var ditch))
        {
            return 0;
        }

        var bed = session.Terrain.Surface(cell).Units * WaterKernelCoefficients.UnitsPerElevationUnit;
        var surface = DitchLevel.Surface(bed, twin.ExportState().WaterAt(cell), ditch);

        return (surface - ditch.Floor) * WaterKernelCoefficients.UnitDepthMetres;
    }

    private static int[] SurfaceOf(GameSession session) =>
        [.. Enumerable.Range(0, session.Terrain.Shape.CellCount)
            .Select(cell => session.Terrain.Surface(new CellIndex(cell)).Units)];

    // The first river cell, in the order of the list, from which 30 m in a straight line can be dug: the ground is
    // asked with the same rule as the handler of the command.
    private static Stroke FromTheRiver(GameSession session, IReadOnlyList<CellIndex> river)
    {
        var shape = session.Terrain.Shape;
        var type = SessionBase.TableOf<DitchType>(SessionFixture.Content).Get(0);
        var faces = new FaceChannels(shape);
        const int cell = GridResolve.CellSizeMm;
        const int cells = LengthMm / cell;
        foreach (var start in river)
        {
            var (x, z) = (start.Value % shape.WidthCells, start.Value / shape.WidthCells);
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var (endX, endZ) = (x + (dx * cells), z + (dz * cells));
                if (endX < 0 || endZ < 0 || endX >= shape.WidthCells || endZ >= shape.HeightCells)
                {
                    continue;
                }

                // From centre to centre, so that each face it takes is between two cells of the line.
                var stroke = SessionDitchesTests.Line(
                    new((x * cell) + (cell / 2), (z * cell) + (cell / 2)),
                    new((endX * cell) + (cell / 2), (endZ * cell) + (cell / 2)));
                var chain = SessionDitchesTests.ChainOf(session, stroke);
                var grounds = chain.Faces.Select(face =>
                {
                    var (owner, neighbour) = faces.CellsOf(face.Face);
                    return DitchBed.GroundOf(session.Terrain.Surface(owner), session.Terrain.Surface(neighbour));
                }).ToArray();
                if (DitchBed.Resolve(chain, grounds, type, SessionDitchesTests.Slope, []).Reason is null)
                {
                    return stroke;
                }
            }
        }

        throw new InvalidOperationException("No ditch of 30 m can be dug from the river.");
    }

    private sealed class RecordingSolver(IWaterSolver twin, List<WaterStepInput> inputs) : IWaterSolver
    {
        public void Load(WaterState state) => twin.Load(state);

        public void BeginStep(long worldStep, WaterStepInput input, int substeps)
        {
            inputs.Add(input);
            twin.BeginStep(worldStep, input, substeps);
        }

        public int Advance(int maxSubsteps) => twin.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            twin.TryTakeSummary(worldStep, out summary);

        public WaterChunkSummary WaitSummary(long worldStep) => twin.WaitSummary(worldStep);

        public void RequestSheet(long worldStep) => twin.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet) => twin.TryTakeSheet(out sheet);

        public WaterSheet WaitSheet(long worldStep) => twin.WaitSheet(worldStep);

        public WaterState ExportState() => twin.ExportState();

        public void Dispose() => twin.Dispose();
    }
}
