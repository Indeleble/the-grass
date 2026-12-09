using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandAtomicityTests
{
    private const long StepK = 40;
    private const int SeedPerPlot = 5;
    private const int FreePlot = 1;
    private const int OtherFreePlot = 2;
    private const int ThirdFreePlot = 3;
    private const int TakenPlot = 9;
    private static readonly ReasonCode PlotTaken = new(1);
    private static readonly ReasonCode NotEnoughSeed = new(2);

    [Theory]
    [InlineData(TakenPlot, SeedPerPlot, 1)]
    [InlineData(FreePlot, SeedPerPlot - 1, 2)]
    [InlineData(FreePlot, 0, 2)]
    public void Plant_WhenItsOwnCheckOrTheLedgersFails_ChangesNeitherState(int plot, int seed, int reason)
    {
        var farm = new FakeFarm(seed);
        var ticket = farm.Planner.Emit(new Plant(plot));

        farm.Queue.ApplyPending(StepK);

        Assert.True(farm.Queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.Equal(new CommandOutcome(ticket, false, new ReasonCode(reason), 0), outcome);
        Assert.Equal([TakenPlot], farm.Planted);
        Assert.Equal(seed, farm.Stock.Seed);
    }

    [Fact]
    public void Plant_WhenBothChecksPass_ChangesBothStatesInTheSameApplication()
    {
        var farm = new FakeFarm(SeedPerPlot);
        farm.Planner.Emit(new Plant(FreePlot));

        farm.Queue.ApplyPending(StepK);

        Assert.Equal([TakenPlot, FreePlot], farm.Planted);
        Assert.Equal(0, farm.Stock.Seed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void PlantPlan_WithOneInvalidElement_IsRejectedWholeAndAppliesNone(int invalidAt)
    {
        var farm = new FakeFarm(10 * SeedPerPlot);
        var plots = ImmutableArray.Create(FreePlot, OtherFreePlot, ThirdFreePlot).SetItem(invalidAt, TakenPlot);
        var ticket = farm.Planner.Emit(new PlantPlan(plots));

        farm.Queue.ApplyPending(StepK);

        Assert.True(farm.Queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.Equal(new CommandOutcome(ticket, false, PlotTaken, 0), outcome);
        Assert.Equal([TakenPlot], farm.Planted);
        Assert.Equal(10 * SeedPerPlot, farm.Stock.Seed);
    }

    [Fact]
    public void PlantPlan_WithSeedForOnlyPartOfIt_IsRejectedWholeAndAppliesNone()
    {
        var farm = new FakeFarm((3 * SeedPerPlot) - 1);
        var ticket = farm.Planner.Emit(new PlantPlan([FreePlot, OtherFreePlot, ThirdFreePlot]));

        farm.Queue.ApplyPending(StepK);

        Assert.True(farm.Queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.Equal(new CommandOutcome(ticket, false, NotEnoughSeed, 0), outcome);
        Assert.Equal([TakenPlot], farm.Planted);
        Assert.Equal((3 * SeedPerPlot) - 1, farm.Stock.Seed);
    }

    [Fact]
    public void Plant_EffectNotNeededAtOnce_LeavesAsASystemCommandAndAppliesInTheNextStep()
    {
        var farm = new FakeFarm(SeedPerPlot);
        farm.Queue.PlayerInbox.Submit(new Plant(FreePlot));

        farm.Queue.ApplyPending(StepK);

        Assert.Equal([TakenPlot, FreePlot], farm.Planted);
        Assert.Empty(farm.Surveys);

        farm.Queue.ApplyPending(StepK + 1);

        var survey = Assert.Single(farm.Surveys);
        Assert.Equal(CommandOrigin.System, survey.Key.Origin);
        Assert.Equal(StepK + 1, survey.Key.Step);
        Assert.Equal(FreePlot, survey.Plot);
    }

    [Fact]
    public void Emit_WithAnUnsetArray_ThrowsAndLeavesNothingQueuedNorSpendsASequence()
    {
        var farm = new FakeFarm(SeedPerPlot);

        var thrown = Assert.Throws<ArgumentException>(() => farm.Planner.Emit(new PlantPlan(default)));
        var next = farm.Planner.Emit(new Plant(FreePlot));
        farm.Queue.ApplyPending(StepK);

        Assert.Contains("fields.plant_plan", thrown.Message, StringComparison.Ordinal);
        Assert.Equal(1L, next.Sequence);
        Assert.Equal([TakenPlot, FreePlot], farm.Planted);
    }

    [Fact]
    public void Emit_WithAnUnsetArrayAfterASetOne_Throws()
    {
        var farm = new FakeFarm(SeedPerPlot);

        Assert.Throws<ArgumentException>(
            () => farm.Planner.Emit(new SwapPlots([FreePlot], default)));
    }

    [Fact]
    public void Emit_WithAnUnsetArray_NeverHandsItToTheShapeCheckOfTheType()
    {
        var farm = new FakeFarm(SeedPerPlot);

        // The check of this type reads the length, which throws a different exception on an unset array.
        Assert.Throws<ArgumentException>(() => farm.Planner.Emit(new FilledPlan(default)));
    }

    [Fact]
    public void Submit_WithAnUnsetArray_ThrowsAndQueuesNothing()
    {
        var farm = new FakeFarm(SeedPerPlot);

        Assert.Throws<ArgumentException>(() => farm.Queue.PlayerInbox.Submit(new PlantPlan(default)));

        Assert.Equal(0, farm.Queue.PlayerInbox.QueuedCount);
    }

    [Fact]
    public void Emit_WithAnEmptyArray_IsLeftToTheType()
    {
        var farm = new FakeFarm(SeedPerPlot);

        var ticket = farm.Planner.Emit(new PlantPlan([]));
        Assert.Throws<ArgumentException>(() => farm.Planner.Emit(new FilledPlan([])));
        farm.Queue.ApplyPending(StepK);

        Assert.True(farm.Queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.True(outcome.Applied);
    }

    private interface IStockLedger : IOwnerWriteAccess
    {
        bool CanConsume(int amount);

        void ApplyConsume(int amount);
    }

    private sealed class FakeFields;

    private readonly record struct Plant(int Plot) : ICommand<FakeFields>;

    private readonly record struct PlantPlan(ImmutableArray<int> Plots) : ICommand<FakeFields>;

    private readonly record struct SwapPlots(ImmutableArray<int> From, ImmutableArray<int> To)
        : ICommand<FakeFields>;

    private readonly record struct FilledPlan(ImmutableArray<int> Plots) : ICommand<FakeFields>;

    private readonly record struct Survey(int Plot) : ICommand<FakeFields>;

    private sealed class FakeStock(int seed) : IStockLedger
    {
        public int Seed { get; private set; } = seed;

        public bool CanConsume(int amount) => amount <= Seed;

        public void ApplyConsume(int amount) => Seed -= amount;
    }

    private sealed class FieldsHandler(IStockLedger ledger, ICommandSink sink, List<int> planted) :
        ICommandHandler<Plant>,
        ICommandHandler<PlantPlan>
    {
        public CommandResult Validate(in Plant command, in CommandContext context) =>
            Check([command.Plot]);

        public long Apply(in Plant command, in CommandContext context)
        {
            ledger.ApplyConsume(SeedPerPlot);
            planted.Add(command.Plot);
            sink.Emit(new Survey(command.Plot));
            return 0;
        }

        public CommandResult Validate(in PlantPlan command, in CommandContext context) =>
            Check(command.Plots.AsSpan());

        public long Apply(in PlantPlan command, in CommandContext context)
        {
            ledger.ApplyConsume(SeedPerPlot * command.Plots.Length);
            planted.AddRange(command.Plots);
            return 0;
        }

        private CommandResult Check(ReadOnlySpan<int> plots)
        {
            foreach (var plot in plots)
            {
                if (planted.Contains(plot))
                {
                    return new CommandResult(false, PlotTaken);
                }
            }

            return ledger.CanConsume(SeedPerPlot * plots.Length)
                ? new CommandResult(true, ReasonCode.None)
                : new CommandResult(false, NotEnoughSeed);
        }
    }

    private sealed class FakeFarm :
        ICommandHandler<SwapPlots>,
        ICommandHandler<FilledPlan>,
        ICommandHandler<Survey>
    {
        public FakeFarm(int seed)
        {
            var types = new CommandTypeRegistry();
            Declare<Plant>(types, "fields.plant", _ => null);
            Declare<PlantPlan>(types, "fields.plant_plan", _ => null);
            Declare<SwapPlots>(types, "fields.swap_plots", _ => null);
            Declare<FilledPlan>(
                types, "fields.filled_plan", command => command.Plots.Length == 0 ? "no plots" : null);
            Declare<Survey>(types, "surveys.survey_plot", _ => null);
            types.Close();

            Queue = new CommandQueue(types, new EmitterTable(["fields", "planner"], []));
            Stock = new FakeStock(seed);
            var fields = new FieldsHandler(Stock, Queue.SinkForSystem("fields"), Planted);
            Queue.RegisterHandler<Plant>(fields);
            Queue.RegisterHandler<PlantPlan>(fields);
            Queue.RegisterHandler<SwapPlots>(this);
            Queue.RegisterHandler<FilledPlan>(this);
            Queue.RegisterHandler<Survey>(this);
        }

        public CommandQueue Queue { get; }

        public FakeStock Stock { get; }

        public List<int> Planted { get; } = [TakenPlot];

        public List<(int Plot, CommandKey Key)> Surveys { get; } = [];

        public ICommandSink Planner => Queue.SinkForSystem("planner");

        public CommandResult Validate(in SwapPlots command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in SwapPlots command, in CommandContext context) => 0;

        public CommandResult Validate(in FilledPlan command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in FilledPlan command, in CommandContext context) => 0;

        public CommandResult Validate(in Survey command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Survey command, in CommandContext context)
        {
            Surveys.Add((command.Plot, context.Key));
            return 0;
        }

        private static void Declare<TCommand>(
            CommandTypeRegistry types, string textId, Func<TCommand, string?> flawOf)
            where TCommand : struct, ICommand<FakeFields> =>
            types.Register<TCommand, FakeFields>(
                new CommandDeclaration(textId, 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System]),
                (in TCommand command) => flawOf(command));
    }
}
