using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story geometria-compartida 013: the plan evaluator contract, its evaluation and its fingerprint
// (ADR-0016 D7 and D8, ADR-0003 D7).
public class PlanEvaluationTests
{
    // CA-GEO013-1
    [Fact]
    public void Evaluate_OnTheStateAndOnACaptureOfIt_GivesTheSameEvaluationAndFingerprint()
    {
        var state = new FakeRoadState(blockedCells: [2, 5]);
        var plan = new FakePlan(FirstCell: 1, Cells: 5);

        var onState = Evaluate(plan, state);
        var onCapture = Evaluate(plan, state.Capture());

        Assert.Equal(Describe(onState), Describe(onCapture));
        Assert.True(onState.Fingerprint().Matches(onCapture.Fingerprint()));
    }

    // CA-GEO013-1
    [Fact]
    public void Handler_WithTheFingerprintOfThePreview_AppliesTheCommand()
    {
        var game = new FakeRoadGame();
        var plan = new FakePlan(FirstCell: 1, Cells: 3);

        game.Send(plan, Evaluate(plan, game.State.Capture()).Fingerprint());

        Assert.Equal([1, 2, 3], game.State.BuiltCells);
        Assert.Equal([true], game.Handler.Answers);
    }

    // CA-GEO013-1
    [Fact]
    public void Handler_WhenTheStateChangedSinceThePreview_RejectsTheWholeCommand()
    {
        var game = new FakeRoadGame();
        var plan = new FakePlan(FirstCell: 1, Cells: 3);
        var seen = Evaluate(plan, game.State.Capture()).Fingerprint();
        game.State.Block(2);

        game.Send(plan, seen);

        Assert.Empty(game.State.BuiltCells);
        Assert.Equal([false], game.Handler.Answers);
    }

    // CA-GEO013-1 and CA-GEO013-3
    [Fact]
    public void Handler_WithACommandThatCarriesNoFingerprint_RejectsIt()
    {
        var game = new FakeRoadGame();

        game.Send(new FakePlan(FirstCell: 1, Cells: 3), default);

        Assert.Empty(game.State.BuiltCells);
        Assert.Equal([false], game.Handler.Answers);
    }

    // CA-GEO013-2
    [Theory]
    [InlineData(Change.PartClass)]
    [InlineData(Change.ReasonCode)]
    [InlineData(Change.ExtraReason)]
    [InlineData(Change.PartOrder)]
    [InlineData(Change.ExtraPart)]
    [InlineData(Change.CostAmount)]
    [InlineData(Change.CostItem)]
    public void Fingerprint_ChangesWithTheStructuralPart(Change change)
    {
        var baseline = Sample(Change.Nothing).Fingerprint();

        Assert.False(baseline.Matches(Sample(change).Fingerprint()));
    }

    // CA-GEO013-2
    [Theory]
    [InlineData(Change.ReasonParameter)]
    [InlineData(Change.NoteAdded)]
    [InlineData(Change.ReasonOrderWithinAPart)]
    [InlineData(Change.CostOrder)]
    [InlineData(Change.CostSplitInTwo)]
    [InlineData(Change.EmptyCost)]
    public void Fingerprint_IgnoresWhatIsNotStructural(Change change)
    {
        var baseline = Sample(Change.Nothing).Fingerprint();

        Assert.True(baseline.Matches(Sample(change).Fingerprint()));
    }

    // CA-GEO013-2: the canonical form itself, with the writer and the function of the state hash (ADR-0002 D11).
    // CA-H021-1: it starts with the version of the form.
    [Fact]
    public void Fingerprint_IsTheHashOfTheCanonicalForm()
    {
        var writer = new CanonicalWriter();
        writer.Write(1);
        writer.WriteCount(2);
        writer.Write((byte)PlanPartClass.Adjusted);
        writer.WriteCount(2);
        writer.Write("radius_opened");
        writer.Write("steep_slope");
        writer.Write((byte)PlanPartClass.Buildable);
        writer.WriteCount(0);
        writer.WriteCount(2);
        writer.Write("wood");
        writer.Write(7L);
        writer.Write("work");
        writer.Write(40L);

        Assert.Equal(writer.ComputeHash(), Sample(Change.Nothing).Fingerprint().Value);
    }

    // CA-GEO013-3
    [Fact]
    public void DefaultFingerprint_IsNotValidAndNeverMatches()
    {
        PlanFingerprint none = default;
        var computed = new PlanEvaluation().Fingerprint();

        Assert.False(none.IsValid);
        Assert.False(none.Matches(none));
        Assert.False(none.Matches(computed));
        Assert.False(computed.Matches(none));
    }

