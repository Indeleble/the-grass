using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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
    private const string Space = "TheGrass.Simulation.Tests.Arquitectura.";
    private const string Fixture = Space + "SurfaceFixture";
    private const string Kind = Space + "SurfaceFixtureKind";
    private const string Base = Space + "SurfaceFixtureBase";

    private const string FillLine =
        Fixture + " method System.Void Fill<T : struct>(ref System.Int32 count, out System.Int32 filled, " +
        "in System.Int64 total, T item, System.Int32 step = 2)";

    private static readonly string[] FixtureLines =
    [
        Fixture + " constructor (System.Int32 size)",
        Fixture + " event System.EventHandler? Changed",
        Fixture + " field const System.Int32 Limit = 3",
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
        var golden = File.ReadAllLines(ModApiSurfaceGolden.Find(AppContext.BaseDirectory));

        ModApiSurfaceGolden.AssertMatches(golden, actual, ModApiInfo.Version);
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
        Assert.Contains(Variant + " method abstract System.Void Name(System.String? label = default)", actual);
    }

    // TD-067: nullability.
    [Fact]
    public void Describe_MarksNullableReferencesWhereverTheyAppear()
    {
        const string Nulls = Space + "SurfaceNulls";

        AssertSurface(
            typeof(SurfaceNulls),
            Nulls + " type sealed class",
            Nulls + " constructor ()",
            Nulls + " field System.String? Note",
            Nulls + " property System.String?[] Holes { get; }",
            Nulls + " property System.String[]? Missing { get; }",
            Nulls + " property System.String Title { get; set; }",
            Nulls + " method System.Collections.Generic.List`1[System.String?]? Names("
                + "System.Collections.Generic.Dictionary`2[System.Int32,System.String?] index, "
                + "System.ValueTuple`2[System.String?,System.Int32] pair, "
                + "System.Nullable`1[System.Collections.Generic.KeyValuePair`2[System.String,System.String?]] entry)",
            Nulls + " method System.String Plain(System.String text)",
            Nulls + " method TItem? Pick<TItem>(TItem? first, TItem second)",
            Nulls + " event System.EventHandler`1[System.String?]? Raised");
    }

    // The compiler stores the most common annotation once, on the enclosing method or type.
    [Fact]
    public void Describe_MarksNullableReferencesStoredAsTheContextOfTheType()
    {
        const string Contract = Space + "ISurfaceNullContext";

        AssertSurface(
            typeof(ISurfaceNullContext),
            Contract + " type interface",
            Contract + " method abstract System.String? First(System.String? left, System.String? right)",
            Contract + " method abstract System.String? Second(System.String? only)");
    }

    [Fact]
    public void Describe_TellsNullableGenericConstraintsApart()
    {
        const string Contract = Space + "ISurfaceNullConstraints`4[TLoose,TStrict,TMaybe,TSet]";

        AssertSurface(
            typeof(ISurfaceNullConstraints<,,,>),
            Contract + " type interface<TLoose, TStrict : class, TMaybe : class?, TSet : notnull>",
            Contract + " method abstract TMaybe Take(TStrict? strict, TLoose loose, TSet chosen)");
    }

    // TD-067: protected nested types are not exported types, but a mod that derives sees them.
    [Fact]
    public void Describe_ListsProtectedNestedTypesOfOpenTypes()
    {
        const string Outer = Space + "SurfaceNesting";

        AssertSurface(
            typeof(SurfaceNesting),
            Outer + " type class",
            Outer + " constructor ()",
            Outer + "+Guarded type protected sealed class",
            Outer + "+Guarded constructor ()",
            Outer + "+Guarded+Deeper type sealed class",
            Outer + "+Guarded+Deeper constructor ()",
            Outer + "+Mode type protected enum : System.Byte",
            Outer + "+Mode field const " + Outer + "+Mode None = 0");
    }

    // TD-067: readonly members of a mutable struct. Auto-property getters are implicitly readonly.
    [Fact]
    public void Describe_MarksReadOnlyMembersOfMutableStructs()
    {
        const string Counter = Space + "SurfaceCounter";

        AssertSurface(
            typeof(SurfaceCounter),
            Counter + " type struct",
            Counter + " property System.Int32 Auto { readonly get; set; }",
            Counter + " property System.Int32 Count { readonly get; set; }",
            Counter + " method readonly System.Int32 Peek()",
            Counter + " method System.Void Bump()");
    }

    // TD-067: ref and ref readonly.
    [Fact]
    public void Describe_TellsRefFromRefReadOnly()
    {
        const string References = Space + "SurfaceReferences";

        AssertSurface(
            typeof(SurfaceReferences),
            References + " type sealed class",
            References + " constructor ()",
            References + " method ref System.Int32 Writable()",
            References + " method ref readonly System.Int32 Shared()",
            References + " property ref System.Int32 Slot { get; }",
            References + " property ref readonly System.Int32 View { get; }",
            References + " method System.Int32 Read(ref readonly System.Int32 source)",
            References + " method System.Int32 Copy(in System.Int32 source)");
    }

    [Fact]
    public void Describe_TellsRefFieldsApart()
    {
        const string Fields = Space + "SurfaceRefFields";

        var actual = ModApiSurface.Describe([typeof(SurfaceRefFields)]);

        Assert.Contains(Fields + " field ref System.Int32 Open", actual);
        Assert.Contains(Fields + " field ref readonly System.Int32 Sealed", actual);
        Assert.Contains(Fields + " field readonly ref System.Int32 Fixed", actual);
    }

    // TD-067: required members. The compiler's own [Obsolete] on the constructors is not part of the contract.
    [Fact]
    public void Describe_MarksRequiredMembersAndTheConstructorsThatSetThem()
    {
        const string Required = Space + "SurfaceRequired";

        AssertSurface(
            typeof(SurfaceRequired),
            Required + " type class",
            Required + " constructor ()",
            Required + " constructor sets-required (System.Int32 size)",
            Required + " field required System.String Label",
            Required + " property required System.Int32 Size { get; set; }");
    }

    // TD-067: [Obsolete], and whether using the member still compiles.
    [Fact]
    public void Describe_MarksObsoleteTypesAndMembers()
    {
        const string Members = Space + "SurfaceRetired";
        const string Retired = Space + "SurfaceRetiredType";

#pragma warning disable CS0618 // The fixture is obsolete on purpose.
        var actual = ModApiSurface.Describe([typeof(SurfaceRetired), typeof(SurfaceRetiredType)]);
#pragma warning restore CS0618

        string[] expected =
        [
            Members + " type class",
            Members + " constructor ()",
            Members + " constructor obsolete (System.Int32 size)",
            Members + " field obsolete System.Int32 Old",
            Members + " property obsolete System.Int32 Size { static get; }",
            Members + " method obsolete-error static System.Void Gone()",
            Members + " event obsolete static System.EventHandler Changed",
            Retired + " type obsolete sealed class",
            Retired + " constructor ()",
        ];
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual);
    }

    // TD-067: static abstract against static virtual.
    [Fact]
    public void Describe_TellsStaticAbstractFromStaticVirtual()
    {
        const string Contract = Space + "ISurfaceStatics";

        AssertSurface(
            typeof(ISurfaceStatics),
            Contract + " type interface",
            Contract + " method static abstract System.Int32 Needed()",
            Contract + " method static virtual System.Int32 Offered()",
            Contract + " method static System.Int32 Fixed()",
            Contract + " property System.Int32 Rank { static abstract get; }");
    }

    // TD-067: a default of "" differs from null, and text never breaks the line.
    [Fact]
    public void Describe_QuotesTextDefaultsApartFromNull()
    {
        const string Contract = Space + "ISurfaceDefaults";

        AssertSurface(
            typeof(ISurfaceDefaults),
            Contract + " type interface",
            Contract + " method abstract System.Void Name(System.String empty = \"\", System.String? none = default, "
                + "System.String word = \"default\", System.Char mark = 'x', System.String lines = \"a\\r\\n\\\"b\\\\\")");
    }

    // TD-068: the value of a public constant is part of the contract: mods compile it in.
    [Fact]
    public void Describe_ListsTheValuesOfVisibleConstants()
    {
        const string Constants = Space + "SurfaceConstants";

        AssertSurface(
            typeof(SurfaceConstants),
            Constants + " type class",
            Constants + " constructor ()",
            Constants + " field const System.String Label = \"crate\"",
            Constants + " field const System.String Empty = \"\"",
            Constants + " field const System.String? Missing = default",
            Constants + " field const System.Char Mark = 'x'",
            Constants + " field const System.Char Terminator = '\\u0000'",
            Constants + " field const System.Double Share = 0.5",
            Constants + " field const System.Boolean Enabled = True",
            Constants + " field const System.Decimal Price = 1.5",
            Constants + " field const System.Int32 Version = 3",
            Constants + " field const " + Kind + " Chosen = 5",
            Constants + " field protected const System.Int64 Floor = -7");
    }

    // The closed list: these two constants change on every release and are watched elsewhere.
    [Theory]
    [InlineData("TheGrass.ModApi.ModApiInfo field const System.String Version")]
    [InlineData("TheGrass.ModApi.Numerics.DetMath field const System.Int32 Version")]
    public void Describe_VersionConstantsOfModApi_AreListedWithoutValue(string line)
    {
        var actual = ModApiSurface.Describe(Assembly.Load("TheGrass.ModApi").GetExportedTypes());

        Assert.Contains(line, actual);
    }

    // TD-070: branches of the dump that ModApi does not exercise yet.
    [Fact]
    public void Describe_ListsReferenceConstructorAndTypeConstraints()
    {
        const string Contract = Space + "ISurfaceConstraints`3[TClass,TNew,TStream]";

        AssertSurface(
            typeof(ISurfaceConstraints<,,>),
            Contract + " type interface<TClass : class, TNew : new(), "
                + "TStream : System.IComparable`1[TStream], System.IO.Stream>");
    }

    [Fact]
    public void Describe_ListsVarianceWithoutConstraints()
    {
        const string Contract = Space + "ISurfaceConverter`2[TInput,TOutput]";

        AssertSurface(
            typeof(ISurfaceConverter<,>),
            Contract + " type interface<in TInput, out TOutput>",
            Contract + " method abstract TOutput Convert(TInput input)");
    }

    [Fact]
    public void Describe_ListsIndexersWithTheirParameters()
    {
        const string Grid = Space + "SurfaceGrid";

        AssertSurface(
            typeof(SurfaceGrid),
            Grid + " type sealed class",
            Grid + " constructor ()",
            Grid + " property System.Int32 Item[System.Int32 row, System.Int32 column] { get; }",
            Grid + " property System.String Item[System.String key] { get; set; }");
    }

    [Fact]
    public void Describe_ListsRefStructs()
    {
        const string Window = Space + "SurfaceWindow";
        const string View = Space + "SurfaceView";

        AssertSurface(typeof(SurfaceWindow), Window + " type ref struct");
        AssertSurface(typeof(SurfaceView), View + " type readonly ref struct", View + " method System.Int32 Peek()");
    }

    [Fact]
    public void Describe_ListsInterfacesWithTheirBaseInterfacesAndEvents()
    {
        const string Contract = Space + "ISurfaceContract";

        AssertSurface(
            typeof(ISurfaceContract),
            Contract + " type interface : System.IDisposable",
            Contract + " event abstract System.EventHandler Changed",
            Contract + " property System.Int32 Size { abstract get; }");
    }

    [Fact]
    public void Describe_ListsProtectedFieldsAndEventsOfOpenTypes()
    {
        const string Open = Space + "SurfaceOpen";

        AssertSurface(
            typeof(SurfaceOpen),
            Open + " type class",
            Open + " constructor ()",
            Open + " field protected System.Int32 Count",
            Open + " field protected readonly System.Int32 Limit",
            Open + " field protected static System.Int32 Total",
            Open + " field protected static readonly System.Int32 Origin",
            Open + " field protected System.Int32 Shared",
            Open + " event protected System.EventHandler Changed",
            Open + " event static System.EventHandler Reset");
    }

    [Fact]
    public void AssertMatches_SameSurface_Passes()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        ModApiSurfaceGolden.AssertMatches(Golden(Recorded, actual), actual, Recorded);
    }

    [Fact]
    public void AssertMatches_AddedMember_FailsNamingTypeAndMember()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Where(line => line != FillLine));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.AssertMatches(golden, actual, Recorded));

        Assert.Contains("+ " + FillLine, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_RemovedMember_FailsNamingTypeAndMember()
    {
        const string Removed = Fixture + " property System.Int32 Weight { get; }";
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Append(Removed).Order(StringComparer.Ordinal));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.AssertMatches(golden, actual, Recorded));

        Assert.Contains("- " + Removed, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_ChangedSignature_FailsNamingBothSignatures()
    {
        string previous = FillLine.Replace("step = 2", "step = 3", StringComparison.Ordinal);
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Select(line => line == FillLine ? previous : line));

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.AssertMatches(golden, actual, Recorded));

        Assert.Contains("- " + previous, failure.Message, StringComparison.Ordinal);
        Assert.Contains("+ " + FillLine, failure.Message, StringComparison.Ordinal);
    }

    // Line by line: the same lines in another order, or one repeated, are not the golden list.
    [Fact]
    public void AssertMatches_SameLinesInAnotherOrder_Fails()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);
        var golden = Golden(Recorded, actual.Reverse());

        Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.AssertMatches(golden, actual, Recorded));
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
            () => ModApiSurfaceGolden.AssertMatches(Golden(Recorded, before), after, Recorded));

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

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.AssertMatches(golden, actual, Raised));

        Assert.Contains("Update the golden list", failure.Message, StringComparison.Ordinal);
        Assert.Contains("+ " + FillLine, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("is still", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_OnlyTheVersionChanged_FailsNamingBothVersions()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        var failure = Assert.ThrowsAny<XunitException>(
            () => ModApiSurfaceGolden.AssertMatches(Golden(Recorded, actual), actual, Raised));

        Assert.Contains(Recorded, failure.Message, StringComparison.Ordinal);
        Assert.Contains(Raised, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_ListWithoutVersionLine_FailsSayingSo()
    {
        var actual = ModApiSurface.Describe([typeof(SurfaceFixture)]);

        var failure = Assert.ThrowsAny<XunitException>(
            () => ModApiSurfaceGolden.AssertMatches([.. actual], actual, Recorded));

        Assert.Contains("# version", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertMatches_EmptyList_FailsSayingTheVersionLineIsMissing()
    {
        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.AssertMatches([], [], Recorded));

        Assert.Contains("# version", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FindGoldenList_FromTheTestOutput_FindsTheFileInTheSourceTree()
    {
        var found = ModApiSurfaceGolden.Find(AppContext.BaseDirectory);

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

        var failure = Assert.ThrowsAny<XunitException>(() => ModApiSurfaceGolden.Find(root));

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

    private static void AssertSurface(Type type, params string[] expected) =>
        Assert.Equal(expected.Order(StringComparer.Ordinal), ModApiSurface.Describe([type]));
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

// The fixtures below declare the shapes the dump must tell apart, including ones the analyzers dislike.
#pragma warning disable CA1051, CA1815, CA1822, CA2211

public sealed class SurfaceNulls
{
    public string? Note;

    public event EventHandler<string?>? Raised;

    public string?[] Holes => [Note];

    public string[]? Missing => null;

    public string Title { get; set; } = string.Empty;

    public List<string?>? Names(Dictionary<int, string?> index, (string?, int) pair, KeyValuePair<string, string?>? entry)
    {
        Raised?.Invoke(this, Note);
        return null;
    }

    public string Plain(string text) => text;

    public TItem? Pick<TItem>(TItem? first, TItem second) => first;
}

public interface ISurfaceNullContext
{
    string? First(string? left, string? right);

    string? Second(string? only);
}

public interface ISurfaceNullConstraints<TLoose, TStrict, TMaybe, TSet>
    where TStrict : class
    where TMaybe : class?
    where TSet : notnull
{
    TMaybe Take(TStrict? strict, TLoose loose, TSet chosen);
}

public class SurfaceNesting
{
    protected internal enum Mode : byte
    {
        None = 0,
    }

    // Exported types of their own: Describe receives them from the assembly.
    public sealed class Open
    {
    }

    protected sealed class Guarded
    {
        public sealed class Deeper
        {
        }
    }

    private protected sealed class Friends
    {
    }

    internal sealed class Inside
    {
    }
}

public struct SurfaceCounter
{
    private int _count;

    public int Auto { get; set; }

    public int Count
    {
        readonly get => _count;
        set => _count = value;
    }

    public readonly int Peek() => _count;

    public void Bump() => _count++;
}

public sealed class SurfaceReferences
{
    private int _value;

    public ref int Slot => ref _value;

    public ref readonly int View => ref _value;

    public ref int Writable() => ref _value;

    public ref readonly int Shared() => ref _value;

    public int Read(ref readonly int source) => source;

    public int Copy(in int source) => source;
}

public ref struct SurfaceRefFields
{
    public ref int Open;
    public ref readonly int Sealed;
    public readonly ref int Fixed;

    public SurfaceRefFields(ref int value)
    {
        Open = ref value;
        Sealed = ref value;
        Fixed = ref value;
    }
}

public class SurfaceRequired
{
    public required string Label;

    public SurfaceRequired()
    {
    }

    [SetsRequiredMembers]
    public SurfaceRequired(int size) => (Size, Label) = (size, string.Empty);

    public required int Size { get; set; }
}

public class SurfaceRetired
{
    [Obsolete("Retired.")]
    public int Old;

    public SurfaceRetired()
    {
    }

    [Obsolete("Retired.")]
    public SurfaceRetired(int size) => Old = size;

    [Obsolete("Retired.")]
    public static event EventHandler Changed
    {
        add { }
        remove { }
    }

    [Obsolete("Retired.")]
    public static int Size => 0;

    [Obsolete("Retired.", true)]
    public static void Gone()
    {
    }
}

[Obsolete("Retired.")]
public sealed class SurfaceRetiredType
{
}

public interface ISurfaceStatics
{
    static abstract int Rank { get; }

    static abstract int Needed();

    static virtual int Offered() => 0;

    static int Fixed() => 0;
}

public interface ISurfaceDefaults
{
    void Name(string empty = "", string? none = null, string word = "default", char mark = 'x', string lines = "a\r\n\"b\\");
}

public class SurfaceConstants
{
    public const string Label = "crate";
    public const string Empty = "";
    public const string? Missing = null;
    public const char Mark = 'x';
    public const char Terminator = '\0';
    public const double Share = 0.5;
    public const bool Enabled = true;
    public const decimal Price = 1.5m;
    public const int Version = 3;
    public const SurfaceFixtureKind Chosen = SurfaceFixtureKind.Other;
    protected const long Floor = -7;
}

public interface ISurfaceConstraints<TClass, TNew, TStream>
    where TClass : class
    where TNew : new()
    where TStream : Stream, IComparable<TStream>
{
}

public interface ISurfaceConverter<in TInput, out TOutput>
{
    TOutput Convert(TInput input);
}

public sealed class SurfaceGrid
{
    public int this[int row, int column] => row + column;

    public string this[string key]
    {
        get => key;
        set { }
    }
}

public ref struct SurfaceWindow
{
}

public readonly ref struct SurfaceView
{
    public int Peek() => 0;
}

public interface ISurfaceContract : IDisposable
{
    event EventHandler Changed;

    int Size { get; }
}

public class SurfaceOpen
{
    protected int Count;
    protected readonly int Limit;
    protected static int Total;
    protected static readonly int Origin;
    protected internal int Shared;
    private protected int Hidden;

    public static event EventHandler Reset
    {
        add { }
        remove { }
    }

    protected event EventHandler Changed
    {
        add { }
        remove { }
    }
}

#pragma warning restore CA1051, CA1815, CA1822, CA2211
