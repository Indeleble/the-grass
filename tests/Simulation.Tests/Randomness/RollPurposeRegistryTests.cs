using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class RollPurposeRegistryTests
{
    private const string Founder = "partida.fundador";
    private const string Death = "lifecycle.death";
    private const string Walk = "ocio.preferencia_paseo";

    [Fact]
    public void Validate_SameTextDeclaredTwice_FailsNamingBothIds()
    {
        var error = Assert.Throws<ArgumentException>(
            () => RollPurposeRegistry.Validate([Founder, Death, Founder]));

        Assert.Contains($"'{Founder}' and '{Founder}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_TwoTextsWithTheSameHash_FailsNamingBothIds()
    {
        var error = Assert.Throws<ArgumentException>(
            () => RollPurposeRegistry.Validate([Founder, Death], CollidingHash));

        Assert.Contains($"'{Death}' and '{Founder}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("fundador")]
    [InlineData(".fundador")]
    [InlineData("partida.")]
    [InlineData("partida.fundador.extra")]
    [InlineData("partida..fundador")]
    [InlineData("Partida.fundador")]
    [InlineData("partida.concepción")]
    [InlineData("partida fundador.x")]
    [InlineData(" partida.fundador")]
    [InlineData("partida.fundador ")]
    [InlineData("partida.fundador\n")]
    [InlineData("1partida.fundador")]
    [InlineData("partida._fundador")]
    [InlineData("mod:x/fundador")]
    [InlineData("partida.fundador@")]
    [InlineData("partida.fundador@0")]
    [InlineData("partida.fundador@1")]
    [InlineData("partida.fundador@02")]
    [InlineData("partida.fundador@v2")]
    [InlineData("partida.fundador@2@3")]
    [InlineData("partida.fundador@٢")]
    public void Validate_TextWithoutThePurposeForm_IsRejectedNamingIt(string textId)
    {
        var error = Assert.Throws<ArgumentException>(() => RollPurposeRegistry.Validate([textId]));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Founder)]
    [InlineData("prueba.tres_palabras")]
    [InlineData("a.b")]
    [InlineData("agua2.paso_3")]
    [InlineData("partida.fundador@2")]
    [InlineData("partida.fundador@10")]
    public void Validate_TextWithThePurposeForm_IsAccepted(string textId)
    {
        var registry = RollPurposeRegistry.Validate([textId]);

        Assert.Equal(new RollPurpose(StableHash.OfText(textId)), registry.Get(textId));
    }

    [Fact]
    public void Validate_VersionedPurpose_IsDistinctFromTheOriginal()
    {
        const string Second = Founder + "@2";

        var registry = RollPurposeRegistry.Validate([Founder, Second]);

        Assert.NotEqual(registry.Get(Founder), registry.Get(Second));
    }

    [Fact]
    public void Get_UndeclaredPurpose_FailsNamingIt()
    {
        var registry = RollPurposeRegistry.Validate([Founder]);

        var error = Assert.Throws<KeyNotFoundException>(() => registry.Get(Death));

        Assert.Contains($"'{Death}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Founder_IsThePublishedPurpose()
    {
        Assert.Equal(Founder, PartidaRollPurposes.Founder);
    }

    [Fact]
    public void Bits_AfterAddingAContentIdAndAPurpose_DoesNotChangeEarlierRolls()
    {
        var before = RollOverContent([Founder, Death], ["fuerza", "memoria"]);

        var after = RollOverContent([Walk, Founder, Death], ["astucia", "fuerza", "memoria"]);

        Assert.All(before, roll => Assert.Equal(roll.Value, after[roll.Key]));
    }

    [Fact]
    public void Get_DeclaredInAnotherOrder_GivesTheSamePurposes()
    {
        string[] textIds = [Founder, Death, Walk];

        var forward = RollPurposeRegistry.Validate(textIds);
        var backward = RollPurposeRegistry.Validate(textIds.Reverse());

        Assert.Equal(textIds.Select(forward.Get), textIds.Select(backward.Get));
    }

    // Two independent conflicts: which one is reported must not depend on the declaration order.
    [Theory]
    [InlineData(Founder, Death, Founder, Death)]
    [InlineData(Death, Founder, Death, Founder)]
    [InlineData(Founder, Founder, Death, Death)]
    public void Validate_SeveralDuplicatesInAnyOrder_GivesTheSameMessage(params string[] textIds)
    {
        var error = Assert.Throws<ArgumentException>(() => RollPurposeRegistry.Validate(textIds));

        Assert.Contains($"'{Death}' and '{Death}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_CollisionInAnyOrder_GivesTheSameMessage()
    {
        string[] textIds = [Walk, Founder, Death];

        var forward = Assert.Throws<ArgumentException>(
            () => RollPurposeRegistry.Validate(textIds, CollidingHash));
        var backward = Assert.Throws<ArgumentException>(
            () => RollPurposeRegistry.Validate(textIds.Reverse(), CollidingHash));

        Assert.Equal(forward.Message, backward.Message);
    }

    [Fact]
    public void Validate_SeveralMalformedTextsInAnyOrder_GivesTheSameMessage()
    {
        string[] textIds = ["Zeta", "Alfa"];

        var forward = Assert.Throws<ArgumentException>(() => RollPurposeRegistry.Validate(textIds));
        var backward = Assert.Throws<ArgumentException>(
            () => RollPurposeRegistry.Validate(textIds.Reverse()));

        Assert.Equal(forward.Message, backward.Message);
    }

    private static ulong CollidingHash(string textId) => 42UL;

    private static Dictionary<(string Purpose, string Content), ulong> RollOverContent(
        string[] purposes, string[] contentIds)
    {
        var registry = RollPurposeRegistry.Validate(purposes);
        var random = new KeyedRandom(WorldSeed.FromText("the-grass"));

        return purposes
            .SelectMany(purpose => contentIds.Select(content => (purpose, content)))
            .ToDictionary(
                roll => (roll.purpose, roll.content),
                roll => random.Bits(new RollKey(registry.Get(roll.purpose), 1UL, StableHash.OfText(roll.content))));
    }
}
