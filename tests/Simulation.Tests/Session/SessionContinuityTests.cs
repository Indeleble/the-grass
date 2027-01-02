using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using TheGrass.TestMods;
using Xunit;
using WaterState = TheGrass.Simulation.Water.WaterState;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A game saved to a file and loaded by the root goes on as if it had never been saved.</summary>
public sealed class SessionContinuityTests
{
    private const int StepsPerDay = 1_440;
    private const int SecondsPerHour = 3_600;

    // Those of the fixture: a flat valley at this level, 32 cells a side, the river entering at cell 1.
    private const int Ground = 100_000;
    private const int DitchDepth = 1_000;
    private const int ObstacleRise = 1_000;
    private const int StepsBeforeTheWorks = 10;
    private const int StepsBeforeTheSave = 10;
    private const int StepsAfterTheLoad = 20;
    private static readonly CellIndex Ditch = new(33);
    private static readonly CellIndex Obstacle = new(34);

    // CA-MON011-1 and 9: N days give the hash of N/2 + save + mount + load + N/2.
    [Fact]
    public void SavedAndLoadedHalfway_GivesTheHashOfTheGameThatWasNeverSaved()
    {
        var (continuousMod, loadedMod) = (new CounterMod(), new CounterMod());
        var continuous = PlayedHalfway(continuousMod);
        var loaded = Loaded(SaveFile(PlayedHalfway(new CounterMod())), loadedMod);

        LiveADayWithEvents(continuous);
        LiveADayWithEvents(loaded);

        Assert.Equal(7, loaded.Settlers.Count);
        Assert.Equal(5, loaded.Settlers.AliveCount);
        Assert.Equal(2 * StepsPerDay, loaded.World.StepCount);
        Assert.Equal(continuousMod.Count, loadedMod.Count);
        Assert.Equal(continuous.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // guardado-y-carga 020: the same with the systems of a real game, not those of a fake world.
    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void Save_OfAGame_CarriesTheHashOfItsBoundary(SaveMode mode)
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.CreateSettlers(session, 3);
        SessionFixture.Run(session, StepsBeforeTheSave);
        var expected = session.World.ComputeHash();

        var sections = session.Saves.RequestSave(mode).Sections!;

        Assert.Equal(expected.Total, sections.Hash.Total);
        Assert.Equal(expected.Systems, sections.Hash.Systems);
    }

    // CA-MON011-3: the host starts the mods at the step of the header, before the world is built.
    [Fact]
    public void Load_StartsTheModsAtTheStepOfTheHeader()
    {
        var save = SaveFile(PlayedHalfway());
        long? startedAt = null;

        var clock = ScriptedMod.Loaded("clock", setup => startedAt = setup.Context.Time.CurrentStep);
        Loaded(WithMod(save, clock), clock, withState: false);

        Assert.Equal(StepsPerDay, startedAt);
    }

    // CA-MON011-8: the causes of death come back as their codes, not as places in the list of the save.
    [Fact]
    public void Load_ResolvesTheCausesOfDeathToTheirCodes()
    {
        var loaded = Loaded(SaveFile(PlayedHalfway()));

        var death = loaded.Settlers.Get(new SettlerId(1)).Death;

        Assert.Equal(DeathCauses.CodeOf(DeathCauses.FoodDeprivation), death.CauseCode);
    }

    // CA-MON011-4, the part of loading: the delivery is a full publication like that of a game never saved.
    [Fact]
    public void Load_EndsWithTheFullPublicationOfAGameThatWasNeverSaved()
    {
        var saved = PlayedHalfway();
        var loaded = Loaded(SaveFile(saved));

        var delivered = Read(loaded);
        Drain(saved.View);
        saved.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        Assert.True(saved.Publishers.PublishBetweenSteps());
        var expected = Read(saved);

        Assert.NotEmpty(expected.Chunks);
        Assert.Equal(expected.Step, delivered.Step);
        Assert.Equal(expected.Date, delivered.Date);
        Assert.Equal(expected.Living, delivered.Living);
        Assert.Equal(expected.Sheets, delivered.Sheets);
        Assert.Equal(expected.Dead, delivered.Dead);
        Assert.Equal(expected.Chunks, delivered.Chunks);
        Assert.NotEmpty(expected.Summary);
        Assert.Equal(expected.Summary, delivered.Summary);
        Assert.Equal(saved.View.GameState.Status, loaded.View.GameState.Status);
        Assert.Equal(saved.View.GameState.Summary, loaded.View.GameState.Summary);
    }

    // CA-MON011-6 (A3): the chunks changed before the save are still the changed ones after the load.
    [Fact]
    public void Load_KeepsTheChunkVersionsOfAChangeOfTheTerrain()
    {
        var saved = PlayedHalfway();
        new TerrainEditor(saved.Terrain).Apply(
            TerrainEdit.Fill(new CellThickness[] { new(new CellIndex(5), 100) }, substrate: 0, hasSoil: false));
        SessionFixture.Run(saved, 1);

        var loaded = Loaded(SaveFile(saved));

        var chunk = new TerrainChunk(0);
        Assert.Equal(StepsPerDay + 1, saved.Terrain.ChunkVersion(chunk, TerrainLayerGroup.Relief));
        Assert.Equal(
            saved.Terrain.ChunkVersion(chunk, TerrainLayerGroup.Relief),
            loaded.Terrain.ChunkVersion(chunk, TerrainLayerGroup.Relief));
    }

    // CA-H048-1 and 4: a ditch dug where the river wets and an obstacle raised beside it are seen by the loaded water.
    [Fact]
    public void SavedAfterADitchAndAnObstacleByTheRiver_GoesOnAsTheGameThatWasNeverSaved()
    {
        var continuous = WithWorksByTheRiver();
        var loaded = LoadedWithRiver(SaveFile(continuous), new RecordingSolver());

        SessionFixture.Run(continuous, StepsAfterTheLoad);
        SessionFixture.Run(loaded, StepsAfterTheLoad);

        Assert.True(WaterOf(continuous)[Ditch.Value] > 0, "The river never reached the ditch.");
        Assert.Equal(WaterOf(continuous), WaterOf(loaded));
        Assert.Equal(continuous.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-H048-2: the first input after the load carries the cells whose bed is no longer the generated one.
    [Fact]
    public void Load_SendsTheEditedBedInTheFirstInputOnly()
    {
        var recorder = new RecordingSolver();
        var loaded = LoadedWithRiver(SaveFile(WithWorksByTheRiver()), recorder);

        SessionFixture.Run(loaded, 2);

        Assert.Equal(
            [new BedElevationEdit(Ditch, new Elevation(Ground - DitchDepth)),
                new BedElevationEdit(Obstacle, new Elevation(Ground + ObstacleRise))],
            recorder.Inputs[0].ElevationEdits);
        Assert.Empty(recorder.Inputs[1].ElevationEdits);
    }

    // CA-H048-3: a game without works sends no edit after its load, so its hash does not change.
    [Fact]
    public void Load_OfAGameWithoutWorks_SendsNoEdit()
    {
        var saved = GameSession.Build(SessionFixture.RequestWithRiver());
        SessionFixture.Run(saved, StepsBeforeTheWorks);
        var recorder = new RecordingSolver();
        var loaded = LoadedWithRiver(SaveFile(saved), recorder);

        SessionFixture.Run(saved, 1);
        SessionFixture.Run(loaded, 1);

        Assert.Empty(recorder.Inputs[0].ElevationEdits);
        Assert.Equal(saved.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    [Fact]
    public void Load_OfADamagedFile_GivesNoGame()
    {
        var save = SaveFile(PlayedHalfway())[..^1];

        var load = SessionLoad.Load(
            new MemoryStream(save), _ => SessionFixture.Request(), new ContentAliasTable([]));

        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Null(load.Session);
    }

    // Six founders, one dead of hunger before the save so that it holds a cause of death.
    private static GameSession PlayedHalfway(CounterMod? mod = null)
    {
        var session = GameSession.Build(SessionFixture.Request(mods: Loadable(mod ?? new CounterMod())));
        SessionFixture.CreateSettlers(session, 6);
        SessionFixture.Run(session, 1);
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new DieCommand(new SettlerId(1), DeathCauses.CodeOf(DeathCauses.FoodDeprivation)));
        SessionFixture.Run(session, StepsPerDay - 1);
        return session;
    }

    // The river of the fixture enters at cell 1, on the first row; the cells below it are wet within a few steps.
    private static GameSession WithWorksByTheRiver()
    {
        var session = GameSession.Build(SessionFixture.RequestWithRiver());
        SessionFixture.Run(session, StepsBeforeTheWorks);
        var editor = new TerrainEditor(session.Terrain);
        editor.Apply(TerrainEdit.Excavation(new CellThickness[] { new(Ditch, DitchDepth) }));
        editor.Apply(TerrainEdit.ObstacleRise(new CellThickness[] { new(Obstacle, ObstacleRise) }));
        SessionFixture.Run(session, StepsBeforeTheSave);
        return session;
    }

    private static GameSession LoadedWithRiver(byte[] save, RecordingSolver recorder)
    {
        var load = SessionLoad.Load(
            new MemoryStream(save),
            _ => SessionFixture.RequestWithRiver() with { Ports = new SessionPorts { WaterSolver = recorder.Make } },
            new ContentAliasTable([]));

        Assert.Null(load.Result.Detail);
        return load.Session!;
    }

    private static int[] WaterOf(GameSession session)
    {
        var state = session.WaterSimulation.Export().State;
        return [.. Enumerable.Range(0, state.Shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell)))];
    }

    private static LoadedMod Loadable(CounterMod mod) => new("counter", "1.0.0", mod);

    internal static byte[] SaveFile(GameSession session, Func<SaveHeader, SaveHeader>? change = null)
    {
        var sections = session.Saves.RequestSave(SaveMode.Frozen).Sections!;
        var file = new MemoryStream();
        var header = new SaveHeader
        {
            GameVersion = "0.1.0",
            SeedText = SessionFixture.Seed,
            GeneratorVersion = 1,
            ValleyHash = 0,
            MapSideCells = 32,
            ChunkSideCells = 16,
            RandomVersion = 1,
            RollPurposes = [],
            DetMathVersion = 1,
            DataHash = SessionFixture.Content.Hash,
            SchemaVersions = [],
            Mods = [.. session.Mods.Select(mod => SavedOf(mod))],
            WorldStepSeconds = 60,
            SubstepsPerNaturalDay = 24,
            WaterDelaySteps = 8,
            Step = sections.Step,
            Finished = false,
            River = session.River,
            AbsentSystems = session.AbsentSystems,
        };
        SaveFileWriter.Write(file, new SaveFileContent
        {
            Header = change?.Invoke(header) ?? header,
            Metadata = new byte[] { 0 },
            StateSections = sections.Sections,
            Hash = sections.Hash,
        });
        return file.ToArray();
    }

    internal static SavedMod SavedOf(LoadedMod mod) => new(mod.Id, mod.Version, new byte[32]);

    // The same save with one more mod in its header, one without state.
    private static byte[] WithMod(byte[] save, LoadedMod mod)
    {
        var read = SaveFileReader.Read(new MemoryStream(save));
        var file = new MemoryStream();
        SaveFileWriter.Write(file, new SaveFileContent
        {
            Header = read.Header with { Mods = [.. read.Header.Mods, SavedOf(mod)] },
            Metadata = new byte[] { 0 },
            StateSections = read.StateSections,
            Hash = read.Hash,
        });
        return file.ToArray();
    }

    private static GameSession Loaded(byte[] save, CounterMod? mod = null) =>
        Loaded(save, Loadable(mod ?? new CounterMod()), withState: true);

    // The host asks for another seed and delay on purpose: those of the save rule over them.
    private static GameSession Loaded(byte[] save, LoadedMod mod, bool withState)
    {
        // A mod without state does not take the section of the one that had it.
        var mods = withState ? new[] { mod } : [Loadable(new CounterMod()), mod];
        var load = SessionLoad.Load(
            new MemoryStream(save),
            _ => SessionFixture.Request("another seed", mods) with { DeferredDelaySteps = 3 },
            new ContentAliasTable([]));

        Assert.Null(load.Result.Detail);
        Assert.Equal(LoadStatus.Loaded, load.Result.Status);
        return load.Session!;
    }

    private static void LiveADayWithEvents(GameSession session)
    {
        var living = session.Settlers.LivingIds.ToArray();
        var dead = living[0];
        var mother = living.Skip(1).First(id => session.Settlers.Get(id).Sex == Sex.Female);
        var father = living.Skip(1).First(id => id != mother);
        var system = session.Commands.SinkForSystem(SessionFixture.Creation);

        system.Emit(new DieCommand(dead, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
        system.Emit(new GiveBirthCommand(mother, father, new(1, 1)));
        session.Commands.PlayerInbox.Submit(new SetWorkdayCommand(1, 8 * SecondsPerHour, 16 * SecondsPerHour));
        SessionFixture.Run(session, StepsPerDay);
    }

    private static void Drain(ISimulationView view)
    {
        while (view.TryTakeNext(out var publication))
        {
            view.Release(publication);
        }
    }

    // The CPU twin with the river, keeping every input it is given.
    private sealed class RecordingSolver
    {
        public List<WaterStepInput> Inputs { get; } = [];

        public IWaterSolver Make(GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
            new Recording(new SessionPorts().WaterSolver(shape, bed, parameters), Inputs);

        private sealed class Recording(IWaterSolver twin, List<WaterStepInput> inputs) : IWaterSolver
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

    private sealed record Published(
        long Step,
        PublishedDate Date,
        LivingSettlerRow[] Living,
        SettlerSheet[] Sheets,
        DeceasedSheet[] Dead,
        ChunkHeader[] Chunks,
        LifecycleSummaryRow[] Summary);

    private static Published Read(GameSession session)
    {
        Assert.True(session.View.TryTakeNext(out var publication));
        var read = new Published(
            publication.Step,
            publication.Date,
            publication.Rows<LivingSettlerRow>().ToArray(),
            [.. publication.Shared<LivingSheets>()[0].Sheets],
            [.. publication.Shared<DeceasedRegister>()[0].Sheets],
            publication.Shared<FullSnapshot>()[0].Chunks.Headers.ToArray(),
            publication.Rows<LifecycleSummaryRow>().ToArray());
        session.View.Release(publication);
        return read;
    }
}
