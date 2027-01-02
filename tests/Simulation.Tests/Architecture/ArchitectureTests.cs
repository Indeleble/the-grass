using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>
/// What the view side may take from the simulation (ADR-0011): publications, commands and ids, never working state.
/// The forbidden assembly references are in <c>ForbiddenReferencesTests.cs</c>, in this same folder.
/// </summary>
public partial class ArchitectureTests
{
    private static readonly string[] ViewNamespaces =
        ["TheGrass.Simulation.Publication", "TheGrass.Simulation.Commands"];

    // Pure functions over integer positions, with no state of the world: the phantom of a tool draws with the
    // very same geometry that validates it (ADR-0016 D6). Only Presentation; Game asks Presentation.
    private const string SharedGeometry = "TheGrass.Simulation.Geometry.";

    // The evaluators of plans and the readers they receive: the preview of Presentation evaluates a plan on a
    // capture of what was published, in a worker thread, with the evaluator of the owner (ADR-0016 D7 and D8).
    // They only read and mutate nothing.
    private const string PlanPreview = "TheGrass.Simulation.Preview.";

    // What the capture of the preview is mounted from (herramientas 015b-3): the shape of the map, a chunk, a fill of
    // a column, and the ids of the layers the region is published in. Plain values and ids, named one by one: none
    // of them hands out working state.
    private static readonly string[] MountsTheCapture =
    [
        "TheGrass.Simulation.World.Terrain.GridShape",
        "TheGrass.Simulation.World.Terrain.TerrainChunk",
        "TheGrass.Simulation.World.Terrain.ColumnFill",
        "TheGrass.Simulation.World.Terrain.TerrainViewLayers",
    ];

    // What the view needs to confirm a roads plan (herramientas 016, ADR-0016 D7 and D8): it arms the command with its
    // sections, their plan mode and profile mode, and evaluates with the evaluator of the owner. Values and a
    // reader of rules only, named one by one: no other type of the roads.
    private static readonly string[] ConfirmsARoadsPlan =
    [
        // The rules the owner evaluates with (herramientas 025): the evaluator of the view and that of the
        // revalidation are built from the very reader the handlers of the commands use. It only reads.
        "TheGrass.Simulation.Roads.IRoadRulesReader",

        // The width of the road the tool draws is read from the limits of its type: a plain value.
        "TheGrass.Simulation.Roads.RoadTypeLimits",

        // The road type of the footbridge strokes is read from the rules of the footbridges (herramientas 110):
        // immutable values of data/.
        "TheGrass.Simulation.Roads.RoadFootbridgeRules",

        // The readers of the world an evaluator receives (ADR-0016 D8): the tool only implements the ones it hands
        // to a query that has no capture, to refuse them. They read and mutate nothing.
        "TheGrass.Simulation.Roads.IRoadNetworkReader",
        "TheGrass.Simulation.World.Terrain.ITerrainReader",
        "TheGrass.Simulation.Roads.BuildRoadCommand",
        "TheGrass.Simulation.Roads.BuildRoadSection",
        "TheGrass.Simulation.Roads.BuildRoads",
        "TheGrass.Simulation.Roads.RoadPlan",
        "TheGrass.Simulation.Roads.RoadPlanSection",
        "TheGrass.Simulation.Roads.RoadPlanMode",
        "TheGrass.Simulation.Roads.RoadProfileMode",
        "TheGrass.Simulation.Roads.RoadPlanEvaluator",

        // The reasons a roads order is turned down with, so that the panel says why a plan came back (herramientas
        // 018b-2b-1, tools rule 8). Plain codes, with no state.
        "TheGrass.Simulation.Roads.BuildRoadRejections",

        // Those of the orders that erase, for the same (herramientas 147). Plain codes too.
        "TheGrass.Simulation.Roads.EditRoadRejections",

        // What deleting in Edit mode arms (herramientas 133): the ids of the segments, and nothing else.
        "TheGrass.Simulation.Roads.DeleteSegmentsCommand",
    ];

