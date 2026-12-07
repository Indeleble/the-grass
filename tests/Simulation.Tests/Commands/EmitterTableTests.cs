using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class EmitterTableTests
{
    private static readonly string[] MixedCaseInOrdinalOrder = ["Z", "a", "b"];
    private static readonly string[] CultureSensitiveInOrdinalOrder = ["I", "i", "z"];

    [Theory]
    [InlineData("a", "Z", "b")]
    [InlineData("b", "a", "Z")]
    [InlineData("Z", "b", "a")]
    public void Indices_AnyRegistrationOrder_FollowOrdinalComparison(string first, string second, string third)
    {
        var table = new EmitterTable([first, second, third], [third, second, first]);

        Assert.Equal([0, 1, 2], MixedCaseInOrdinalOrder.Select(id => table.OfSystem(id).OrderIndex));
        Assert.Equal([0, 1, 2], MixedCaseInOrdinalOrder.Select(id => table.OfMod(id).OrderIndex));
    }

    [Theory]
    [InlineData("es-ES")]
    [InlineData("tr-TR")]
    public void Indices_UnderAnyCulture_FollowOrdinalComparison(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            var table = new EmitterTable(["i", "I", "z"], []);

            Assert.Equal([0, 1, 2], CultureSensitiveInOrdinalOrder.Select(id => table.OfSystem(id).OrderIndex));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Indices_OneModMore_LeaveTheSystemsAsTheyWere()
    {
        string[] systems = ["resources", "soil"];
        var before = new EmitterTable(systems, ["wells"]);

        var after = new EmitterTable(systems, ["wells", "bees"]);

        Assert.All(systems, id => Assert.Equal(before.OfSystem(id), after.OfSystem(id)));
    }

    [Fact]
    public void Create_SameIdAsSystemAndAsMod_NumbersEachSpaceOnItsOwn()
    {
        var table = new EmitterTable(["resources", "soil"], ["soil"]);

        Assert.Equal(new EmitterId(1), table.OfSystem("soil"));
        Assert.Equal(new EmitterId(0), table.OfMod("soil"));
    }

    [Fact]
    public void Create_RepeatedSystemId_FailsNamingIt()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new EmitterTable(["soil", "water", "soil"], []));

        Assert.Contains("'soil'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_RepeatedModId_FailsNamingIt()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new EmitterTable([], ["bees", "bees"]));

        Assert.Contains("'bees'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_EmptySystemId_Fails()
    {
        Assert.Throws<ArgumentException>(() => new EmitterTable(["soil", ""], []));
    }

    [Fact]
    public void Create_EmptyModId_Fails()
    {
        Assert.Throws<ArgumentException>(() => new EmitterTable([], [""]));
    }

    [Fact]
    public void Of_UnknownId_FailsNamingIt()
    {
        var table = new EmitterTable(["soil"], ["bees"]);

        var system = Assert.Throws<KeyNotFoundException>(() => table.OfSystem("bees"));
        var mod = Assert.Throws<KeyNotFoundException>(() => table.OfMod("soil"));

        Assert.Contains("'bees'", system.Message, StringComparison.Ordinal);
        Assert.Contains("'soil'", mod.Message, StringComparison.Ordinal);
    }
}