    // CA-GEO013-3: zero is a possible hash, and it is still not the missing fingerprint.
    [Fact]
    public void FingerprintOfValueZero_IsValidAndDoesNotMatchTheDefault()
    {
        var zero = new PlanFingerprint(0);

        Assert.True(zero.IsValid);
        Assert.True(zero.Matches(new PlanFingerprint(0)));
        Assert.False(zero.Matches(default));
        Assert.NotEqual(default, zero);
    }

    // CA-GEO013-3
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void EmptyReasonCode_Throws(string? code)
    {
        Assert.ThrowsAny<ArgumentException>(() => new PlanReason(code!));
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("wood", -1)]
    public void CostWithoutAnItemOrNegative_Throws(string itemId, long amount)
    {
        Assert.ThrowsAny<ArgumentException>(() => new PlanEvaluation().AddCost(itemId, amount));
    }

    [Fact]
    public void Reason_KeepsItsOwnCopyOfTheParameters()
    {
        int[] parameters = [3, 4];
        var reason = new PlanReason("steep_slope", parameters);

        parameters[0] = 9;

        Assert.Equal([3, 4], reason.Parameters);
    }

    // CA-GEO013-4
    [Fact]
    public void Evaluate_DoesNotChangeTheHashOfTheState()
    {
        var state = new FakeRoadState(blockedCells: [2]);
        var hasher = new StateHasher([state]);
        var before = hasher.Compute().Total;

        _ = Evaluate(new FakePlan(FirstCell: 1, Cells: 3), state).Fingerprint();

        Assert.Equal(before, hasher.Compute().Total);
    }

    // CA-GEO013-4
    [Fact]
    public void SimulationEvaluators_ReceiveOnlyReadingInterfaces()
    {
        var evaluators = Assembly.Load("TheGrass.Simulation").GetTypes().Where(EvaluatorRules.IsEvaluator);

        Assert.Empty(evaluators.SelectMany(EvaluatorRules.Violations));
    }

    // CA-GEO013-4
    [Theory]
    [InlineData(typeof(StateInjectedEvaluator))]
    [InlineData(typeof(WritableInterfaceEvaluator))]
    [InlineData(typeof(SettableReaderEvaluator))]
    [InlineData(typeof(MutableStaticEvaluator))]
    [InlineData(typeof(DerivedStatefulEvaluator))]
    public void EvaluatorThatReceivesOrKeepsAnythingElse_IsReported(Type evaluator)
    {
        Assert.True(EvaluatorRules.IsEvaluator(evaluator));
        Assert.NotEmpty(EvaluatorRules.Violations(evaluator));
    }

    // CA-GEO013-4
    [Fact]
    public void EvaluatorWithReadingInterfacesAndConstants_IsNotReported()
    {
        Assert.Empty(EvaluatorRules.Violations(typeof(ReaderInjectedEvaluator)));
    }

    [Fact]
    public void SimulationPreview_UsesOnlyExactOperations()
    {
        var simulation = Assembly.Load("TheGrass.Simulation");

        Assert.Empty(GeometryRules.InexactUses(simulation, "TheGrass.Simulation.Preview."));
    }

    // Determinism: the same plan and readings, evaluated again from scratch.
    [Fact]
    public void Fingerprint_OfTheSamePlanAndReadings_IsTheSame()
    {
        var plan = new FakePlan(FirstCell: 1, Cells: 5);

        var first = Evaluate(plan, new FakeRoadState(blockedCells: [4])).Fingerprint();
        var second = Evaluate(plan, new FakeRoadState(blockedCells: [4])).Fingerprint();

        Assert.Equal(first, second);
        Assert.True(first.IsValid);
    }

    public enum Change
    {
        Nothing,
        PartClass,
        ReasonCode,
        ExtraReason,
        PartOrder,
        ExtraPart,
        CostAmount,
        CostItem,
        ReasonParameter,
        NoteAdded,
        ReasonOrderWithinAPart,
        CostOrder,
        CostSplitInTwo,
        EmptyCost,
    }

    private static PlanEvaluation Sample(Change change)
    {
        var evaluation = new PlanEvaluation();
        AddSampleParts(evaluation, change);
        AddSampleCosts(evaluation, change);
        if (change == Change.NoteAdded)
        {
            evaluation.AddNote(new PlanReason("under_water", 3));
        }

        return evaluation;
    }

    private static void AddSampleParts(PlanEvaluation evaluation, Change change)
    {
        var slope = new PlanReason(
            change == Change.ReasonCode ? "edges_cross" : "steep_slope",
            change == Change.ReasonParameter ? 99 : 12);
        var radius = new PlanReason("radius_opened");
        PlanReason[] reasons = change switch
        {
            Change.ReasonOrderWithinAPart => [radius, slope],
            Change.ExtraReason => [slope, radius, new PlanReason("flat_width")],
            _ => [slope, radius],
        };
        var first = change == Change.PartClass ? PlanPartClass.NotBuildable : PlanPartClass.Adjusted;

        if (change == Change.PartOrder)
        {
            evaluation.AddPart(PlanPartClass.Buildable);
        }

        evaluation.AddPart(first, reasons);
        if (change != Change.PartOrder)
        {
            evaluation.AddPart(PlanPartClass.Buildable);
        }

        if (change == Change.ExtraPart)
        {
            evaluation.AddPart(PlanPartClass.Buildable);
        }
    }

