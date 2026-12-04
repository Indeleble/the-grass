using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using TheGrass.ModApi;
using Xunit;
using Xunit.Sdk;

namespace TheGrass.Simulation.Tests.Arquitectura;

public class ModApiSurfaceTests
{
    private const string Recorded = "0.4.0";
    private const string Raised = "0.5.0";
    private const string Fixture = "TheGrass.Simulation.Tests.Arquitectura.SurfaceFixture";
    private const string Kind = "TheGrass.Simulation.Tests.Arquitectura.SurfaceFixtureKind";
    private const string Base = "TheGrass.Simulation.Tests.Arquitectura.SurfaceFixtureBase";

    private const string FillLine =
        Fixture + " method System.Void Fill<T : struct>(ref System.Int32 count, out System.Int32 filled, " +
        "in System.Int64 total, T item, System.Int32 step = 2)";

    private static readonly string[] FixtureLines =
    [
        Fixture + " constructor (System.Int32 size)",
        Fixture + " event System.EventHandler Changed",
        Fixture + " field const System.Int32 Limit",
        Fixture + " field static readonly System.Int64 Origin",
        FillLine,
        Fixture + " method static System.Int32 Twice(params System.Int32[] values)",
        Fixture + " property System.Int32 Seed { get; init; }",
        Fixture + " property System.Int32 Size { get; }",
        Fixture + " type sealed class : System.IDisposable",
        Fixture + " method System.Void Dispose()",
    ];

    [Fact]
    public void ModApi_SurfaceMatchesTheGoldenList()
    {
        var actual = ModApiSurface.Describe(Assembly.Load("TheGrass.ModApi").GetExportedTypes());
        var golden = File.ReadAllLines(ModApiSurface.FindGoldenList(AppContext.BaseDirectory));

        ModApiSurface.AssertMatches(golden, actual, ModApiInfo.Version);
    }

