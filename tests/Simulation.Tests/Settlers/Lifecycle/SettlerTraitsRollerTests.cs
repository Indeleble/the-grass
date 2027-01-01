using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class SettlerTraitsRollerTests
{
    private const ulong Seed = 1;
    private const int Settlers = 10_000;

    private static readonly RollPurposeRegistry Registry = RollPurposeRegistry.Validate(LifecycleRollPurposes.TextIds);

    private static readonly SettlerNames Names = new(
        ["Ana", "Rosa", "Lucia"], ["Juan", "Pedro", "Luis", "Mateo"], ["Sol", "Alba", "Rio", "Luna", "Mar"]);

    [Fact]
    public void Roll_TenThousandSettlers_FollowTheConfiguredFrequencies()
    {
        var roller = RollerWith("0.5", "90", "5", "5");

        var traits = RollIds(roller, Settlers);

        AssertBetween(traits.Count(t => t.Sex == Sex.Female), 4850, 5150);
        AssertBetween(traits.Count(t => t.Orientation == Orientation.Heterosexual), 8900, 9100);
        AssertBetween(traits.Count(t => t.Orientation == Orientation.Homosexual), 430, 570);
        AssertBetween(traits.Count(t => t.Orientation == Orientation.Bisexual), 430, 570);
    }

    [Fact]
    public void Roll_TwoRunsWithTheSameSeed_GiveTheSameTraits()
    {
        Assert.Equal(
            RollIds(RollerWith("0.5", "90", "5", "5"), 500),
            RollIds(RollerWith("0.5", "90", "5", "5"), 500));
    }

    [Fact]
    public void Roll_AnotherSeed_GivesOtherTraits()
    {
        Assert.NotEqual(
            RollIds(RollerWith("0.5", "90", "5", "5"), 500),
            RollIds(RollerWith("0.5", "90", "5", "5", seed: 2), 500));
    }

    [Fact]
    public void Roll_AllSixCombinations_TakeTheNameFromTheListThatCorresponds()
    {
        var roller = RollerWith("0.5", "1", "1", "1");

        var traits = RollIds(roller, 600);

        var combinations = traits.Select(t => (t.Sex, t.Orientation)).Distinct().ToList();
        Assert.Equal(6, combinations.Count);
        foreach (var trait in traits)
        {
            Assert.Equal(ExpectedList(trait.Sex, trait.Orientation), trait.Name.List);
            Assert.InRange(trait.Name.Index, 0, ListSize(trait.Name.List) - 1);
        }
    }

    [Fact]
    public void Roll_TheSexAndTheNameUseTheirOwnKeys()
    {
        var random = new KeyedRandom(new WorldSeed(Seed));
        var roller = RollerWith("0.5", "1", "0", "0");
        var purposes = new LifecycleRollPurposes(Registry);

        for (var id = 1L; id <= 50; id++)
        {
            var traits = roller.Roll(new SettlerId(id));
            var isFemale = random.Chance(new RollKey(purposes.ForSex, (ulong)id), 1, 2);
            var nameIndex = random.Below(new RollKey(purposes.ForName, (ulong)id), (ulong)ListSize(traits.Name.List));

            Assert.Equal(isFemale ? Sex.Female : Sex.Male, traits.Sex);
            Assert.Equal((int)nameIndex, traits.Name.Index);
        }
    }

    [Theory]
    [InlineData("0", Sex.Male)]
    [InlineData("1", Sex.Female)]
    public void Roll_FemaleProbabilityAtAnEdge_GivesOnlyThatSex(string probability, Sex expected)
    {
        var traits = RollIds(RollerWith(probability, "90", "5", "5"), 500);

        Assert.All(traits, trait => Assert.Equal(expected, trait.Sex));
    }

    [Theory]
    [InlineData("0", "1", "1", Orientation.Heterosexual)]
    [InlineData("1", "0", "1", Orientation.Homosexual)]
    [InlineData("1", "1", "0", Orientation.Bisexual)]
    public void Roll_AWeightOfZero_IsNeverDrawn(string hetero, string homo, string bi, Orientation never)
    {
        var traits = RollIds(RollerWith("0.5", hetero, homo, bi), 1000);

        Assert.DoesNotContain(traits, trait => trait.Orientation == never);
    }

    [Fact]
    public void Roll_OnlyOneWeightAbove0_GivesThatOrientation()
    {
        var traits = RollIds(RollerWith("0.5", "0", "0", "3"), 200);

        Assert.All(traits, trait => Assert.Equal(Orientation.Bisexual, trait.Orientation));
    }

    [Fact]
    public void Roll_InAnotherOrder_GivesTheSameTraitsToEachId()
    {
        var roller = RollerWith("0.5", "90", "5", "5");
        var first = new SettlerId(1);
        var second = new SettlerId(2);

        var forward = (roller.Roll(first), roller.Roll(second));
        var backward = (roller.Roll(second), roller.Roll(first));

        Assert.Equal(forward.Item1, backward.Item2);
        Assert.Equal(forward.Item2, backward.Item1);
    }

    [Fact]
    public void Purposes_AreDeclaredOnceWithTheirExactTexts()
    {
        Assert.Equal(["lifecycle.sex", "lifecycle.orientation", "lifecycle.name"], LifecycleRollPurposes.TextIds);
        var purposes = new LifecycleRollPurposes(Registry);
        Assert.Equal(3, new[] { purposes.ForSex, purposes.ForOrientation, purposes.ForName }.Distinct().Count());
    }

    private static SettlerTraitsRoller RollerWith(
        string femaleProbability, string hetero, string homo, string bi, ulong seed = Seed) =>
        new(
            new KeyedRandom(new WorldSeed(seed)),
            new LifecycleRollPurposes(Registry),
            Definition(femaleProbability, hetero, homo, bi),
            Names);

    private static LifecycleDefinition Definition(string femaleProbability, string hetero, string homo, string bi) =>
        new(
            Stages: [],
            ChildhoodEndAgeYears: default,
            AdolescenceEndAgeYears: default,
            MortalityByAge: [],
            Health: new HealthRisk(default, default, default, default),
            DeprivationRiskFactor: default,
            Pairs: new PairRules(default, default, default, default),
            Conception: new ConceptionRules(default, default, default),
            FemaleFertilityByAge: [],
            MaleFertilityByAge: [],
            FemaleProbability: Ratio.ParseDecimal(femaleProbability),
            Orientation: new OrientationWeights(
                Ratio.ParseDecimal(hetero), Ratio.ParseDecimal(homo), Ratio.ParseDecimal(bi)),
            Funerary: new FuneraryRules(default, []), MortalityFreeUntilAgeYears: default);

    private static List<SettlerTraits> RollIds(SettlerTraitsRoller roller, int count) =>
        Enumerable.Range(1, count).Select(id => roller.Roll(new SettlerId(id))).ToList();

    private static NameList ExpectedList(Sex sex, Orientation orientation) =>
        orientation != Orientation.Heterosexual ? NameList.Neutral
        : sex == Sex.Female ? NameList.Female
        : NameList.Male;

    private static int ListSize(NameList list) => list switch
    {
        NameList.Female => Names.Female.Count,
        NameList.Male => Names.Male.Count,
        _ => Names.Neutral.Count,
    };

    private static void AssertBetween(int actual, int min, int max) => Assert.InRange(actual, min, max);
}