    private static void AddSampleCosts(PlanEvaluation evaluation, Change change)
    {
        var material = change == Change.CostItem ? "stone" : "wood";
        var work = change == Change.CostAmount ? 41 : 40;
        if (change == Change.CostOrder)
        {
            evaluation.AddCost("work", work);
        }

        if (change == Change.CostSplitInTwo)
        {
            evaluation.AddCost(material, 3);
            evaluation.AddCost(material, 4);
        }
        else
        {
            evaluation.AddCost(material, 7);
        }

        if (change != Change.CostOrder)
        {
            evaluation.AddCost("work", work);
        }

        if (change == Change.EmptyCost)
        {
            evaluation.AddCost("stone", 0);
        }
    }

    private static PlanEvaluation Evaluate(FakePlan plan, IWorldReaders world)
    {
        var result = new PlanEvaluation();
        new FakeRoadEvaluator().Evaluate(in plan, world, result);
        return result;
    }

    private static string Describe(PlanEvaluation evaluation)
    {
        var parts = evaluation.Parts.Select(part => $"{part.Class}:{string.Join(",", part.Reasons.Select(Text))}");
        var notes = evaluation.Notes.Select(Text);
        var costs = evaluation.Costs.Select(cost => $"{cost.ItemId}={cost.Amount}");

        return $"{string.Join(";", parts)}|{string.Join(";", notes)}|{string.Join(";", costs)}";
    }

    private static string Text(PlanReason reason) => $"{reason.Code}({string.Join(",", reason.Parameters)})";
}

internal readonly record struct FakePlan(int FirstCell, int Cells);

internal interface IFakeCellReaders : IWorldReaders
{
    // The fake plans read cells only.
    IRoadNetworkReader IWorldReaders.Roads => throw new NotSupportedException();

    TheGrass.Simulation.World.Terrain.ITerrainReader IWorldReaders.Terrain => throw new NotSupportedException();

    bool IsBlocked(int cell);
}

// One part per cell of the plan; a blocked cell is not buildable and costs nothing.
internal sealed class FakeRoadEvaluator : IPlanEvaluator<FakePlan>
{
    public void Evaluate(in FakePlan plan, IWorldReaders world, PlanEvaluation result)
    {
        var cells = (IFakeCellReaders)world;
        for (var cell = plan.FirstCell; cell < plan.FirstCell + plan.Cells; cell++)
        {
            if (cells.IsBlocked(cell))
            {
                result.AddPart(PlanPartClass.NotBuildable, new PlanReason("occupied", cell));
            }
            else
            {
                result.AddPart(PlanPartClass.Buildable);
                result.AddCost("work", 10);
            }
        }
    }
}

// Stands for the readers of a capture: its own copy of what the state held.
internal sealed class FakeCapture(ImmutableHashSet<int> blockedCells) : IFakeCellReaders
{
    public bool IsBlocked(int cell) => blockedCells.Contains(cell);
}

internal sealed class FakeRoadState(IEnumerable<int> blockedCells) : IFakeCellReaders, IHashableState
{
    private readonly SortedSet<int> _blocked = new(blockedCells);

    public List<int> BuiltCells { get; } = [];

    public string SystemId => "roads";

    public bool IsBlocked(int cell) => _blocked.Contains(cell);

    public void Block(int cell) => _blocked.Add(cell);

    public FakeCapture Capture() => new([.. _blocked]);

    public void WriteState(ICanonicalWriter writer)
    {
        writer.WriteCount(_blocked.Count);
        foreach (var cell in _blocked)
        {
            writer.Write(cell);
        }

        writer.WriteCount(BuiltCells.Count);
        foreach (var cell in BuiltCells)
        {
            writer.Write(cell);
        }
    }
}

internal readonly record struct BuildFakeRoad(FakePlan Plan, PlanFingerprint Seen) : ICommand<FakeRoadState>;

internal sealed class FakeRoadHandler(FakeRoadState state) : ICommandHandler<BuildFakeRoad>
{
    private static readonly ReasonCode ResultHasChanged = new(1);

    public List<bool> Answers { get; } = [];

    public CommandResult Validate(in BuildFakeRoad command, in CommandContext context)
    {
        var evaluation = new PlanEvaluation();
        var plan = command.Plan;
        new FakeRoadEvaluator().Evaluate(in plan, state, evaluation);

        var matches = command.Seen.Matches(evaluation.Fingerprint());
        Answers.Add(matches);
        return new CommandResult(matches, matches ? ReasonCode.None : ResultHasChanged);
    }

