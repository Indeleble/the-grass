using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class PartnerCandidatesTests
{
    // Ages are given in thousandths of a year so that the edges of CA-21 stay exact.
    private const long NaturalDaysPerFourYears = 1_461;
    private const long FourThousand = 4_000;

    private const int MinAge = 17;
    private const int MaxGap = 15;

    // Wide enough for grandparents to be excluded by kinship and not by their age.
    private const int WidestGap = 60;

    private static readonly Ratio Now = new(0, 1);

    private readonly SettlerTable _settlers = new();

    // The columns follow the same order as the rows of the table of rule 12: y = compatible.
    [Theory]
    [InlineData(Sex.Female, Orientation.Heterosexual, "nnnyny")]
    [InlineData(Sex.Female, Orientation.Homosexual, "nyynnn")]
    [InlineData(Sex.Female, Orientation.Bisexual, "nyyyny")]
    [InlineData(Sex.Male, Orientation.Heterosexual, "ynynnn")]
    [InlineData(Sex.Male, Orientation.Homosexual, "nnnnyy")]
    [InlineData(Sex.Male, Orientation.Bisexual, "ynynyy")]
    public void CollectFor_OneCandidateOfEachCombination_ListsExactlyThoseOfTheTable(
        Sex sex, Orientation orientation, string row)
    {
        var seeker = Add(sex, orientation);
        var combinations = new[]
        {
            Add(Sex.Female, Orientation.Heterosexual),
            Add(Sex.Female, Orientation.Homosexual),
            Add(Sex.Female, Orientation.Bisexual),
            Add(Sex.Male, Orientation.Heterosexual),
            Add(Sex.Male, Orientation.Homosexual),
            Add(Sex.Male, Orientation.Bisexual),
        };
        var expected = new List<SettlerId>();
        for (var column = 0; column < combinations.Length; column++)
        {
            if (row[column] == 'y')
            {
                expected.Add(combinations[column]);
            }
        }

        Assert.Equal(expected, CandidatesFor(seeker));
    }

    [Fact]
    public void CollectFor_OnlyIncompatibleSettlers_IsEmptyAndPairsNobody()
    {
        var seeker = Add(Sex.Female, Orientation.Heterosexual);
        Add(Sex.Female, Orientation.Bisexual);
        Add(Sex.Male, Orientation.Homosexual);

        Assert.Empty(CandidatesFor(seeker));
        Assert.Equal(default, _settlers.Get(seeker).Partner);
    }

    [Theory]
    [InlineData(17_000, true)]
    [InlineData(16_999, false)]
    public void CollectFor_ACandidateAtTheMinimumAge_IsEligibleFromThatAge(long ageThousandths, bool eligible)
    {
        var seeker = Woman(ageThousandths: 25_000);
        var candidate = Man(ageThousandths);

        Assert.Equal(eligible, CandidatesFor(seeker).Contains(candidate));
    }

    [Theory]
    [InlineData(20_000, 35_000, true)]
    [InlineData(20_000, 35_001, false)]
    [InlineData(40_000, 25_000, true)]
    [InlineData(40_000, 24_999, false)]
    public void CollectFor_AnAgeGapAtTheMaximum_IsEligibleUpToThatGapEitherWay(
        long seekerAge, long candidateAge, bool eligible)
    {
        var seeker = Woman(seekerAge);
        var candidate = Man(candidateAge);

        Assert.Equal(eligible, CandidatesFor(seeker).Contains(candidate));
    }

    [Fact]
    public void CollectFor_SiblingsOfTheSameMother_AreNotCandidates()
    {
        var mother = Woman(60_000);
        var daughter = Woman(30_000, mother: mother, father: Man(61_000));
        var son = Man(28_000, mother: mother, father: Man(62_000));

        AssertNeverCandidates(daughter, son);
    }

    [Fact]
    public void CollectFor_SiblingsOfTheSameFather_AreNotCandidates()
    {
        var father = Man(60_000);
        var daughter = Woman(30_000, mother: Woman(55_000), father: father);
        var son = Man(28_000, mother: Woman(54_000), father: father);

        AssertNeverCandidates(daughter, son);
    }

    [Fact]
    public void CollectFor_AParentAndTheirChild_AreNotCandidates()
    {
        var father = Man(50_000);
        var mother = Woman(48_000);
        var daughter = Woman(20_000, mother, father);
        var son = Man(19_000, mother, father);

        AssertNeverCandidates(father, daughter);
        AssertNeverCandidates(mother, son);
    }

    [Fact]
    public void CollectFor_AGrandparentAndTheirGrandchild_AreNotCandidates()
    {
        var grandmother = Woman(70_000);
        var grandfather = Man(71_000);
        var mother = Woman(48_000, grandmother, grandfather);
        var grandson = Man(20_000, mother: mother, father: Man(49_000));
        var granddaughter = Woman(21_000, mother: mother, father: Man(50_000));

        AssertNeverCandidates(grandmother, grandson);
        AssertNeverCandidates(grandfather, granddaughter);
    }

    [Fact]
    public void CollectFor_AGreatGrandparentAndTheirDescendant_AreNotCandidates()
    {
        var greatGrandmother = Woman(70_000);
        var grandfather = Man(52_000, mother: greatGrandmother, father: Man(72_000));
        var mother = Woman(34_000, mother: Woman(53_000), father: grandfather);
        var greatGrandson = Man(17_000, mother: mother, father: Man(35_000));

        AssertNeverCandidates(greatGrandmother, greatGrandson);
    }

    [Fact]
    public void CollectFor_Cousins_AreCandidates()
    {
        var grandmother = Woman(70_000);
        var grandfather = Man(71_000);
        var aunt = Woman(48_000, grandmother, grandfather);
        var uncle = Man(46_000, grandmother, grandfather);
        var cousin = Woman(22_000, mother: aunt, father: Man(49_000));
        var otherCousin = Man(21_000, mother: Woman(45_000), father: uncle);

        Assert.Contains(otherCousin, CandidatesFor(cousin, WidestGap));
        Assert.Contains(cousin, CandidatesFor(otherCousin, WidestGap));
    }

    [Fact]
    public void CollectFor_TwoFoundersWithoutParents_AreCandidates()
    {
        var woman = Woman(30_000);
        var man = Man(30_000);

        Assert.Equal([man], CandidatesFor(woman));
    }

    [Fact]
    public void CollectFor_ADeceasedSettler_IsNotACandidate()
    {
        var seeker = Woman(30_000);
        var deceased = Man(30_000);
        Die(deceased, counter: Now);

        Assert.Empty(CandidatesFor(seeker));
    }

    [Fact]
    public void CollectFor_ASettlerWithALivingPartner_IsNotACandidate()
    {
        var seeker = Woman(30_000);
        var paired = Man(30_000);
        Pair(paired, Woman(30_000));

        Assert.DoesNotContain(paired, CandidatesFor(seeker));
    }

    // The wait of one year is 365.25 natural days since the death of the partner (CA-24 has the same edge).
    [Theory]
    [InlineData(-3_591_625, false)]
    [InlineData(-3_652_500, true)]
    public void CollectFor_AWidowedSettler_IsACandidateOnceTheMourningIsOver(
        long deathTenThousandthsOfADay, bool eligible)
    {
        var seeker = Woman(30_000);
        var widowed = Man(30_000);
        var late = Woman(30_000);
        Pair(widowed, late);
        Die(late, new Ratio(deathTenThousandthsOfADay, 10_000));

        Assert.Equal(eligible, CandidatesFor(seeker).Contains(widowed));
    }

    [Fact]
    public void CollectFor_AListAlreadyInUse_IsReplacedByTheCandidatesInIdOrder()
    {
        var first = Man(30_000);
        var seeker = Add(Sex.Female, Orientation.Bisexual);
        var second = Man(25_000);
        var third = Man(35_000);
        var candidates = new List<SettlerId> { seeker };

        new PartnerCandidates(_settlers, Rules(MaxGap)).CollectFor(seeker, Now, candidates);

        Assert.Equal([first, second, third], candidates);
    }

    // Steps are counted instead of time, so the cost is checked without a clock.
    [Theory]
    [InlineData(0)]
    [InlineData(1_000)]
    public void CollectFor_HoweverManyHaveDied_WalksOnlyTheLivingSheets(int deaths)
    {
        var seeker = Woman(30_000);
        for (var index = 0; index < deaths; index++)
        {
            Die(Man(30_000), Now);
        }

        var living = Man(30_000);
        var partnerCandidates = new PartnerCandidates(_settlers, Rules(MaxGap));
        var candidates = new List<SettlerId>();

        partnerCandidates.CollectFor(seeker, Now, candidates);

        Assert.Equal([living], candidates);
        Assert.Equal(2, partnerCandidates.SheetsWalkedByLastCollect);
    }

    private void AssertNeverCandidates(SettlerId one, SettlerId other)
    {
        Assert.DoesNotContain(other, CandidatesFor(one, WidestGap));
        Assert.DoesNotContain(one, CandidatesFor(other, WidestGap));
    }

    private List<SettlerId> CandidatesFor(SettlerId seeker, int maxGap = MaxGap)
    {
        var candidates = new List<SettlerId>();
        new PartnerCandidates(_settlers, Rules(maxGap)).CollectFor(seeker, Now, candidates);
        return candidates;
    }

    private static PairRules Rules(int maxGap) => new(
        FormationRatePerYear: new Ratio(0, 1),
        MinAgeYears: new Ratio(MinAge, 1),
        MaxAgeGapYears: new Ratio(maxGap, 1),
        WidowhoodWaitYears: new Ratio(1, 1));

    // Heterosexual women and men of the same age are compatible and have no age gap.
    private SettlerId Woman(long ageThousandths, SettlerId mother = default, SettlerId father = default) =>
        Add(Sex.Female, Orientation.Heterosexual, ageThousandths, mother, father);

    private SettlerId Man(long ageThousandths, SettlerId mother = default, SettlerId father = default) =>
        Add(Sex.Male, Orientation.Heterosexual, ageThousandths, mother, father);

    private SettlerId Add(
        Sex sex,
        Orientation orientation,
        long ageThousandths = 30_000,
        SettlerId mother = default,
        SettlerId father = default) =>
        _settlers.Add(new NewSettler(
            sex,
            orientation,
            new NameRef(NameList.Neutral, 0),
            new Ratio(-ageThousandths * NaturalDaysPerFourYears, FourThousand),
            mother,
            father));

    private void Pair(SettlerId one, SettlerId other)
    {
        _settlers.SetPartner(one, other);
        _settlers.SetPartner(other, one);
    }

    private void Die(SettlerId settler, Ratio counter) =>
        _settlers.MarkDeceased(settler, new Death(counter, new Ratio(30, 1), CauseCode: 0));
}