    // What the view needs to confirm a terraforming plan (herramientas 087, ADR-0016 D7 and D8): the plan, the
    // evaluator of the owner, the reader it validates with and the command it arms. Values and readers only, named
    // one by one: no other type of terraforming.
    private static readonly string[] ConfirmsATerraformingPlan =
    [
        "TheGrass.Simulation.World.Terraforming.TerraformingPlan",
        "TheGrass.Simulation.World.Terraforming.TerraformingStroke",
        "TheGrass.Simulation.World.Terraforming.TerraformingAction",
        "TheGrass.Simulation.World.Terraforming.TerraformingForm",
        "TheGrass.Simulation.World.Terraforming.TerraformingPlanEvaluator",
        "TheGrass.Simulation.World.Terraforming.ConfirmWorkOrderCommand",
        "TheGrass.Simulation.World.Terraforming.ITerraformingReader",
        "TheGrass.Simulation.World.Terraforming.WorkOrderEvaluation",

        // What the command the evaluator arms carries (herramientas 088b), and the ids of the reasons an order is
        // turned down with, so that a returned trench says why. Values only.
        "TheGrass.Simulation.World.Terraforming.TargetCell",
        "TheGrass.Simulation.World.Terraforming.WorkOrderPart",
        "TheGrass.Simulation.World.Terraforming.WorkOrderRejections",

        // The order that cancels the last terrain order and the id it names (herramientas 088e). Values only.
        "TheGrass.Simulation.World.Terraforming.CancelWorkOrderCommand",
        "TheGrass.Simulation.World.Terraforming.WorkOrderId",

        // The order that takes down a built wall, the id it names and why it is turned down (herramientas 157).
        // Values only.
        "TheGrass.Simulation.World.Terraforming.DemolishWallCommand",
        "TheGrass.Simulation.World.Terraforming.DemolishWallRejections",
        "TheGrass.Simulation.World.Terraforming.WallId",

        // The cells of a band, as the command digs them, are what the drawing of the trench shows (088b3): a plain
        // index of the grid.
        "TheGrass.Simulation.World.Terrain.CellIndex",

        // The band of a stroke with a width, as drawn and as dug: pure functions of an axis (calidad 025).
        "TheGrass.Simulation.World.Terrain.StrokeBand",
    ];

    // What the view needs to confirm a plan of ditches (obras-hidraulicas 015, ADR-0020 D2): the command the
    // evaluator arms and its traces, what it says of each one, the reasons an order is turned down with and the type
    // whose limits the options take. Values and ids only, named one by one: no other type of the hydraulic works.
    private static readonly string[] ConfirmsADitchPlan =
    [
        "TheGrass.Simulation.HydraulicWorks.BuildDitchCommand",
        "TheGrass.Simulation.HydraulicWorks.DitchTraceOrder",
        "TheGrass.Simulation.HydraulicWorks.DitchProfile",
        "TheGrass.Simulation.HydraulicWorks.DitchFinding",
        "TheGrass.Simulation.HydraulicWorks.DitchReasons",
        "TheGrass.Simulation.HydraulicWorks.DitchType",
        // The beds of the ditches still queued, which the next plan counts (obras-hidraulicas 057): values only.
        "TheGrass.Simulation.HydraulicWorks.DitchBedLevel",
        "TheGrass.Simulation.World.Terrain.FaceIndex",

        // The faces a trace crosses and the view of the grid it takes to resolve them: values and a reader.
        "TheGrass.Simulation.World.Terrain.ChannelChain",
        "TheGrass.Simulation.World.Terrain.ResolvedFace",
        "TheGrass.Simulation.World.Terrain.ChannelFault",
        "TheGrass.Simulation.World.Terrain.FaceUse",
        "TheGrass.Simulation.World.Terrain.IFaceReader",

        // The pure function that resolves them with that reader, for the drawing of a stroke (calidad 024e).
        "TheGrass.Simulation.World.Terrain.ChannelResolve",
    ];

    private static readonly string[] ConfirmsAPlan =
        [.. ConfirmsARoadsPlan, .. ConfirmsATerraformingPlan, .. ConfirmsADitchPlan];

    // What the view reads of the built walls it draws (herramientas 088d4). Published values only.
    private static readonly string[] DrawsTheBuiltWalls =
    [
        "TheGrass.Simulation.World.Terraforming.StandingWall",
        "TheGrass.Simulation.World.Terraforming.WallStretch",
        "TheGrass.Simulation.World.Terrain.Elevation",

        // The shape drawn of an excavation, which the view follows (suavizado 003). A published value only.
        "TheGrass.Simulation.World.Terraforming.ExcavationShape",
    ];

    // What the view reads of the built footbridges it draws (caminos 037): the published pillars, plain values.
    private static readonly string[] DrawsTheFootbridges = ["TheGrass.Simulation.Roads.FootbridgePier"];

