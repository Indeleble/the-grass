using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The one composition root (story montaje-010a), with the content of data/.</summary>
public sealed class GameSessionTests
{
    private const int StepsPerDay = 1_440;

    // CA-MON010a-1
    [Fact]
    public void Build_ReturnsAStoppedWorldAtStepZeroThatRunsThreeDays()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Equal(0, session.World.StepCount);
        SessionFixture.Run(session, 3 * StepsPerDay);

        Assert.Equal(3 * StepsPerDay, session.World.StepCount);
    }

    [Fact]
    public void Build_ClosesTheRegistryAndGivesEveryCommandACodec()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Equal(
            [
                "lifecycle.create_founder", "lifecycle.die", "lifecycle.give_birth", "needs.set_workday",
                "resources.cancel_reservation", "resources.deliver", "resources.enter", "resources.enter_loose",
                "resources.enter_transit", "resources.leave", "resources.pick_up", "resources.release_commitment",
                "resources.remove_storage", "resources.reserve", "resources.set_storage_availability",
                "roads.build", "roads.cancel", "roads.delete_segment", "roads.dismantle", "roads.move_node",
                "roads.split_section", "terraforming.apply_segment", "terraforming.cancel", "terraforming.confirm",
                "terraforming.demolish_wall", "terraforming.empty_stockpile", "terraforming.place_stockpile",
                "terraforming.prepare_stockpile", "terraforming.release_ended_order",
                "terraforming.release_stalled_earth", "terraforming.reserve_earth", "terraforming.retire_stockpile",
                "terraforming.stockpile_receive",
            ],
            session.CommandTypes.Registrations.Select(command => command.Declaration.TextId)
                .Order(StringComparer.Ordinal));
        Assert.Throws<InvalidOperationException>(() => session.CommandTypes.Register<Extra, SettlerTable>(
            new("test.extra", 1, ApplyStage.General, [CommandOrigin.System]), (in Extra _) => null));
    }

    // CA-MON010a-1: a command without a handler would only fail when somebody sent it.
    [Fact]
    public void Build_GivesEveryCommandAHandler()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var variant = DefaultVariant(session);
        var (one, other) = (new SettlerId(1), new SettlerId(2));
        var site = new SiteId(1);
        var group = new CommitGroupId(1);

        // Sendable is checked for shape and then for a handler, and nothing is queued.
        void Sendable<TCommand>(TCommand command)
            where TCommand : struct => session.Commands.CheckSendable(CommandOrigin.System, in command);

        Sendable(new CreateFounderCommand(new Ratio(25, 1)));
        Sendable(new DieCommand(one, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
        Sendable(new GiveBirthCommand(one, other, new Ratio(1, 1)));
        session.Commands.CheckSendable(CommandOrigin.Player, new SetWorkdayCommand(1, 0, 3_600));
        Sendable(new EnterResourceCommand(default, site, variant, 1, []));
        Sendable(new EnterLooseResourceCommand(default, default, variant, 1, []));
        Sendable(new LeaveResourceCommand(default, site, variant, 1, null));
        Sendable(new ReserveCommand(site, variant, 1, ReservationMode.AllOrNothing, group));
        Sendable(new CancelReservationCommand(site, variant, 1, group));
        Sendable(new ReleaseCommitmentCommand(site, variant, 1, group));
        Sendable(new SetStorageAvailabilityCommand(site, true));
        Sendable(new PickUpResourceCommand(site, variant, 1, TransferSource.Free, default, false));
        Sendable(new DeliverResourceCommand(site, variant, 1, TransferDestination.ToNewWork()));
        Sendable(new EnterTransitResourceCommand(default, variant, 1, [], default));
        Sendable(new RemoveStorageCommand(site, [default]));
    }

    // CA-MON010a-2
    [Fact]
    public void RequireCodecs_WithOneMissing_ThrowsNamingTheCommand()
    {
        var types = new CommandTypeRegistry();
        types.Register<SetWorkdayCommand, DayScheduleBook>(
            SetWorkdayCommand.Declaration, SetWorkdayCommand.CheckShape);

        var error = Assert.Throws<InvalidOperationException>(
            () => SessionCommands.RequireCodecs(types, new CommandCodecs(types)));

        Assert.Contains("'needs.set_workday'", error.Message, StringComparison.Ordinal);
    }

    // CA-MON010a-2
    [Fact]
    public void RequireSavable_WithATableThatIsNotWrapped_ThrowsNamingTheSystem()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => SessionStates.RequireSavable([new SettlerTable()]));

        Assert.Contains("'settlers.lifecycle'", error.Message, StringComparison.Ordinal);
    }

    // CA-MON010a-2
    [Fact]
    public void RequireAudit_WithoutItsProcess_ThrowsNamingTheAudit()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var resources = session.World.SavableStates().OfType<ResourceState>().Single();
        var others = session.Processes.Where(process => process.Descriptor.Id != "resources.audit").ToArray();

        SessionProcesses.RequireAudit([resources], session.Processes);
        var error = Assert.Throws<InvalidOperationException>(
            () => SessionProcesses.RequireAudit([resources], others));

        Assert.Contains("conservation audit", error.Message, StringComparison.Ordinal);
    }

    // CA-MON010a-2: an audit of other sites is no audit of these.
    [Fact]
    public void RequireAudit_WithTheAuditOfOtherSites_Throws()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var resources = session.World.SavableStates().OfType<ResourceState>().Single();
        var elsewhere = new ConservationCheck(new ResourceSites(new NoAudit()));

        Assert.Throws<InvalidOperationException>(
            () => SessionProcesses.RequireAudit([resources], [elsewhere]));
    }

    // CA-MON010a-4
    [Fact]
    public void Seed_AloneDecidesTheRollsOfARegisteredPurpose()
    {
        static ulong Roll(GameSession session) =>
            session.Random.Bits(new RollKey(session.Purposes.Get(GameRollPurposes.Founder), 3));

        var first = Roll(GameSession.Build(SessionFixture.Request("one")));

        Assert.Equal(first, Roll(GameSession.Build(SessionFixture.Request("one"))));
        Assert.NotEqual(first, Roll(GameSession.Build(SessionFixture.Request("another"))));
    }

    // CA-MON010a-4
    [Fact]
    public void ADayWithSettlers_OfTheSameSeedAndCommands_GivesTheSameHash()
    {
        var first = PlayADay(new OrderAsGiven());
        var second = PlayADay(new OrderAsGiven());

        Assert.Equal(first, second);
    }

    // CA-MON010a-5
    [Fact]
    public void ADayWithSettlers_RegisteredInAnotherOrder_GivesTheSameHash()
    {
        var first = PlayADay(new OrderAsGiven());
        var second = PlayADay(new OrderReversed());

        Assert.Equal(first, second);
    }

    // CA-MON010a-6
    [Fact]
    public void AbsentSystems_ListsEveryNeutralThatIsMounted()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Equal(
            [
                "alerts", "attributes", "buildings", "campsite", "climate", "founders", "health", "logistics",
                "needs_resources_bridge", "needs_water_source", "settler_transport", "soil",
                "soil_moisture", "storage", "vegetation", "work",
            ],
            session.AbsentSystems);
        Assert.Empty(session.Mods);
    }

    // CA-MON025-2
    [Fact]
    public void ARealExtraDeathRisk_ReachesTheRiskOfDeath()
    {
        var request = SessionFixture.Request();
        var session = GameSession.Build(
            request with { Ports = request.Ports with { ExtraDeathRisk = new HalfRisk() } });

        Assert.Equal(new Ratio(1, 2), session.Health.ExtraYearlyRisk(new SettlerId(1)));
    }

    // CA-MON025-3
    [Fact]
    public void ARealSupply_TakesWhatIsConsumedThatIsNotWater()
    {
        var supply = new RecordingSupply();
        var request = SessionFixture.Request();
        var session = GameSession.Build(request with { Ports = request.Ports with { Supply = supply } });
        var needs = SessionBase.TableOf<NeedsDefinition>(SessionFixture.Content).Get(0);
        var food = needs.Needs.First(need => need.TextId == "food");
        var meal = new NeedConsumption(new SettlerId(1), food.Id, new Ratio(1, 1));

        session.Needs.Parts.Water.Consume(meal);

        Assert.Equal([meal], supply.Consumed);
    }

    // CA-MON026-2, mounted: everybody dies of thirst in the step that closes the fourth day, so nobody pairs in it.
    [Trait("Category", "Slow")]
    [Fact]
    public void ADayClosedInTheStepOfADeathByThirst_PairsNobodyWhoIsDying()
    {
        // Enough founders for some to pair on any one day, at the rate of data/.
        const int Settlers = 400;
        const long CloseStep = 5_400;
        const long FirstThirstyStep = CloseStep - 4_320;
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.CreateSettlers(session, Settlers);
        var needs = SessionBase.TableOf<NeedsDefinition>(SessionFixture.Content).Get(0);
        var water = needs.Needs.First(need => need.TextId == "water").Id;
        var runner = new InlineSimulationRunner(session.World);

        // The founders only exist once the first step has applied their commands.
        int Paired() => Enumerable.Range(1, session.Settlers.Count)
            .Count(id => session.Settlers.Get(new SettlerId(id)).Partner != default);

        var pairedBefore = 0;
        while (session.World.StepCount < CloseStep)
        {
            var step = session.World.StepCount + 1;
            foreach (var id in session.Settlers.LivingIds)
            {
                var levels = session.Needs.Parts.Levels.LevelsOf(id);
                foreach (var need in needs.Needs.Where(need => need.Kind == NeedKind.Level))
                {
                    levels[need.Id] = step >= FirstThirstyStep && need.Id == water
                        ? new Ratio(0, 1)
                        : new Ratio(100, 1);
                }
            }

            pairedBefore = Paired();
            runner.Authorize(step);
            runner.TryTakeResult(out _);
        }

        Assert.Equal(Settlers, session.Settlers.AliveCount);
        Assert.Equal(pairedBefore, Paired());
        SessionFixture.Run(session, 1);
        Assert.Equal(0, session.Settlers.AliveCount);
    }

    // CA-MON010a-6: the neutrals of attributes and work are processes, which the ports do not see.
    [Fact]
    public void AbsentSystems_WithoutTheNeutralProcesses_NoLongerListsThem()
    {
        var absent = SessionProcesses.AbsentSystems(new SessionPorts(), []);

        Assert.DoesNotContain("attributes", absent);
        Assert.DoesNotContain("work", absent);
        Assert.Contains("storage", absent);
    }

    // CA-MON010a-6
    [Fact]
    public void AModThatFails_IsKeptInTheFailures()
    {
        var mod = ScriptedMod.Loaded(
            "broken", setup => setup.Subscribe(Announcement.Step, _ => throw new InvalidOperationException()));
        var session = GameSession.Build(SessionFixture.Request(mods: mod));

        SessionFixture.Run(session, 2);

        Assert.Equal([new ModFailure("broken", 1), new ModFailure("broken", 1)], session.ModFailures);
        Assert.Equal(["broken"], session.Mods.Select(loaded => loaded.Id));
    }

    // CA-MON010a-7
    [Fact]
    public void Build_RegistersTheStatesByTheirWrappersAndSavesAtStepZero()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Equal(
            [
                "commands", "game.status", "loop.clock", "loop.deferred_day", "resources", "roads.network",
                "settlers.lifecycle", "settlers.needs", "vegetation.herbaceous", "water", "world.terraforming.outcrops",
                "world.terraforming.sheet_requests", "world.terraforming.stockpiles",
                "world.terraforming.work_orders", "world.terrain",
            ],
            session.World.SavableStates().Select(state => state.SystemId));
        Assert.NotNull(session.Saves.RequestSave(SaveMode.Frozen).Sections);
    }

    // CA-MON010a-8
    [Fact]
    public void AModCommandThatNamesNothing_IsRefusedAndTheGameGoesOn()
    {
        var refusals = new List<Exception>();
        GameSession? session = null;
        var mod = ScriptedMod.Loaded("test", setup => setup.Subscribe(
            Announcement.Step,
            _ =>
            {
                var variant = new LotVariant(9_999, [], default);
                try
                {
                    session!.ModHost.BridgeOf("test").Emit(
                        new EnterResourceCommand(default, new SiteId(1), variant, 1, []));
                }
                catch (ArgumentException refusal)
                {
                    refusals.Add(refusal);
                }
            }));
        session = GameSession.Build(SessionFixture.Request(mods: mod));
        var without = GameSession.Build(SessionFixture.Request(mods: ScriptedMod.Loaded("test", _ => { })));

        SessionFixture.Run(session, 2);
        SessionFixture.Run(without, 2);

        Assert.Equal(2, refusals.Count);
        Assert.Empty(session.ModFailures);
        Assert.Equal(without.World.ComputeHash().Total, session.World.ComputeHash().Total);
        Assert.NotNull(session.Saves.RequestSave(SaveMode.Frozen).Sections);
    }

    // CA-MON010a-9
    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void Build_StartsTheModsAtTheStepsOfTheRequest(long completedSteps)
    {
        long? seen = null;
        var mod = ScriptedMod.Loaded("test", setup =>
        {
            seen = setup.Context.Time.CurrentStep;
            setup.RegisterSaveHook(new OneByteState());
        });
        var request = SessionFixture.Request(mods: mod);
        if (completedSteps > 0)
        {
            request = request with { CompletedSteps = completedSteps };
        }

        var session = GameSession.Build(request);

        Assert.Equal(completedSteps, seen);
        Assert.Contains("mod:test", session.World.SavableStates().Select(state => state.SystemId));
    }

    // The first resource of the content, with the first value of each discrete attribute.
    private static LotVariant DefaultVariant(GameSession session)
    {
        var resources = SessionBase.TableOf<ResourceDefinition>(SessionFixture.Content);
        var discrete = resources.Get(0).Attributes.OfType<DiscreteAttributeDefinition>().Select(_ => 0);
        return new LotVariant(0, [.. discrete], []);
    }

    private static ulong PlayADay(IRegistrationOrder order)
    {
        var session = GameSession.Build(SessionFixture.Request(), order);
        SessionFixture.CreateSettlers(session, 6);
        SessionFixture.Run(session, StepsPerDay);

        Assert.Equal(6, session.Settlers.AliveCount);
        return session.World.ComputeHash().Total;
    }

    private readonly record struct Extra(long Value) : ICommand<SettlerTable>;

    private sealed class HalfRisk : IExtraDeathRisk
    {
        public Ratio ExtraYearlyRisk(SettlerId settler) => new(1, 2);
    }

    private sealed class RecordingSupply : INeedSupply
    {
        public List<NeedConsumption> Consumed { get; } = [];

        public void Consume(in NeedConsumption consumption) => Consumed.Add(consumption);

        public void Burn(in FuelBurn burn)
        {
        }
    }

    private sealed class OrderAsGiven : IRegistrationOrder
    {
        public void Reorder<T>(List<T> items)
        {
        }
    }

    private sealed class OrderReversed : IRegistrationOrder
    {
        public void Reorder<T>(List<T> items) => items.Reverse();
    }

    private sealed class NoAudit : IResourceAudit
    {
        public void Entered(LotVariant variant, long quantity)
        {
        }

        public void Left(LotVariant variant, long quantity)
        {
        }

        public void Restart(IEnumerable<Lot> held)
        {
        }

        public IReadOnlyList<ConservationViolation> Check(ResourceSites sites) => [];
    }
}