    public long Apply(in BuildFakeRoad command, in CommandContext context)
    {
        state.BuiltCells.AddRange(Enumerable.Range(command.Plan.FirstCell, command.Plan.Cells));
        return command.Plan.Cells;
    }
}

internal sealed class FakeRoadGame
{
    private const long AnyStep = 12;

    private readonly CommandQueue _queue;

    public FakeRoadGame()
    {
        var types = new CommandTypeRegistry();
        types.Register<BuildFakeRoad, FakeRoadState>(
            new CommandDeclaration("roads.build_fake", 1, ApplyStage.General, [CommandOrigin.System]),
            (in BuildFakeRoad _) => null);
        _queue = new CommandQueue(types, new EmitterTable(["roads"], []));
        Handler = new FakeRoadHandler(State);
        _queue.RegisterHandler(Handler);
    }

    public FakeRoadState State { get; } = new([]);

    public FakeRoadHandler Handler { get; }

    public void Send(FakePlan plan, PlanFingerprint seen)
    {
        _queue.SinkForSystem("roads").Emit(new BuildFakeRoad(plan, seen));
        _queue.ApplyPending(AnyStep);
    }
}

// An evaluator receives and keeps only reading interfaces: IWorldReaders or an interface named I...Reader(s)
// without setters or events. Its static fields can only be constants or read-only.
internal static class EvaluatorRules
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private const BindingFlags Declared = Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    public static bool IsEvaluator(Type type) =>
        !type.IsInterface && type.GetInterfaces()
            .Any(parent => parent.IsGenericType && parent.GetGenericTypeDefinition() == typeof(IPlanEvaluator<>));

    public static IEnumerable<string> Violations(Type evaluator)
    {
        var received = evaluator.GetConstructors(Instance)
            .SelectMany(constructor => constructor.GetParameters())
            .Where(parameter => !IsReadingInterface(parameter.ParameterType))
            .Select(parameter => $"{evaluator.Name} receives {parameter.ParameterType.Name}");

        var kept = Hierarchy(evaluator)
            .SelectMany(type => type.GetFields(Declared))
            .Where(field => !IsAllowed(field))
            .Select(field => $"{evaluator.Name} keeps {field.Name}");

        return received.Concat(kept);
    }

    private static IEnumerable<Type> Hierarchy(Type type)
    {
        for (var current = type; current != typeof(object) && current is not null; current = current.BaseType)
        {
            yield return current;
        }
    }

    private static bool IsAllowed(FieldInfo field) =>
        field.IsStatic ? field.IsLiteral || field.IsInitOnly : IsReadingInterface(field.FieldType);

    private static bool IsReadingInterface(Type type) =>
        type.IsInterface
        && (type.Name.EndsWith("Reader", StringComparison.Ordinal)
            || type.Name.EndsWith("Readers", StringComparison.Ordinal))
        && !type.GetInterfaces().Append(type).Any(CanWrite);

    private static bool CanWrite(Type type) =>
        type.GetEvents().Length > 0 || type.GetProperties().Any(property => property.CanWrite);
}

internal interface IFakeLimitReader
{
    int MaxCells { get; }
}

internal interface IFakeStore
{
    int Count { get; }
}

internal interface ISettableReader
{
    int Count { get; set; }
}

internal abstract class FakeEvaluatorFixture : IPlanEvaluator<FakePlan>
{
    public void Evaluate(in FakePlan plan, IWorldReaders world, PlanEvaluation result)
    {
    }
}

internal sealed class ReaderInjectedEvaluator(IFakeLimitReader limits) : FakeEvaluatorFixture
{
    private const int Minimum = 1;

    private static readonly string Code = "too_long";

    public string Describe() => $"{Code} {Minimum} {limits.MaxCells}";
}

internal sealed class StateInjectedEvaluator(FakeRoadState state) : FakeEvaluatorFixture
{
    public int Built() => state.BuiltCells.Count;
}

internal sealed class WritableInterfaceEvaluator(IFakeStore store) : FakeEvaluatorFixture
{
    public int Stored() => store.Count;
}

internal sealed class SettableReaderEvaluator(ISettableReader reader) : FakeEvaluatorFixture
{
    public int Read() => reader.Count;
}

internal sealed class MutableStaticEvaluator : FakeEvaluatorFixture
{
    private static int _calls;

    public static int Count() => ++_calls;
}

internal abstract class StatefulBaseEvaluator : FakeEvaluatorFixture
{
    private int _calls;

    public int Count() => ++_calls;
}

internal sealed class DerivedStatefulEvaluator : StatefulBaseEvaluator;