    [Fact]
    public void Describe_ListsOnlyVisibleMembersWithTheirSignatures()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        Assert.Equal(FixtureLines.Order(StringComparer.Ordinal), actual);
    }

    [Fact]
    public void Describe_ListsEnumValuesAndProtectedMembersOfOpenTypes()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixtureKind), typeof(SurfaceFixtureBase)]);

        Assert.Contains(Kind + " type enum : System.Byte", actual);
        Assert.Contains(Kind + " field const " + Kind + " Other = 5", actual);
        Assert.Contains(Base + " type abstract class", actual);
        Assert.Contains(Base + " method protected abstract System.Void Advance()", actual);
        Assert.DoesNotContain(actual, line => line.Contains("value__", StringComparison.Ordinal));
    }

    [Fact]
    public void Describe_ListsGenericConstraintsVarianceAndNullDefaults()
    {
        const string Variant = "TheGrass.Simulation.Tests.Arquitectura.ISurfaceFixtureVariance`2[TInput,TOutput]";

        var actual = ModApiSurface.Describe([typeof(ISurfaceFixtureVariance<,>)]);

        Assert.Contains(
            Variant + " type interface<in TInput : class, System.IDisposable, new(), out TOutput>", actual);
        Assert.Contains(Variant + " method abstract System.Void Name(System.String label = default)", actual);
    }

    [Fact]
    public void AssertMatches_SameSurface_Passes()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        ModApiSurface.AssertMatches(Golden(Recorded, actual), actual, Recorded);
    }

    [Fact]
    public void AssertMatches_AddedMember_FailsNamingTypeAndMember()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Where(line => line != FillLine));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurface.AssertMatches(golden, actual, Recorded));

        Assert.Contains("+ " + FillLine, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_RemovedMember_FailsNamingTypeAndMember()
    {
        const string Removed = Fixture + " property System.Int32 Weight { get; }";
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Append(Removed).Order(StringComparer.Ordinal));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurface.AssertMatches(golden, actual, Recorded));

        Assert.Contains("- " + Removed, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_ChangedSignature_FailsNamingBothSignatures()
    {
        string previous = FillLine.Replace("step = 2", "step = 3", StringComparison.Ordinal);
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Select(line => line == FillLine ? previous : line));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurface.AssertMatches(golden, actual, Recorded));

        Assert.Contains("- " + previous, failure.Message, StringComparison.Ordinal);
        Assert.Contains("+ " + FillLine, failure.Message, StringComparison.Ordinal);
    }

    // Line by line: the same lines in another order, or one repeated, are not the golden list.
    [Fact]
    public void AssertMatches_SameLinesInAnotherOrder_Fails()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Reverse());

        Assert.ThrowsAny<XunitException>(() => ModApiSurface.AssertMatches(golden, actual, Recorded));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AssertMatches_SurfaceChangedWithTheSameVersion_FailsSayingSo(bool isAddition)
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        IReadOnlyList<string> without = [.. actual.Where(line => line != FillLine)];
        var before = isAddition ? without : actual;
        var after = isAddition ? actual : without;

        var failure = Assert.ThrowsAny<XunitException>(
            () => ModApiSurface.AssertMatches(Golden(Recorded, before), after, Recorded));

        Assert.Contains(
            "The public surface changed but ModApiInfo.Version is still " + Recorded,
            failure.Message,
            StringComparison.Ordinal);
        Assert.Contains((isAddition ? "+ " : "- ") + FillLine, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_SurfaceAndVersionChanged_FailsAskingOnlyToUpdateTheList()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Where(line => line != FillLine));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurface.AssertMatches(golden, actual, Raised));

        Assert.Contains("Update the golden list", failure.Message, StringComparison.Ordinal);
        Assert.Contains("+ " + FillLine, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("is still", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_OnlyTheVersionChanged_FailsNamingBothVersions()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        var failure = Assert.ThrowsAny<XunitException>(
            () => ModApiSurface.AssertMatches(Golden(Recorded, actual), actual, Raised));

        Assert.Contains(Recorded, failure.Message, StringComparison.Ordinal);
        Assert.Contains(Raised, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_ListWithoutVersionLine_FailsSayingSo()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        var failure = Assert.ThrowsAny<XunitException>(
            () => ModApiSurface.AssertMatches([.. actual], actual, Recorded));

        Assert.Contains("# version", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_EmptyList_FailsSayingTheVersionLineIsMissing()
    {
        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurface.AssertMatches([], [], Recorded));

        Assert.Contains("# version", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FindGoldenList_FromTheTestOutput_FindsTheFileInTheSourceTree()
    {
        var found = ModApiSurface.FindGoldenList(AppContext.BaseDirectory);

        Assert.True(File.Exists(found), found);
        Assert.EndsWith(
            Path.Combine("tests", "Simulation.Tests", "Arquitectura", "modapi-superficie.txt"),
            found,
            StringComparison.Ordinal);
    }

    [Fact]
    public void FindGoldenList_OutsideTheSourceTree_FailsNamingTheStartDirectory()
    {
        var root = Path.GetPathRoot(AppContext.BaseDirectory)!;

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurface.FindGoldenList(root));

        Assert.Contains(root, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_DoesNotDependOnTheOrderOfTheTypes()
    {
        Type[] types = Assembly.Load("TheGrass.ModApi").GetExportedTypes();

        var forward = ModApiSurface.Describe(types);
        var backward = ModApiSurface.Describe(types.Reverse());

        Assert.Equal(forward, backward);
        Assert.Equal(forward.Order(StringComparer.Ordinal), forward);
    }

    [Fact]
    public void Version_IsSemanticWithMajorZero()
    {
        Assert.Matches(@"^0\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z", ModApiInfo.Version);
    }

    [Fact]
    public void AssemblyVersion_IsMajorMinorOfTheApiVersion()
    {
        Assert.True(System.Version.TryParse(ModApiInfo.Version, out var declared), "ModApiInfo.Version does not parse.");

        var assembly = Assembly.Load("TheGrass.ModApi").GetName().Version;

        Assert.Equal(new System.Version(declared.Major, declared.Minor, 0, 0), assembly);
    }

    // The project file repeats the version: the SDK writes <Version> as the informational version.
    [Fact]
    public void PackageVersion_IsTheApiVersion()
    {
        var informational = Assembly.Load("TheGrass.ModApi")
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

        // The SDK appends "+<commit>" as build metadata.
        Assert.Equal(ModApiInfo.Version, informational.Split('+')[0]);
    }

    private static string[] Golden(string version, IEnumerable<string> lines) => ["# version " + version, .. lines];
}

public sealed class SurfaceFixture : IDisposable
{
    public const int Limit = 3;

    public static readonly long Origin;

    internal readonly int Hidden;

    public SurfaceFixture(int size) => (Size, Hidden) = (size, size);

    public event EventHandler? Changed;

    public int Size { get; }

    public int Seed { get; init; }

    public static int Twice(params int[] values) => values.Length * 2;

    public void Fill<T>(ref int count, out int filled, in long total, T item, int step = 2)
        where T : struct
    {
        filled = count + step + Hidden + (int)total + item.GetHashCode();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
    }
}

public interface ISurfaceFixtureVariance<in TInput, out TOutput>
    where TInput : class, IDisposable, new()
{
    void Name(string? label = null);
}

public enum SurfaceFixtureKind : byte
{
    None = 0,
    Other = 5,
}

public abstract class SurfaceFixtureBase
{
    protected abstract void Advance();
}