    // What the view needs to draw the plan with the pieces of the simulation (herramientas 040, ADR-0016 D4 and
    // ADR-0017 D9): the same pure function the evaluator takes its junctions from, and the values it gives. Named
    // one by one: none of them hands out working state.
    private static readonly string[] DrawsThePieces =
    [
        "TheGrass.Simulation.Roads.RoadPlanPieces",
        "TheGrass.Simulation.Roads.RoadPieces",
        "TheGrass.Simulation.Roads.RoadPiece",
        "TheGrass.Simulation.Roads.RoadPieceEdge",
        "TheGrass.Simulation.Roads.RoadPieceKind",

        // The branch a road gives a junction, read as the evaluator reads it, so that the announcement before the
        // click measures the same angle (herramientas 044, previa r572 M1). A pure function of an axis.
        "TheGrass.Simulation.Roads.AxisBranch",

        // The axis of a fitted stroke as the network samples it, so that the announcement over the plan of the ghost
        // reads the very vertices the evaluator reads (herramientas 046b, previa r590 m1). Pure functions of a plan.
        "TheGrass.Simulation.Roads.RoadPlanTopology",

        // They only appear in the signature of IRoadNetworkReader, which the empty reader of the plan implements
        // until story 046 gives it the real one; they are values, with no working state.
        "TheGrass.Simulation.Roads.RoadNode",
        "TheGrass.Simulation.Roads.RoadSection",
    ];

    // The step planner lives in Presentation and drives the runner (ADR-0002 D7 and D8). Named one by one:
    // none of these hands out working state.
    private static readonly string[] DrivesTheRunner =
    [
        "TheGrass.Simulation.Loop.ISimulationRunner",
        "TheGrass.Simulation.Loop.StepResult",
        "TheGrass.Simulation.Time.Calendar",
        "TheGrass.Simulation.Time.WorldDate",

        // The season is a field of the date of a step: a plain value of four cases the clock on screen shows (027a).
        "TheGrass.Simulation.Time.Season",
    ];

    // What a host needs to mount a game and run it (ADR-0029 D1 and D9). Only for Game, and one by one, so that
    // it cannot open a whole namespace: Game names them with a using alias.
    private static readonly string[] MountsTheGame =
    [
        "TheGrass.Simulation.Loop.ThreadedSimulationRunner",
        "TheGrass.Simulation.Session.GameSession",
        "TheGrass.Simulation.Session.SessionCreation",

        // The one adapter of the engine a host gives the root: the solver of the water (ADR-0029 D1, D91).
        "TheGrass.Simulation.Session.WaterSolverFactory",

        // The clock of steps the host drives needs the dates of the steps (ADR-0002 D7); it holds no state.
        "TheGrass.Simulation.Time.Calendar",
    ];

    // What waits for the simulation thread (TD-484, D91): the main thread is the render thread, and a step of the
    // water on the GPU waits for it. Saving from Game needs a story of its own that does it off the main thread.
    private static readonly string[] WaitsForTheSimulation = ["HashState", "RunBetweenSteps", "Saves"];

    [Fact]
    public void Game_LinksPresentation()
    {
        var project = XDocument.Load(FromRoot("src", "Game", "TheGrass.Game.csproj"));

        var references = project.Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")!.Value.Replace('\\', '/'));

        Assert.Contains("../Presentation/Presentation.csproj", references);
    }

    [Fact]
    public void Presentation_ReadsNoWorkingStateOfTheSimulation()
    {
        var found = WorkingStateReferences(Assembly.Load("TheGrass.Presentation"));

        Assert.Empty(found);
    }

    // The detector against a real assembly that does read working state: this one.
    [Fact]
    public void WorkingStateReference_IsDetectedInACompiledAssembly()
    {
        var found = WorkingStateReferences(typeof(ArchitectureTests).Assembly);

        Assert.Contains("TheGrass.Simulation.Loop.SimulationStep", found);
    }

    // Game cannot be loaded without the engine, so its sources are read.
    [Fact]
    public void Game_NamesNoWorkingStateOfTheSimulation()
    {
        var found = GameSources()
            .SelectMany(path => WorkingStateNamespaces(File.ReadAllText(path)))
            .Except(MountsTheGame);

        Assert.Empty(found);
    }

