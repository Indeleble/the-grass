using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class StockFlowOwnersTests
{
    private const string Vegetation = "vegetation";
    private const string Processes = "processes";
    private const string SomeMod = "some_mod";
    private const string Wood = "wood";
    private const string Stone = "stone";

    private static readonly EmitterTable Emitters = new([Vegetation, Processes], [SomeMod]);

    [Fact]
    public void Declare_SamePairTwice_FailsNamingTypeResourceAndBothOwners()
    {
        var owners = Owners(Resources(Wood));
        owners.Declare(Felled(), Wood, Vegetation);

        var error = Assert.Throws<InvalidOperationException>(() => owners.Declare(Felled(), Wood, Processes));

        AssertNames(error, Felled().TextId!, Wood, Vegetation, Processes);
    }

    [Fact]
    public void Declare_SamePairTwiceBySameSystem_Fails()
    {
        var owners = Owners(Resources(Wood));
        owners.Declare(Felled(), Wood, Vegetation);

        Assert.Throws<InvalidOperationException>(() => owners.Declare(Felled(), Wood, Vegetation));
    }

    [Fact]
    public void DeclareForEveryResource_Twice_FailsNamingTypeAndBothOwners()
    {
        var owners = Owners(Resources(Wood));
        owners.DeclareForEveryResource(Felled(), Vegetation);

        var error = Assert.Throws<InvalidOperationException>(
            () => owners.DeclareForEveryResource(Felled(), Processes));

        AssertNames(error, Felled().TextId!, "every resource", Vegetation, Processes);
    }

    [Fact]
    public void Declare_ResourceAfterEveryResource_FailsNamingTypeResourceAndBothOwners()
    {
        var owners = Owners(Resources(Wood));
        owners.DeclareForEveryResource(Felled(), Vegetation);

        var error = Assert.Throws<InvalidOperationException>(() => owners.Declare(Felled(), Wood, Processes));

        AssertNames(error, Felled().TextId!, Wood, Vegetation, Processes);
    }

    [Fact]
    public void DeclareForEveryResource_AfterResource_FailsNamingTypeResourceAndBothOwners()
    {
        var owners = Owners(Resources(Wood));
        owners.Declare(Felled(), Wood, Processes);

        var error = Assert.Throws<InvalidOperationException>(
            () => owners.DeclareForEveryResource(Felled(), Vegetation));

        AssertNames(error, Felled().TextId!, Wood, Vegetation, Processes);
    }

    [Theory]
    [InlineData(Wood, Stone)]
    [InlineData(Stone, Wood)]
    public void DeclareForEveryResource_AfterSeveralResources_NamesTheSameOneInAnyOrder(string first, string second)
    {
        var owners = Owners(Resources(Wood, Stone));
        owners.Declare(Felled(), first, Processes);
        owners.Declare(Felled(), second, Processes);

        var error = Assert.Throws<InvalidOperationException>(
            () => owners.DeclareForEveryResource(Felled(), Vegetation));

        Assert.Contains($"'{Stone}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Declare_OtherResourceOrOtherType_IsAllowedAndEachKeepsItsOwner()
    {
        var resources = Resources(Wood, Stone);
        var owners = Owners(resources);

        owners.Declare(Felled(), Wood, Vegetation);
        owners.Declare(Felled(), Stone, Processes);
        owners.Declare(Consumed(), Wood, Processes);

        Assert.Equal(StockFlowVerdict.Accepted, CheckSystem(owners, Felled(), resources.IdOf(Wood), Vegetation));
        Assert.Equal(StockFlowVerdict.Accepted, CheckSystem(owners, Felled(), resources.IdOf(Stone), Processes));
        Assert.Equal(StockFlowVerdict.Accepted, CheckSystem(owners, Consumed(), resources.IdOf(Wood), Processes));
        Assert.Equal(StockFlowVerdict.NotOwner, CheckSystem(owners, Felled(), resources.IdOf(Stone), Vegetation));
    }

    [Fact]
    public void Check_NoType_IsRejectedAsMissingType()
    {
        var resources = Resources(Wood);
        var owners = Owners(resources);
        owners.DeclareForEveryResource(Felled(), Vegetation);

        var verdict = CheckSystem(owners, default, resources.IdOf(Wood), Vegetation);

        Assert.Equal(StockFlowVerdict.MissingType, verdict);
    }

    [Fact]
    public void Check_TypeNobodyDeclared_IsRejectedAsUndeclared()
    {
        var resources = Resources(Wood);
        var owners = Owners(resources);
        owners.DeclareForEveryResource(Felled(), Vegetation);

        var verdict = CheckSystem(owners, Consumed(), resources.IdOf(Wood), Vegetation);

        Assert.Equal(StockFlowVerdict.Undeclared, verdict);
    }

    [Fact]
    public void Check_TypeDeclaredOnlyForAnotherResource_IsRejectedAsUndeclared()
    {
        var resources = Resources(Wood, Stone);
        var owners = Owners(resources);
        owners.Declare(Felled(), Wood, Vegetation);

        var verdict = CheckSystem(owners, Felled(), resources.IdOf(Stone), Vegetation);

        Assert.Equal(StockFlowVerdict.Undeclared, verdict);
    }

    [Fact]
    public void Check_SystemThatIsNotTheOwner_IsRejectedAsNotOwner()
    {
        var resources = Resources(Wood);
        var owners = Owners(resources);
        owners.DeclareForEveryResource(Felled(), Vegetation);

        var verdict = CheckSystem(owners, Felled(), resources.IdOf(Wood), Processes);

        Assert.Equal(StockFlowVerdict.NotOwner, verdict);
    }

    [Theory]
    [InlineData(CommandOrigin.Player)]
    [InlineData(CommandOrigin.Mod)]
    public void Check_OtherOriginWithTheOwnerIndex_IsRejectedAsNotOwner(CommandOrigin origin)
    {
        var resources = Resources(Wood);
        var owners = Owners(resources);
        owners.DeclareForEveryResource(Felled(), Processes);

        var verdict = owners.Check(Felled(), resources.IdOf(Wood), origin, Emitters.OfSystem(Processes));

        Assert.Equal(StockFlowVerdict.NotOwner, verdict);
    }

    [Fact]
    public void Check_DeclaredOwner_IsAccepted()
    {
        var resources = Resources(Wood);
        var owners = Owners(resources);
        owners.DeclareForEveryResource(Felled(), Vegetation);
        owners.Close();

        var verdict = CheckSystem(owners, Felled(), resources.IdOf(Wood), Vegetation);

        Assert.Equal(StockFlowVerdict.Accepted, verdict);
    }

    [Fact]
    public void Check_ResourceAddedByData_IsCoveredByTheDeclarationForEveryResource()
    {
        var resources = Resources(Wood, "resource_of_a_data_mod");
        var owners = Owners(resources);
        owners.DeclareForEveryResource(Felled(), Vegetation);

        var covered = Enumerable.Range(0, resources.Count)
            .Select(id => CheckSystem(owners, Felled(), id, Vegetation));

        Assert.Equal([StockFlowVerdict.Accepted, StockFlowVerdict.Accepted], covered);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("felled")]
    [InlineData("vegetation.")]
    [InlineData(".felled")]
    [InlineData("vegetation.felled.twice")]
    [InlineData("Vegetation.felled")]
    [InlineData("vegetation.fel led")]
    [InlineData("vegetation.felled\n")]
    public void StockFlowId_NotOfTheForm_Fails(string? textId) =>
        Assert.Throws<ArgumentException>(() => new StockFlowId(textId!));

    [Fact]
    public void StockFlowId_SameText_IsTheSameTypeAndNotTheDefault()
    {
        Assert.Equal(Felled(), Felled());
        Assert.NotEqual(default, Felled());
        Assert.Equal("vegetation.felled", Felled().TextId);
        Assert.Null(default(StockFlowId).TextId);
    }

    [Fact]
    public void Declare_NoType_Fails()
    {
        var owners = Owners(Resources(Wood));

        Assert.Throws<ArgumentException>(() => owners.DeclareForEveryResource(default, Vegetation));
        Assert.Throws<ArgumentException>(() => owners.Declare(default, Wood, Vegetation));
    }

    [Fact]
    public void Declare_UnknownResourceOrSystem_FailsNamingIt()
    {
        var owners = Owners(Resources(Wood));

        var resource = Assert.Throws<KeyNotFoundException>(() => owners.Declare(Felled(), Stone, Vegetation));
        var system = Assert.Throws<KeyNotFoundException>(
            () => owners.DeclareForEveryResource(Felled(), SomeMod));

        Assert.Contains($"'{Stone}'", resource.Message, StringComparison.Ordinal);
        Assert.Contains($"'{SomeMod}'", system.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Declare_ClosedRegistry_Fails()
    {
        var owners = Owners(Resources(Wood));
        owners.Close();

        Assert.Throws<InvalidOperationException>(() => owners.DeclareForEveryResource(Felled(), Vegetation));
        Assert.Throws<InvalidOperationException>(() => owners.Declare(Felled(), Wood, Vegetation));
    }

    // The number of a type is its place in the ordinal order of the text ids (comandos 019).
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void KeyOf_AfterClosing_FollowsTheOrdinalOrderOfTheTextIdsAndNotTheDeclarations(bool felledFirst)
    {
        var owners = Owners(Resources(Wood));
        foreach (var flow in felledFirst ? new[] { Felled(), Consumed() } : [Consumed(), Felled()])
        {
            owners.DeclareForEveryResource(flow, Vegetation);
        }

        owners.Close();

        Assert.Equal(new StockFlowKey(1), owners.KeyOf(Consumed()));
        Assert.Equal(new StockFlowKey(2), owners.KeyOf(Felled()));
        Assert.Equal(Felled().TextId, owners.FlowOf(new StockFlowKey(2)).TextId);
    }

    [Fact]
    public void KeyOf_NoType_IsTheDefaultAndNamesNoFlow()
    {
        var owners = Owners(Resources(Wood));
        owners.Close();

        Assert.Equal(default, owners.KeyOf(default));
        Assert.Equal(default, owners.FlowOf(default));
        Assert.Equal(default, owners.FlowOf(new StockFlowKey(7)));
    }

    [Fact]
    public void KeyOf_BeforeClosingOrOfAnUndeclaredType_Fails()
    {
        var owners = Owners(Resources(Wood));
        owners.DeclareForEveryResource(Felled(), Vegetation);

        Assert.Throws<InvalidOperationException>(() => owners.KeyOf(Felled()));
        owners.Close();
        Assert.Throws<KeyNotFoundException>(() => owners.KeyOf(Consumed()));
    }

    private static StockFlowId Felled() => new("vegetation.felled");

    private static StockFlowId Consumed() => new("processes.consumed");

    private static ContentTable<string> Resources(params string[] textIds) =>
        new(textIds.Select(textId => new ContentEntry<string>(textId, textId, "base")));

    private static StockFlowOwners Owners(ContentTable<string> resources) => new(Emitters, resources.IdOf);

    private static StockFlowVerdict CheckSystem(
        StockFlowOwners owners, StockFlowId flow, int resourceId, string systemId) =>
        owners.Check(flow, resourceId, CommandOrigin.System, Emitters.OfSystem(systemId));

    private static void AssertNames(Exception error, string flow, string resource, string first, string second)
    {
        Assert.Contains($"'{flow}'", error.Message, StringComparison.Ordinal);
        Assert.Contains(resource, error.Message, StringComparison.Ordinal);
        Assert.Contains($"'{first}'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"'{second}'", error.Message, StringComparison.Ordinal);
    }
}
