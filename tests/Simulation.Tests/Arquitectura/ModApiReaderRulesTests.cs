using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// ADR-0021 D7: a ModApi reader hands out values; creating and destroying entities is done by commands.
public class ModApiReaderRulesTests
{
    private static Type[] ModApiTypes => Assembly.Load("TheGrass.ModApi").GetExportedTypes();

    [Fact]
    public void ModApi_Readers_OnlyHandOutValues()
    {
        var violations = ModApiReaderRules.Readers(ModApiTypes).SelectMany(ModApiReaderRules.ReaderViolations);

        Assert.Empty(violations);
    }

    [Fact]
    public void ModApi_Surface_HasNoEntityLifecycleNorColumns()
    {
        var violations = ModApiTypes.SelectMany(ModApiReaderRules.LifecycleViolations);

        Assert.Empty(violations);
    }

    [Fact]
    public void Readers_AreTheInterfacesNamedAsReaders()
    {
        var readers = ModApiReaderRules.Readers(
            [typeof(IConformingFixtureReader), typeof(IColumnFixture), typeof(ReaderFixtureValue)]);

        Assert.Equal([typeof(IConformingFixtureReader)], readers);
    }

    [Fact]
    public void ReaderViolations_ValuesAndImmutableSnapshots_AreAccepted()
    {
        Assert.Empty(ModApiReaderRules.ReaderViolations(typeof(IConformingFixtureReader)));
    }

    [Theory]
    [InlineData(typeof(ISetterFixtureReader), "Day")]
    [InlineData(typeof(IInitFixtureReader), "Day")]
    [InlineData(typeof(IIndexerSetterFixtureReader), "Item")]
    [InlineData(typeof(IArrayFixtureReader), "Ids")]
    [InlineData(typeof(IListFixtureReader), "Ids")]
    [InlineData(typeof(IReadOnlyListFixtureReader), "Ids")]
    [InlineData(typeof(ILazyFixtureReader), "Ids")]
    [InlineData(typeof(ISpanFixtureReader), "Ids")]
    [InlineData(typeof(IImmutableOfArraysFixtureReader), "Rows")]
    [InlineData(typeof(ISimulationTypeFixtureReader), "Emitter")]
    [InlineData(typeof(IFloatingPointFixtureReader), "Level")]
    [InlineData(typeof(IClassFixtureReader), "Find")]
    [InlineData(typeof(IGenericFixtureReader), "Find")]
    [InlineData(typeof(ILeakyValueFixtureReader), "Find")]
    [InlineData(typeof(IOutArrayFixtureReader), "TryGet")]
    [InlineData(typeof(IRefReturnFixtureReader), "Day")]
    [InlineData(typeof(IVoidFixtureReader), "Reset")]
    [InlineData(typeof(IEventFixtureReader), "Changed")]
    [InlineData(typeof(IInheritingFixtureReader), "Day")]
    [InlineData(typeof(ICollectionFixtureReader), "GetEnumerator")]
    public void ReaderViolations_BrokenRule_NamesTheMember(Type reader, string member)
    {
        var violations = ModApiReaderRules.ReaderViolations(reader);

        Assert.Contains(violations, violation => violation.StartsWith($"{reader.Name}.{member}:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(typeof(ICreatingFixture), "ICreatingFixture.CreateEntity:")]
    [InlineData(typeof(IDestroyingFixture), "IDestroyingFixture.DestroyEntity:")]
    [InlineData(typeof(IAttachingFixture), "IAttachingFixture.AttachData:")]
    [InlineData(typeof(IColumnFixture), "IColumnFixture.ColumnCount:")]
    [InlineData(typeof(FixtureColumn<>), "FixtureColumn`1:")]
    public void LifecycleViolations_DirectLifecycleOrStorage_NamesTheMember(Type type, string expected)
    {
        var violations = ModApiReaderRules.LifecycleViolations(type);

        Assert.Contains(violations, violation => violation.StartsWith(expected, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(typeof(IEntityCommandsFixture))]
    [InlineData(typeof(IGrowingFixture))]
    public void LifecycleViolations_CommandsAndUnrelatedNames_AreAccepted(Type type)
    {
        Assert.Empty(ModApiReaderRules.LifecycleViolations(type));
    }
}