    // A using the project declares is in no source, so reading them would not show the name it brings in (TD-368).
    [Fact]
    public void Game_DeclaresNoUsingOfTheSimulationInItsProject()
    {
        string[] projects = [FromRoot("Directory.Build.props"), FromRoot("src", "Game", "TheGrass.Game.csproj")];

        Assert.Empty(projects.SelectMany(path => SimulationUsings(XDocument.Load(path))));
    }

    [Theory]
    [InlineData("TheGrass.Simulation")]
    [InlineData("TheGrass.Simulation.Loop.SimulationStep")]
    public void AUsingOfTheSimulation_IsDetectedInAProject(string name)
    {
        var project = XDocument.Parse(
            $"""<Project><ItemGroup><Using Include="{name}" Alias="Step" /><Using Include="System.Linq" /></ItemGroup></Project>""");

        Assert.Equal([name], SimulationUsings(project));
    }

    // MSBuild takes a list in one Include, and C# takes the global qualifier in a using.
    [Theory]
    [InlineData("System.Linq; TheGrass.Simulation.Loop")]
    [InlineData("global::TheGrass.Simulation.Loop")]
    public void AUsingOfTheSimulation_IsDetectedInAnyValidForm(string include)
    {
        var project = XDocument.Parse($"""<Project><ItemGroup><Using Include="{include}" /></ItemGroup></Project>""");

        Assert.Equal(["TheGrass.Simulation.Loop"], SimulationUsings(project));
    }

    private static IEnumerable<string> SimulationUsings(XDocument project) =>
        project.Descendants("Using")
            .SelectMany(item => ((string?)item.Attribute("Include") ?? string.Empty).Split(';'))
            .Select(name => name.Trim().Replace("global::", string.Empty, StringComparison.Ordinal))
            .Where(name => name.StartsWith("TheGrass.Simulation", StringComparison.Ordinal));

    // CA-H106-4 (TD-368): a global using brings names into every file, where reading each one does not show them.
    [Fact]
    public void Game_DeclaresNoGlobalUsingInItsSources()
    {
        var found = GameSources()
            .Where(path => DeclaresAGlobalUsing(File.ReadAllText(path)))
            .Select(Path.GetFileName);

        Assert.Empty(found);
    }

    [Theory]
    [InlineData("global using System.Linq;")]
    [InlineData("using System;\r\n  global   using static System.Math;")]
    [InlineData("global using Step = TheGrass.Simulation.Loop.SimulationStep;")]
    public void AGlobalUsing_IsDetectedInASource(string source) => Assert.True(DeclaresAGlobalUsing(source));

    [Theory]
    [InlineData("using System.Linq;")]
    [InlineData("using Terrain = global::TheGrass.ModApi.Numerics;")]
    [InlineData("// never a global using here")]
    public void ASourceWithNoGlobalUsing_IsNotMarked(string source) => Assert.False(DeclaresAGlobalUsing(source));

    private static bool DeclaresAGlobalUsing(string source) => GlobalUsing().IsMatch(source);

