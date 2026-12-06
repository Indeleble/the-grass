using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class RollPurposeRegistryTests
{
    private const string Founder = "game.founder";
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

        Assert.Contains($"'{Founder}' and '{Death}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("founder")]
    [InlineData(".founder")]
    [InlineData("game.")]
    [InlineData("game.founder.extra")]
    [InlineData("game..founder")]
    [InlineData("Game.founder")]
    [InlineData("game.fóunder")]
    [InlineData("game founder.x")]
    [InlineData(" game.founder")]
    [InlineData("game.founder ")]
    [InlineData("game.founder\n")]
    [InlineData("1game.founder")]
    [InlineData("game._founder")]
    [InlineData("mod:x/founder")]
    [InlineData("game.founder@")]
    [InlineData("game.founder@0")]
    [InlineData("game.founder@1")]
    [InlineData("game.founder@02")]
    [InlineData("game.founder@v2")]
    [InlineData("game.founder@2@3")]
    [InlineData("game.founder@٢")]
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
    [InlineData("game.founder@2")]
    [InlineData("game.founder@10")]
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
        Assert.Equal(Founder, GameRollPurposes.Founder);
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

        // The first conflict in ordinal order: "game.founder" now sorts before "lifecycle.death".
        Assert.Contains($"'{Founder}' and '{Founder}'", error.Message, StringComparison.Ordinal);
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

    [Theory]
    [InlineData("a", "n")]
    [InlineData("0_mod", "tres_palabras")]
    [InlineData("a", "n@2")]
    public void DeclareForMod_IdAndNameWithTheirForms_DeclaresThePrefixedPurpose(string modId, string name)
    {
        var registry = RollPurposeRegistry.Validate([Founder]);

        var purpose = registry.DeclareForMod(modId, name);

        Assert.Equal(new RollPurpose(StableHash.OfText($"mod:{modId}/{name}")), purpose);
        Assert.Equal(purpose, registry.Get($"mod:{modId}/{name}"));
    }

    // Neither half may carry the separators of the prefix, nor anything else outside its own form.
    [Theory]
    [InlineData("", "n")]
    [InlineData("a/b", "n")]
    [InlineData("a:b", "n")]
    [InlineData("a.b", "n")]
    [InlineData("A", "n")]
    [InlineData("a\n", "n")]
    [InlineData("a", "")]
    [InlineData("a", "b/n")]
    [InlineData("a", "b:n")]
    [InlineData("a", "game.founder")]
    [InlineData("a", "N")]
    [InlineData("a", " n")]
    [InlineData("a", "n\n")]
    [InlineData("a", "n@1")]
    public void DeclareForMod_IdOrNameWithoutItsForm_IsRejectedNamingBoth(string modId, string name)
    {
        var registry = RollPurposeRegistry.Validate([Founder]);

        var error = Assert.Throws<ArgumentException>(() => registry.DeclareForMod(modId, name));

        Assert.Contains($"'{modId}'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"'{name}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DeclareForMod_PurposeWithTheHashOfAGamePurpose_FailsNamingBothIds()
    {
        var registry = RollPurposeRegistry.Validate([Founder], CollidingHash);

        var error = Assert.Throws<ArgumentException>(() => registry.DeclareForMod("a", "n"));

        Assert.Contains($"'{Founder}' and 'mod:a/n'", error.Message, StringComparison.Ordinal);
        Assert.Throws<KeyNotFoundException>(() => registry.Get("mod:a/n"));
    }

    // Structural guards: outside Simulation, only the registry can give a purpose its hash. These tests can
    // still build one, because the assembly is visible to them.
    [Fact]
    public void RollPurpose_HasNoPublicConstructorNorSetter()
    {
        var purpose = typeof(RollPurpose);

        Assert.Empty(purpose.GetConstructors());
        Assert.All(purpose.GetProperties(), property => Assert.Null(property.GetSetMethod()));
        Assert.Empty(purpose.GetFields());
    }

    [Fact]
    public void Registry_HasNoPublicMethodThatTakesAHashFunction()
    {
        var parameters = typeof(RollPurposeRegistry)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance)
            .SelectMany(method => method.GetParameters());

        Assert.DoesNotContain(parameters, parameter => parameter.ParameterType == typeof(Func<string, ulong>));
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
