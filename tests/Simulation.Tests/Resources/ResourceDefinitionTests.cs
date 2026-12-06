using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

public class ResourceDefinitionTests
{
    private static readonly Mass OneKilogram = new(1_000);

    private static readonly string[] UnsortedIds = ["tierra", "lena", "piedra"];

    [Fact]
    public void Create_UnknownUnit_IsRejectedNamingTheResourceAndTheField()
    {
        var error = Assert.Throws<FormatException>(() => ResourceDefinition.Create("piedra", "toneladas", OneKilogram));

        Assert.Contains("piedra", error.Message, StringComparison.Ordinal);
        Assert.Contains("field 'unit'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1_000L)]
    public void Create_MassPerUnitNotPositive_IsRejectedNamingTheResourceAndTheField(long grams)
    {
        var error = Assert.Throws<ArgumentException>(() => ResourceDefinition.Create("piedra", "m3", new Mass(grams)));

        Assert.Contains("piedra", error.Message, StringComparison.Ordinal);
        Assert.Contains("field 'mass_per_unit_kg'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_MassPerUnitOfOneGram_IsAccepted()
    {
        var resource = ResourceDefinition.Create("piedra", "m3", new Mass(1));

        Assert.Equal(new Mass(1), resource.MassPerUnit);
        Assert.Equal(ResourceUnit.CubicMetre, resource.Unit);
    }

    [Theory]
    [InlineData(999L)]
    [InlineData(1_001L)]
    [InlineData(2_000L)]
    public void Create_KilogramResourceWithAnotherMass_IsRejectedNamingTheResourceAndTheField(long grams)
    {
        var error = Assert.Throws<ArgumentException>(() => ResourceDefinition.Create("comida", "kg", new Mass(grams)));

        Assert.Contains("comida", error.Message, StringComparison.Ordinal);
        Assert.Contains("field 'mass_per_unit_kg'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_KilogramResourceWithMassOne_IsAccepted()
    {
        var resource = ResourceDefinition.Create("comida", "kg", OneKilogram);

        Assert.Equal(ResourceUnit.Kilogram, resource.Unit);
    }

    // ADR-0026 R2: the Spanish word is no unit any more, and the error lists the English one.
    [Fact]
    public void Parse_SpanishPiece_IsRejectedListingTheEnglishUnit()
    {
        var error = Assert.Throws<FormatException>(() => ResourceUnits.Parse("pieza"));

        Assert.Contains("'piece'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("m3", ResourceUnit.CubicMetre)]
    [InlineData("kg", ResourceUnit.Kilogram)]
    [InlineData("l", ResourceUnit.Litre)]
    [InlineData("piece", ResourceUnit.Piece)]
    public void Parse_AdmittedText_GivesItsUnit(string text, ResourceUnit expected)
    {
        Assert.Equal(expected, ResourceUnits.Parse(text));
    }

    [Theory]
    [InlineData("M3")]
    [InlineData("m³")]
    [InlineData(" kg")]
    [InlineData("")]
    [InlineData("fanega")]
    public void Parse_AnyOtherText_IsAFormatError(string text)
    {
        Assert.Throws<FormatException>(() => ResourceUnits.Parse(text));
    }

    [Fact]
    public void DefaultUnit_IsNotValid()
    {
        Assert.False(Enum.IsDefined(default(ResourceUnit)));
        Assert.Throws<ArgumentOutOfRangeException>(() => default(ResourceUnit).MinimumUnitsPerUnit());
    }

    [Theory]
    [InlineData("m3", "2.5", 2_500_000L)]
    [InlineData("m3", "0.000001", 1L)]
    [InlineData("kg", "2.5", 2_500L)]
    [InlineData("l", "2.5", 25L)]
    [InlineData("piece", "3", 3L)]
    [InlineData("piece", "0", 0L)]
    public void ToMinimumUnits_ExactAmount_IsConverted(string unit, string amount, long expected)
    {
        Assert.Equal(expected, ResourceUnits.Parse(unit).ToMinimumUnits(Ratio.ParseDecimal(amount)));
    }

    [Theory]
    [InlineData("piece", "2.5")]
    [InlineData("m3", "0.0000001")]
    [InlineData("kg", "0.0001")]
    [InlineData("l", "0.05")]
    public void ToMinimumUnits_AmountFinerThanTheMinimumUnit_IsRejected(string unit, string amount)
    {
        Assert.Throws<ArgumentException>(
            () => ResourceUnits.Parse(unit).ToMinimumUnits(Ratio.ParseDecimal(amount)));
    }

    [Fact]
    public void ToMinimumUnits_NegativeAmount_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ResourceUnit.Piece.ToMinimumUnits(new Ratio(-1, 1)));
    }

    [Fact]
    public void ToMinimumUnits_AmountBeyondLong_Overflows()
    {
        Assert.Throws<OverflowException>(() => ResourceUnit.CubicMetre.ToMinimumUnits(new Ratio(long.MaxValue, 1)));
    }

    [Theory]
    [InlineData("m3", 2_600_000L, 2_000_000L, 5_200_000L)]
    [InlineData("m3", 600_000L, 150_000L, 90_000L)]
    [InlineData("kg", 1_000L, 7L, 7L)]
    [InlineData("l", 1_000L, 25L, 2_500L)]
    [InlineData("piece", 1_500L, 3L, 4_500L)]
    [InlineData("m3", 600_000L, 0L, 0L)]
    public void MassOf_WholeGrams_HasNoRemainder(string unit, long gramsPerUnit, long quantity, long grams)
    {
        var resource = ResourceDefinition.Create("recurso", unit, new Mass(gramsPerUnit));

        var mass = ResourceMass.Of(resource, quantity);

        Assert.Equal(new ResourceMass(new Mass(grams), new Ratio(0, 1)), mass);
    }

    [Fact]
    public void MassOf_FractionOfAGram_IsDeclaredAsRemainder()
    {
        // 3 cm3 at 600.001 kg/m3 weigh 3 * 600001 / 1000000 = 1.800003 g.
        var resource = ResourceDefinition.Create("madera", "m3", new Mass(600_001));

        var mass = ResourceMass.Of(resource, 3);

        Assert.Equal(new ResourceMass(new Mass(1), new Ratio(800_003, 1_000_000)), mass);
    }

    [Fact]
    public void MassOf_ProductBeyondLongWithAResultThatFits_IsExact()
    {
        var resource = ResourceDefinition.Create("piedra", "m3", new Mass(2_600_000));

        var mass = ResourceMass.Of(resource, 1_000_000_000_000_000);

        Assert.Equal(new Mass(2_600_000_000_000_000), mass.Whole);
    }

    [Fact]
    public void MassOf_ResultBeyondLong_Overflows()
    {
        var resource = ResourceDefinition.Create("piedra", "piece", new Mass(2));

        Assert.Throws<OverflowException>(() => ResourceMass.Of(resource, long.MaxValue));
    }

    [Fact]
    public void MassOf_NegativeQuantity_IsRejected()
    {
        var resource = ResourceDefinition.Create("piedra", "m3", OneKilogram);

        Assert.Throws<ArgumentOutOfRangeException>(() => ResourceMass.Of(resource, -1));
    }

    [Fact]
    public void Table_EntriesInAnotherOrder_GetTheSameIntegersAndHash()
    {
        var forward = TableOf(Entries());
        var backward = TableOf(Entries().Reverse());

        Assert.Equal("lena", backward.TextIdOf(0));
        Assert.Equal("piedra", backward.TextIdOf(1));
        Assert.Equal("tierra", backward.TextIdOf(2));
        Assert.Equal(forward.IdOf("tierra"), backward.IdOf("tierra"));
        Assert.Equal(HashOf(forward), HashOf(backward));
    }

    [Fact]
    public void Hash_TagsAndAttributesDeclaredInAnotherOrder_IsTheSame()
    {
        var one = Soil(["relleno", "construccion"], [Substrate("limo", "arcilla"), Ph(9)]);
        var other = Soil(["construccion", "relleno"], [Ph(9), Substrate("arcilla", "limo")]);

        Assert.Equal(HashOf(one), HashOf(other));
    }

    [Fact]
    public void Hash_AnyFieldChanges_IsDifferent()
    {
        ResourceDefinition[] variants =
        [
            Soil(["relleno"], [Substrate("limo"), Ph(9)]),
            Soil(["construccion"], [Substrate("limo"), Ph(9)]),
            Soil(["relleno"], [Substrate("arcilla"), Ph(9)]),
            Soil(["relleno"], [Substrate("limo"), Ph(8)]),
            Soil(["relleno"], [Substrate("limo")]),
            Soil(["relleno"], [Substrate("limo"), new ContinuousAttributeDefinition("ph", 4, 9)]),
            Soil(["relleno"], [Substrate("limo"), new ContinuousAttributeDefinition("mo_pct", 3, 9)]),
            Soil(["relleno"], [new DiscreteAttributeDefinition("origen", ["limo"]), Ph(9)]),
            ResourceDefinition.Create("tierra", "m3", OneKilogram),
            ResourceDefinition.Create("tierra", "l", OneKilogram),
            ResourceDefinition.Create("tierra", "m3", new Mass(1_001)),
        ];

        Assert.Equal(variants.Length, variants.Select(HashOf).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Definition_ListsChangedByTheCaller_DoesNotChange()
    {
        var tags = new List<string> { "relleno" };
        var values = new List<string> { "limo" };
        var resource = Soil(tags, [new DiscreteAttributeDefinition("sustrato", values)]);
        var hash = HashOf(resource);

        tags.Add("construccion");
        values.Add("arcilla");

        Assert.Equal(hash, HashOf(resource));
    }

    private static DiscreteAttributeDefinition Substrate(params string[] values) => new("sustrato", values);

    private static ContinuousAttributeDefinition Ph(double maximum) => new("ph", 3, maximum);

    private static ResourceDefinition Soil(IEnumerable<string> tags, IEnumerable<ResourceAttributeDefinition> attributes) =>
        ResourceDefinition.Create("tierra", "m3", OneKilogram) with { Tags = [.. tags], Attributes = [.. attributes] };

    private static IEnumerable<ContentEntry<ResourceDefinition>> Entries() => UnsortedIds.Select(
        id => new ContentEntry<ResourceDefinition>(id, ResourceDefinition.Create(id, "m3", OneKilogram), "base"));

    private static ContentTable<ResourceDefinition> TableOf(IEnumerable<ContentEntry<ResourceDefinition>> entries) =>
        new(entries);

    private static string HashOf(ContentTable<ResourceDefinition> table) =>
        ContentSet.Create(new Dictionary<string, object> { ["resources"] = table }).Hash;

    private static string HashOf(ResourceDefinition resource) =>
        HashOf(TableOf([new ContentEntry<ResourceDefinition>("tierra", resource, "base")]));
}