    // The sources of Game, without those the engine and the compiler write.
    private static IEnumerable<string> GameSources() =>
        Directory.EnumerateFiles(FromRoot("src", "Game"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(FromRoot("src", "Game"), path)
                .Split(Path.DirectorySeparatorChar)
                .Any(folder => folder is ".godot" or "bin" or "obj"));

    [GeneratedRegex(@"^\s*global\s+using\b", RegexOptions.Multiline)]
    private static partial Regex GlobalUsing();

    // CA-H007-3 (herramientas 007): the main thread never waits for the simulation.
    [Fact]
    public void Game_NeverWaitsForTheSimulation()
    {
        var found = GameSources()
            .SelectMany(path => Waits(File.ReadAllText(path)).Select(call => $"{Path.GetFileName(path)}: {call}"));

        Assert.Empty(found);
    }

    [Theory]
    [InlineData("var hash = game.Runner.HashState();", "HashState")]
    [InlineData("runner.RunBetweenSteps(() => 1);", "RunBetweenSteps")]
    [InlineData("game.Session.Saves.Save(path);", "Saves")]
    public void AWaitForTheSimulation_IsDetectedInASource(string source, string expected) =>
        Assert.Equal([expected], Waits(source));

    [Theory]
    [InlineData("game.Clock.Frame();")]
    [InlineData("var savesFolder = SaveFolderBootstrap.Folder();")]
    [InlineData("using TheGrass.Content.Saves;")]
    public void ASourceThatDoesNotWait_IsNotMarked(string source) => Assert.Empty(Waits(source));

    // A namespace may share the name of a member: only code is read.
    private static IEnumerable<string> Waits(string source)
    {
        var code = source.Split('\n')
            .Select(line => line.Trim())
            .Where(line => !line.StartsWith("using ", StringComparison.Ordinal)
                && !line.StartsWith("namespace ", StringComparison.Ordinal));
        var text = string.Join('\n', code);
        return WaitsForTheSimulation.Where(name => Regex.IsMatch(text, $@"\.{name}\b"));
    }

    [Theory]
    [InlineData("using TheGrass.Simulation.World.Terrain;", "TheGrass.Simulation.World.Terrain")]
    [InlineData("var loop = new TheGrass.Simulation.Loop.SimulationStep();", "TheGrass.Simulation.Loop.SimulationStep")]
    [InlineData("using TheGrass.Simulation.PublicationX;", "TheGrass.Simulation.PublicationX")]
    [InlineData("global using Sim = TheGrass.Simulation;", "TheGrass.Simulation")]
    [InlineData("var step = new Simulation.Loop.SimulationStep();", "TheGrass.Simulation.Loop.SimulationStep")]
    public void WorkingStateNamespace_IsDetectedInASource(string source, string expected) =>
        Assert.Equal([expected], WorkingStateNamespaces(source));

    [Theory]
    [InlineData("using TheGrass.Simulation.Publication;")]
    [InlineData("using TheGrass.Simulation.Commands;")]
    [InlineData("using TheGrass.ModApi.Numerics;")]
    [InlineData("Simulation.Publication.RoadView view;")]
    [InlineData("game.Simulation.Frame();")]
    public void ViewNamespace_IsNotMarked(string source) => Assert.Empty(WorkingStateNamespaces(source));

    private static IEnumerable<string> WorkingStateNamespaces(string source) =>
        SimulationName().Matches(source).Select(match => FullName(match.Value)).Where(name => !IsViewName(name));

    // Inside a TheGrass namespace, C# resolves Simulation.X with no using.
    private static string FullName(string name) =>
        name.StartsWith("TheGrass.", StringComparison.Ordinal) ? name : $"TheGrass.{name}";

    private static bool IsViewName(string name) =>
        ViewNamespaces.Any(allowed => name == allowed || name.StartsWith($"{allowed}.", StringComparison.Ordinal));

    // Every type of Simulation the assembly names, from its metadata.
    private static List<string> WorkingStateReferences(Assembly assembly)
    {
        var simulation = Assembly.Load("TheGrass.Simulation");
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();
        var found = new List<string>();
        foreach (var handle in metadata.TypeReferences)
        {
            var reference = metadata.GetTypeReference(handle);
            if (reference.ResolutionScope.Kind != HandleKind.AssemblyReference)
            {
                continue;
            }

            var scope = metadata.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            if (metadata.GetString(scope.Name) != "TheGrass.Simulation")
            {
                continue;
            }

            var name = $"{metadata.GetString(reference.Namespace)}.{metadata.GetString(reference.Name)}";
            if (!IsNamedByName(name) && !IsId(simulation.GetType(name, throwOnError: true)!))
            {
                found.Add(name);
            }
        }

        return found;
    }

    // What the view may name by its name: the views, the lists of types named one by one and the shared namespaces.
    private static bool IsNamedByName(string name) =>
        IsViewName(name) || DrivesTheRunner.Contains(name) || MountsTheCapture.Contains(name)
        || ConfirmsAPlan.Contains(name)
        || DrawsThePieces.Contains(name) || DrawsTheBuiltWalls.Contains(name) || DrawsTheFootbridges.Contains(name)
        || name.StartsWith(SharedGeometry, StringComparison.Ordinal)
        || name.StartsWith(PlanPreview, StringComparison.Ordinal);

    // An id names an entity without giving its state, and the publications carry them.
    private static bool IsId(Type type) =>
        type.Namespace == "TheGrass.Simulation.Entities" && type.Name.StartsWith("IEntityId", StringComparison.Ordinal)
        || type.GetInterfaces().Any(contract => contract.Name == "IEntityId`1");

    private static string FromRoot(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("TheGrass.sln was not found.");
        }

        return Path.Combine([directory.FullName, .. parts]);
    }

    // The full name, down to the root; or the partial one, when no other name precedes it.
    [GeneratedRegex(@"TheGrass\.Simulation\b(\.[A-Z]\w*)*|(?<![\w.])Simulation(\.[A-Z]\w*)+")]
    private static partial Regex SimulationName();
}
