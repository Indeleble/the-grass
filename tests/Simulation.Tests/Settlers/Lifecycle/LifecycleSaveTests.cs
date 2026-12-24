using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Guardado;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class LifecycleSaveTests
{
    private static readonly SettlerNames BaseNames = new(["Ada", "Eva"], ["Leo", "Max"], ["Ari", "Noa"]);
    private static readonly SettlerNames ModNames = new(["Nora"], ["Bo", "Leo"], ["Sky"]);

    // CA-63: sheets, pairs, pregnancies, widowhood, last births and the next id come back identical.
    [Fact]
    public void ExportThenImport_GivesTheSameStateAndHash()
    {
        var original = World.Populated();
        var target = new World(BaseNames);

        SavableStateRoundTrip.Check(
            original.State, target.State, _ => original.Founder(Sex.Female, 0), new CauseContext());

        Assert.Equal(original.Settlers.Count - 1, target.Settlers.Count);
        for (var value = 1; value <= target.Settlers.Count; value++)
        {
            var id = new SettlerId(value);
            Assert.Equal(original.Settlers.Get(id), target.Settlers.Get(id));
            Assert.Equal(original.Pregnancies.TryGet(id, out var pregnancy), target.Pregnancies.TryGet(id, out var loaded));
            Assert.Equal(pregnancy, loaded);
            Assert.Equal(original.Pregnancies.TryGetLastBirth(id, out var birth), target.Pregnancies.TryGetLastBirth(id, out var other));
            Assert.Equal(birth, other);
        }

        Assert.Equal(target.Settlers.Count - 1, target.Settlers.LivingIds.Length);
        Assert.Equal(new SettlerId(target.Settlers.Count + 1), target.Founder(Sex.Male, 0));
    }

    [Fact]
    public void StateVersion_IsBornAsOne()
    {
        var world = new World(BaseNames);

        Assert.Equal(1, world.State.StateVersion);
        Assert.Equal("settlers.lifecycle", world.State.SystemId);
    }

    // CA-90: a mod that changes the lists does not rename anyone, nor does the hash of the load change.
    [Fact]
    public void Import_WithOtherNameLists_KeepsSexOrientationAndName()
    {
        var original = World.Populated();
        var target = new World(ModNames);

        Load(original, target);

        for (var value = 1; value <= original.Settlers.Count; value++)
        {
            var before = original.Settlers.Get(new SettlerId(value));
            var after = target.Settlers.Get(before.Id);
            Assert.Equal(before.Sex, after.Sex);
            Assert.Equal(before.Orientation, after.Orientation);
            Assert.Equal(before.Name.List, after.Name.List);
            Assert.Equal(original.State.NameOf(before.Name), target.State.NameOf(after.Name));
        }

        Assert.Equal(SavableStateRoundTrip.Hashed(original.State), SavableStateRoundTrip.Hashed(target.State));
    }

    // CA-90: new settlers are drawn from the lists of the mod, never from the names kept by the save.
    [Fact]
    public void Import_WithOtherNameLists_LeavesTheNewDrawsToTheModLists()
    {
        var original = World.Populated();
        var target = new World(ModNames);
        Load(original, target);
        var definition = DeathRiskTests.DefinitionWith(femaleProbability: new Ratio(1, 1));
        var roller = new SettlerTraitsRoller(
            new KeyedRandom(new WorldSeed(1)), new LifecycleRollPurposes(RollPurposeRegistry.Validate(LifecycleRollPurposes.TextIds)),
            definition, ModNames);

        for (var value = target.Settlers.Count + 1; value < target.Settlers.Count + 20; value++)
        {
            var traits = roller.Roll(new SettlerId(value));
            Assert.Equal(Sex.Female, traits.Sex);
            Assert.Equal("Nora", target.State.NameOf(traits.Name));
        }
    }

    // CA-61: the table of risk is data, the end of a pregnancy is state.
    [Fact]
    public void Import_WithAnotherRiskTable_ChangesTheRiskAndKeepsTheDueDates()
    {
        var original = World.Populated();
        var target = new World(BaseNames);
        Load(original, target);
        var mother = original.Pregnancies.Mothers[0];

        Assert.True(original.Pregnancies.TryGet(mother, out var before));
        Assert.True(target.Pregnancies.TryGet(mother, out var after));
        Assert.Equal(before.DueCounter, after.DueCounter);
        var age = new Ratio(30, 1);
        var baseRisk = DeathRiskTests.RiskFor("0.003").YearlyRisk(mother, age);
        var modRisk = DeathRiskTests.RiskFor("0.5").YearlyRisk(mother, age);
        Assert.NotEqual(baseRisk, modRisk);
    }

    [Fact]
    public void Import_WithAnUnknownCause_RejectsWithTheListAndLoadsNothing()
    {
        var original = World.Populated();
        var target = new World(BaseNames);
        var context = new CauseContext { Missing = DeathCauses.WaterDeprivation };

        var error = Assert.Throws<InvalidDataException>(
            () => target.State.ImportState(Reader(original), 1, context));

        Assert.Contains(DeathCauses.WaterDeprivation, error.Message, StringComparison.Ordinal);
        Assert.Equal(0, target.Settlers.Count);
    }

    [Fact]
    public void Import_WithAnAliasForACause_UsesTheNewId()
    {
        var original = World.Populated();
        var target = new World(BaseNames);
        var context = new CauseContext();
        context.Aliases[DeathCauses.WaterDeprivation] = DeathCauses.FoodDeprivation;

        target.State.ImportState(Reader(original), 1, context);

        Assert.Equal(
            DeathCauses.CodeOf(DeathCauses.FoodDeprivation), target.Settlers.Get(new SettlerId(3)).Death.CauseCode);
    }

    [Fact]
    public void Import_OfCutOffData_RejectsAndLoadsNothing()
    {
        var bytes = SavableStateRoundTrip.Exported(World.Populated().State);
        var target = new World(BaseNames);

        Assert.Throws<InvalidDataException>(() => target.State.ImportState(
            new CanonicalReader(bytes.AsMemory(0, bytes.Length - 1)), 1, new CauseContext()));

        Assert.Equal(0, target.Settlers.Count);
        Assert.Empty(target.Pregnancies.Mothers.ToArray());
    }

    // CA-H032-1: a damaged section is rejected as a whole, never loaded in part.
    [Theory]
    [InlineData("one_way_partner")]
    [InlineData("own_partner")]
    [InlineData("dead_own_partner")]
    [InlineData("male_mother")]
    [InlineData("dead_mother")]
    [InlineData("female_father")]
    public void Import_OfSheetsThatDoNotAgree_RejectsAndLoadsNothing(string damage)
    {
        var original = new World(BaseNames);
        var woman = original.Founder(Sex.Female, -9_000);
        var man = original.Founder(Sex.Male, -9_500);
        var other = original.Founder(Sex.Female, -8_000);
        Damage(original, damage, woman, man, other);
        var target = new World(BaseNames);

        var error = Assert.Throws<InvalidDataException>(() => Load(original, target));

        Assert.Contains("life cycle section", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, target.Settlers.Count);
        Assert.Empty(target.Pregnancies.Mothers.ToArray());
    }

    // CA-H032-2: the frozen sheet of a dead partner keeps pointing at whoever has since paired again.
    [Fact]
    public void Import_WithAWidowWhoPairedAgain_Loads()
    {
        var original = new World(BaseNames);
        var woman = original.Founder(Sex.Female, -9_000);
        var first = original.Founder(Sex.Male, -9_500);
        var second = original.Founder(Sex.Male, -9_400);
        original.Pair(woman, first);
        original.Die(first);
        original.Pair(woman, second);
        var target = new World(BaseNames);

        Load(original, target);

        Assert.Equal(woman, target.Settlers.Get(first).Partner);
        Assert.Equal(second, target.Settlers.Get(woman).Partner);
    }

    private static void Damage(World world, string damage, SettlerId woman, SettlerId man, SettlerId other)
    {
        switch (damage)
        {
            case "one_way_partner":
                world.Settlers.SetPartner(woman, man);
                world.Pair(man, other);
                break;
            case "own_partner":
                world.Settlers.SetPartner(woman, woman);
                break;
            case "dead_own_partner":
                world.Settlers.SetPartner(woman, woman);
                world.Die(woman);
                break;
            case "male_mother":
                world.Pregnancies.Start(man, new Pregnancy(man, new Ratio(100, 1)));
                break;
            case "dead_mother":
                world.Pregnancies.Start(woman, new Pregnancy(man, new Ratio(100, 1)));
                world.Die(woman);
                break;
            default:
                world.Pregnancies.Start(woman, new Pregnancy(other, new Ratio(100, 1)));
                break;
        }
    }

    private static CanonicalReader Reader(World world) =>
        new(SavableStateRoundTrip.Exported(world.State));

    private static void Load(World original, World target) =>
        SavableStateRoundTrip.Load(
            target.State, SavableStateRoundTrip.Exported(original.State), 1, new CauseContext());

    internal sealed class World
    {
        public World(SettlerNames names) => State = new LifecycleSavableState(Settlers, Pregnancies, names);

        public SettlerTable Settlers { get; } = new();

        public PregnancyTable Pregnancies { get; } = new();

        public LifecycleSavableState State { get; }

        public static World Populated()
        {
            var world = new World(BaseNames);
            var mother = world.Founder(Sex.Female, -9_000);
            var father = world.Founder(Sex.Male, -9_500);
            var widowed = world.Founder(Sex.Female, -8_000);
            var child = world.Settlers.Add(new NewSettler(
                Sex.Male, Orientation.Bisexual, new NameRef(NameList.Neutral, 1), new Ratio(487, 80), mother, father));
            world.Settlers.SetPartner(mother, father);
            world.Settlers.SetPartner(father, mother);
            world.Settlers.SetPartner(widowed, child);
            world.Settlers.SetPartner(child, widowed);
            world.Settlers.MarkDeceased(
                widowed, new Death(new Ratio(1_461, 320), new Ratio(22, 1), DeathCauses.CodeOf(DeathCauses.WaterDeprivation)));
            world.Pregnancies.RecordBirth(mother, new Ratio(487, 80));
            world.Pregnancies.Start(mother, new Pregnancy(father, new Ratio(3_000, 7)));
            return world;
        }

        public void Pair(SettlerId one, SettlerId other)
        {
            Settlers.SetPartner(one, other);
            Settlers.SetPartner(other, one);
        }

        public void Die(SettlerId settler) => Settlers.MarkDeceased(
            settler, new Death(new Ratio(10, 1), new Ratio(22, 1), DeathCauses.CodeOf(DeathCauses.WaterDeprivation)));

        public SettlerId Founder(Sex sex, long birthCounter)
        {
            var list = sex == Sex.Female ? NameList.Female : NameList.Male;
            return Settlers.Add(new NewSettler(
                sex, Orientation.Heterosexual, new NameRef(list, 1), new Ratio(birthCounter, 1)));
        }
    }

    // Stands for the common reader of D11: it maps, renames by alias or rejects with the list.
    internal sealed class CauseContext : ILoadContext
    {
        public string? Missing { get; init; }

        public Dictionary<string, string> Aliases { get; } = [];

        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            Assert.Equal("death_causes", table);
            var missing = savedTextIds.Where(id => id == Missing).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidDataException($"Missing in '{table}': {string.Join(", ", missing)}.");
            }

            return savedTextIds.Select(id => DeathCauses.CodeOf(Aliases.GetValueOrDefault(id, id))).ToArray();
        }
    }
}
