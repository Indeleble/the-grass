using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class SettlerTableTests
{
    private const int CauseCode = 3;

    private static readonly NameRef SameName = new(NameList.Neutral, 0);

    [Fact]
    public void Add_InOrder_IssuesIncreasingIdsFromOne()
    {
        var table = new SettlerTable();

        var first = table.Add(Founder());
        var second = table.Add(Founder());

        Assert.Equal(1, first.Value);
        Assert.Equal(2, second.Value);
    }

    [Fact]
    public void MarkDeceased_ThenAdd_KeepsTheIdAndNeverReusesIt()
    {
        var table = new SettlerTable();
        var first = table.Add(Founder());
        var second = table.Add(Founder());

        table.MarkDeceased(second, Death());
        var third = table.Add(Founder());

        Assert.Equal(3, third.Value);
        Assert.True(table.TryGet(second, out var record));
        Assert.Equal(second, record.Id);
        Assert.True(table.IsAlive(first));
    }

    [Fact]
    public void Add_TwoSettlersWithTheSameName_AreToldApartById()
    {
        var table = new SettlerTable();

        var first = table.Add(Founder());
        var second = table.Add(Founder());

        Assert.Equal(table.Get(first).Name, table.Get(second).Name);
        Assert.NotEqual(table.Get(first).Id, table.Get(second).Id);
    }

    [Fact]
    public void Get_AfterMarkDeceased_KeepsTheWholeSheetAndRecordsTheDeath()
    {
        var table = new SettlerTable();
        var mother = table.Add(Founder(Sex.Female));
        var father = table.Add(Founder(Sex.Male));
        var partner = table.Add(Founder(Sex.Male));
        var name = new NameRef(NameList.Female, 4);
        var child = table.Add(new NewSettler(
            Sex.Female, Orientation.Bisexual, name, new Ratio(-3650, 1), mother, father));
        table.SetPartner(child, partner);

        table.MarkDeceased(child, new Death(new Ratio(1000, 3), new Ratio(41, 2), CauseCode));
        var record = table.Get(child);

        Assert.Equal(LifecycleState.Deceased, record.State);
        Assert.Equal(Sex.Female, record.Sex);
        Assert.Equal(Orientation.Bisexual, record.Orientation);
        Assert.Equal(name, record.Name);
        Assert.Equal(new Ratio(-3650, 1), record.BirthCounter);
        Assert.Equal(mother, record.Mother);
        Assert.Equal(father, record.Father);
        Assert.Equal(partner, record.Partner);
        Assert.Equal(new Death(new Ratio(1000, 3), new Ratio(41, 2), CauseCode), record.Death);
    }

    [Fact]
    public void MarkDeceased_ARow_NoLongerCountsAsAlive()
    {
        var table = new SettlerTable();
        var first = table.Add(Founder());
        table.Add(Founder());

        table.MarkDeceased(first, Death());

        Assert.False(table.IsAlive(first));
        Assert.Equal(1, table.AliveCount);
        Assert.Equal(2, table.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void LivingIds_AfterRandomAddsAndDeaths_MatchTheIndexRebuiltFromTheSheets(int seed)
    {
        var random = new Random(seed);
        var table = new SettlerTable();
        var expected = new List<SettlerId>();

        for (var step = 0; step < 500; step++)
        {
            if (expected.Count == 0 || random.Next(3) > 0)
            {
                expected.Add(table.Add(Founder()));
            }
            else
            {
                var at = random.Next(expected.Count);
                table.MarkDeceased(expected[at], Death());
                expected.RemoveAt(at);
            }

            Assert.Equal(expected, table.LivingIds.ToArray());
            Assert.Equal(expected.Count, table.AliveCount);
        }

        table.RebuildLivingIds();

        Assert.Equal(expected, table.LivingIds.ToArray());
        Assert.Equal(expected.Count, table.AliveCount);
    }

    [Fact]
    public void ChildrenOf_ADeceasedParent_StillListsTheChildrenInIdOrder()
    {
        var table = new SettlerTable();
        var mother = table.Add(Founder(Sex.Female));
        var father = table.Add(Founder(Sex.Male));
        var firstChild = table.Add(Born(mother, father));
        var other = table.Add(Founder());
        var secondChild = table.Add(Born(mother, father));

        table.MarkDeceased(mother, Death());

        Assert.Equal([firstChild, secondChild], table.ChildrenOf(mother).ToArray());
        Assert.Equal([firstChild, secondChild], table.ChildrenOf(father).ToArray());
        Assert.Empty(table.ChildrenOf(other));
    }

    [Fact]
    public void Hash_TwoRunsWithTheSameInputs_Match()
    {
        Assert.Equal(HashOf(BuildScenario()), HashOf(BuildScenario()));
    }

    [Theory]
    [InlineData("sex")]
    [InlineData("orientation")]
    [InlineData("name")]
    [InlineData("counter")]
    [InlineData("death")]
    public void Hash_ADifferentField_ChangesTheHash(string field)
    {
        var baseline = HashOf(BuildScenario());

        var changed = field switch
        {
            "sex" => HashOf(BuildScenario(sex: Sex.Male)),
            "orientation" => HashOf(BuildScenario(orientation: Orientation.Homosexual)),
            "name" => HashOf(BuildScenario(name: new NameRef(NameList.Female, 1))),
            "counter" => HashOf(BuildScenario(counter: new Ratio(-1, 1))),
            _ => HashOf(BuildScenario(dies: true)),
        };

        Assert.NotEqual(baseline, changed);
    }

    [Fact]
    public void Hash_TheIdCounter_EntersTheState()
    {
        var withoutSpare = new SettlerTable();
        withoutSpare.Add(Founder());
        var withSpare = new SettlerTable();
        withSpare.Add(Founder());
        withSpare.Add(Founder());
        withSpare.MarkDeceased(new SettlerId(2), Death());

        Assert.NotEqual(HashOf(withoutSpare), HashOf(withSpare));
    }

    private static ulong HashOf(SettlerTable table) => new StateHasher([table]).Compute().Total;

    private static SettlerTable BuildScenario(
        Sex sex = Sex.Female,
        Orientation orientation = Orientation.Heterosexual,
        NameRef? name = null,
        Ratio? counter = null,
        bool dies = false)
    {
        var table = new SettlerTable();
        var id = table.Add(new NewSettler(sex, orientation, name ?? SameName, counter ?? new Ratio(-730, 1)));
        table.Add(Founder());
        if (dies)
        {
            table.MarkDeceased(id, Death());
        }

        return table;
    }

    private static NewSettler Founder(Sex sex = Sex.Female) =>
        new(sex, Orientation.Heterosexual, SameName, new Ratio(-365, 1));

    private static NewSettler Born(SettlerId mother, SettlerId father) =>
        new(Sex.Male, Orientation.Heterosexual, SameName, new Ratio(10, 1), mother, father);

    private static Death Death() => new(new Ratio(100, 1), new Ratio(20, 1), CauseCode);
}
