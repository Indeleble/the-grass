using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class ModRandomTests
{
    private static readonly KeyedRandom Random = new(WorldSeed.FromText("the-grass"));

    [Theory]
    [InlineData(0UL, 0UL, 0UL, 0U)]
    [InlineData(1UL, 2UL, 3UL, 4U)]
    [InlineData(ulong.MaxValue, 0UL, ulong.MaxValue, uint.MaxValue)]
    public void Bits_OfARegisteredPurpose_AreThoseOfThePrefixedPurpose(ulong a, ulong b, ulong c, uint index)
    {
        var mod = NewMod("a");

        var purpose = mod.RegisterRollPurpose("n");

        Assert.Equal(Random.Bits(GameKey("mod:a/n", a, b, c), index), mod.Bits(purpose, a, b, c, index));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(7UL)]
    [InlineData(ulong.MaxValue)]
    public void Below_OfARegisteredPurpose_IsThatOfThePrefixedPurpose(ulong bound)
    {
        var mod = NewMod("a");
        var purpose = mod.RegisterRollPurpose("n");
        var key = GameKey("mod:a/n", 1, 2, 3);

        Assert.All(
            Indices(),
            index => Assert.Equal(Random.Below(key, bound, index), mod.Below(purpose, bound, 1, 2, 3, index)));
    }

    [Theory]
    [InlineData(0UL, 1UL)]
    [InlineData(1UL, 1UL)]
    [InlineData(1UL, 3UL)]
    [InlineData(ulong.MaxValue / 2, ulong.MaxValue)]
    public void Chance_OfARegisteredPurpose_IsThatOfThePrefixedPurpose(ulong numerator, ulong denominator)
    {
        var mod = NewMod("a");
        var purpose = mod.RegisterRollPurpose("n");
        var key = GameKey("mod:a/n", 1, 2, 3);

        Assert.All(
            Indices(),
            index => Assert.Equal(
                Random.Chance(key, numerator, denominator, index),
                mod.Chance(purpose, numerator, denominator, 1, 2, 3, index)));
    }

    [Fact]
    public void RegisterRollPurpose_SameNameInTwoMods_GivesDistinctPurposesAndRolls()
    {
        var purposes = NewRegistry();
        var first = new ModRandom(Random, purposes, "a");
        var second = new ModRandom(Random, purposes, "b");

        var ofFirst = first.RegisterRollPurpose("n");
        var ofSecond = second.RegisterRollPurpose("n");

        Assert.NotEqual(ofFirst, ofSecond);
        Assert.NotEqual(first.Bits(ofFirst, 1), second.Bits(ofSecond, 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData(":")]
    [InlineData("b/n")]
    [InlineData("../b/n")]
    [InlineData("mod:b")]
    public void RegisterRollPurpose_NameThatCouldLeaveThePrefix_IsRejectedNamingModAndName(string name)
    {
        var mod = NewMod("a");

        var error = Assert.Throws<ArgumentException>(() => mod.RegisterRollPurpose(name));

        Assert.Contains("'a'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"'{name}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RegisterRollPurpose_SameNameTwice_FailsNamingModAndPurpose()
    {
        var mod = NewMod("a");
        mod.RegisterRollPurpose("n");

        var error = Assert.Throws<ArgumentException>(() => mod.RegisterRollPurpose("n"));

        Assert.Contains("'a'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'mod:a/n'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rolls_OfAPurposeNobodyRegistered_ThrowNamingTheMod()
    {
        var mod = NewMod("a");
        mod.RegisterRollPurpose("n");

        AssertEveryRollIsRejected(mod, default);
        AssertEveryRollIsRejected(mod, new ModRollPurpose(StableHash.OfText("mod:a/other")));
    }

    [Fact]
    public void Rolls_OfThePurposeOfAnotherModOrOfTheGame_Throw()
    {
        var purposes = NewRegistry();
        var mod = new ModRandom(Random, purposes, "a");
        var other = new ModRandom(Random, purposes, "b");

        AssertEveryRollIsRejected(mod, other.RegisterRollPurpose("n"));
        AssertEveryRollIsRejected(mod, new ModRollPurpose(purposes.Get(PartidaRollPurposes.Founder).Hash));
    }

    [Fact]
    public void ModApi_HasNoMemberThatGivesTheSeedOrTheKeyedRandom()
    {
        var members = typeof(IModRandom).Assembly.GetExportedTypes()
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .ToList();
        var returned = members.OfType<MethodInfo>().Select(method => method.ReturnType)
            .Concat(members.OfType<PropertyInfo>().Select(property => property.PropertyType))
            .Concat(members.OfType<FieldInfo>().Select(field => field.FieldType));

        Assert.DoesNotContain(members, member => member.Name.Contains("Seed", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(returned, type => type.Assembly == typeof(KeyedRandom).Assembly);
    }

    [Fact]
    public void Rolls_WithTheSameSeedAndAnyRegistrationOrder_AreTheSame()
    {
        (string Mod, string Name)[] registrations = [("a", "n"), ("a", "m"), ("b", "n")];

        var forward = RollEvery(registrations);
        var backward = RollEvery([.. registrations.Reverse()]);

        Assert.Equal(registrations.Select(each => forward[each]), registrations.Select(each => backward[each]));
    }

    private static Dictionary<(string Mod, string Name), ulong> RollEvery((string Mod, string Name)[] registrations)
    {
        var purposes = NewRegistry();
        var random = new KeyedRandom(WorldSeed.FromText("the-grass"));
        var mods = registrations.Select(each => each.Mod).Distinct()
            .ToDictionary(id => id, id => new ModRandom(random, purposes, id));
        var registered = registrations
            .Select(each => (each, Purpose: mods[each.Mod].RegisterRollPurpose(each.Name)))
            .ToList();

        return registered.ToDictionary(entry => entry.each, entry => mods[entry.each.Mod].Bits(entry.Purpose, 1, 2, 3));
    }

    private static void AssertEveryRollIsRejected(ModRandom mod, ModRollPurpose purpose)
    {
        Action[] rolls = [() => mod.Bits(purpose), () => mod.Below(purpose, 6), () => mod.Chance(purpose, 1, 2)];

        Assert.All(rolls, roll =>
        {
            var error = Assert.Throws<ArgumentException>(roll);
            Assert.Contains("Mod 'a' has not registered", error.Message, StringComparison.Ordinal);
        });
    }

    private static RollPurposeRegistry NewRegistry() => RollPurposeRegistry.Validate([PartidaRollPurposes.Founder]);

    private static ModRandom NewMod(string id) => new(Random, NewRegistry(), id);

    private static RollKey GameKey(string textId, ulong a, ulong b, ulong c) =>
        new(new RollPurpose(StableHash.OfText(textId)), a, b, c);

    private static IEnumerable<uint> Indices() => Enumerable.Range(0, 64).Select(index => (uint)index);
}
