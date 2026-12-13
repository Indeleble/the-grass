using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// Hashes of a text that only show up across generics, comparers, delegates or fields.
public class ForbiddenTextHashTests
{
    private const string StringHash = "System.String.GetHashCode";
    private const string PlainInterfaceHash = "System.Collections.IEqualityComparer.GetHashCode";
    private const string TextHolderHash = "GetHashCode of a tuple or record holding text";

    private static readonly Assembly Fixtures = typeof(ForbiddenTextHashTests).Assembly;

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(NestedGenericHashFixture.TwoLevels))]
    [InlineData(nameof(NestedGenericHashFixture.ThreeLevels))]
    [InlineData(nameof(NestedGenericHashFixture.AsDelegate))]
    [InlineData(nameof(NestedGenericHashFixture.GenericTypeThenGenericMethod))]
    [InlineData(nameof(NestedGenericHashFixture.WithinTheSameGenericType))]
    [InlineData(nameof(NestedGenericHashFixture.Recursive))]
    [InlineData(nameof(NestedGenericHashFixture.RecursiveWithSwappedParameters))]
    [InlineData(nameof(NestedGenericHashFixture.WrappedInATuple))]
    public void TextHashedThroughSeveralGenerics_IsReported(string method)
    {
        AssertReported(typeof(NestedGenericHashFixture), method, StringHash);
    }

    [Fact]
    public void GenericsOfModApi_AreOpened()
    {
        Assert.Contains(typeof(ModApiInfo).Assembly, TextHashCalls.ForeignGenericsOpened);
    }

    // No generic of ModApi hashes anything today, so a generic of the runtime stands in for a foreign one.
    [Fact]
    public void TextHashedByAGenericOfAnOpenedAssembly_IsReported()
    {
        var found = AskedByForeignFixture([typeof(HashCode).Assembly]);

        Assert.Contains(StringHash, found);
    }

    [Fact]
    public void GenericOfAnAssemblyThatIsNotOpened_IsNotFollowed()
    {
        var found = AskedByForeignFixture([]);

        Assert.Empty(found);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(ComparerOfHolderHashFixture.DefaultOfATuple))]
    [InlineData(nameof(ComparerOfHolderHashFixture.DefaultOfARecord))]
    [InlineData(nameof(ComparerOfHolderHashFixture.InterfaceOfATuple))]
    [InlineData(nameof(ComparerOfHolderHashFixture.InterfaceOfARecord))]
    [InlineData(nameof(ComparerOfHolderHashFixture.DefaultAsDelegate))]
    [InlineData(nameof(ComparerOfHolderHashFixture.GenericDefaultOfATuple))]
    public void HashOfATextHolderThroughAComparer_IsReported(string method)
    {
        AssertReported(typeof(ComparerOfHolderHashFixture), method, TextHolderHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(GenericComparerHashFixture.Default))]
    [InlineData(nameof(GenericComparerHashFixture.Interface))]
    [InlineData(nameof(GenericComparerHashFixture.DefaultAsDelegate))]
    [InlineData(nameof(GenericComparerHashFixture.TwoLevels))]
    [InlineData(nameof(GenericComparerHashFixture.WrappedInATuple))]
    [InlineData(nameof(GenericComparerHashFixture.NonGeneric))]
    public void TextHashedByAComparerOfATypeParameter_IsReported(string method)
    {
        AssertReported(typeof(GenericComparerHashFixture), method, StringHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(PlainComparerDelegateFixture.FromAParameter))]
    [InlineData(nameof(PlainComparerDelegateFixture.FromAnOrdinalComparer))]
    public void NonGenericComparerHashAsDelegate_IsReported(string method)
    {
        AssertReported(typeof(PlainComparerDelegateFixture), method, PlainInterfaceHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(typeof(InstanceObjectFieldHashFixture), StringHash)]
    [InlineData(typeof(FieldStoredElsewhereHashFixture), StringHash)]
    [InlineData(typeof(StaticObjectFieldHashFixture), StringHash)]
    [InlineData(typeof(InitializedObjectFieldHashFixture), StringHash)]
    [InlineData(typeof(CopiedBetweenFieldsHashFixture), StringHash)]
    [InlineData(typeof(GenericObjectFieldHashFixture<>), StringHash)]
    [InlineData(typeof(LambdaCaptureHashFixture), StringHash)]
    [InlineData(typeof(IteratorHashFixture), StringHash)]
    [InlineData(typeof(AsyncHashFixture), StringHash)]
    [InlineData(typeof(TupleInObjectFieldHashFixture), TextHolderHash)]
    [InlineData(typeof(TupleFieldHashFixture), TextHolderHash)]
    public void TextHashedFromAField_IsReported(Type type, string api)
    {
        var found = FindWithNested(type);

        Assert.Contains(found, use => use.Api == api);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(typeof(AllowedNestedGenericFixture))]
    [InlineData(typeof(AllowedComparerOfNumbersFixture))]
    [InlineData(typeof(DerivedFromGenericTextRecordFixture))]
    [InlineData(typeof(AllowedObjectFieldFixture))]
    public void NewShapesThatHashNoText_AreNotReported(Type type)
    {
        var found = FindWithNested(type);

        Assert.Empty(found);
    }

    private static List<string> AskedByForeignFixture(IReadOnlyList<Assembly> opened)
    {
        var method = typeof(ForeignGenericHashFixture).GetMethod(nameof(ForeignGenericHashFixture.Combine))!;

        return GenericTextHashes.AskedBy(new MethodIl(method, method.GetMethodBody()!), opened).ToList();
    }

    private static void AssertReported(Type type, string member, string api)
    {
        Assert.Contains(
            new ForbiddenUse(type.FullName!, member, ForbiddenUseKind.Instruction, api),
            FindWithNested(type));
    }

    private static List<ForbiddenUse> FindWithNested(Type type)
    {
        return ForbiddenApiScanner.Scan(Fixtures, [])
            .Where(use => use.TypeName == type.FullName
                || use.TypeName.StartsWith($"{type.FullName}+", StringComparison.Ordinal))
            .ToList();
    }
}
