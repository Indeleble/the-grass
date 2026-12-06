using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// TD-115: contracts that only live in annotations are part of the surface too (ADR-0021 D6).
public class ModApiSurfaceAnnotationTests
{
    private const string Space = "TheGrass.Simulation.Tests.Architecture.";
    private const string Marker = Space + "ISurfaceMarker`1";
    private const string Key = Space + "ISurfaceKey`1";
    private const string NullBase = Space + "SurfaceNullBase`1";
    private const string List = "System.Collections.Generic.List`1";

    [Theory]
    [InlineData(typeof(SurfaceNullableBases), "System.String?")]
    [InlineData(typeof(SurfaceStrictBases), "System.String")]
    public void Describe_TellsNullabilityApartInTheBaseClassAndInterfaces(Type type, string item)
    {
        var actual = ModApiSurface.Describe([type]);

        Assert.Contains(
            $"{type} type sealed class : {NullBase}[{item}], {Marker}[{List}[{item}]]", actual);
    }

    [Fact]
    public void Describe_MarksNullableArgumentsOfBaseInterfaces()
    {
        const string Contract = Space + "ISurfaceNullParents`1[T]";

        var actual = ModApiSurface.Describe([typeof(ISurfaceNullParents<>)]);

        Assert.Contains(
            $"{Contract} type interface : {Key}[System.ValueTuple`2[System.String?,System.String]], {Marker}[T?]"
                + "<T : class>",
            actual);
    }

    [Fact]
    public void Describe_TellsNullabilityApartInTypeConstraints()
    {
        const string Contract = Space + "ISurfaceNullTypeConstraints`3[TLoose,TStrict,TNested]";

        AssertSurface(
            typeof(ISurfaceNullTypeConstraints<,,>),
            Contract + " type interface<TLoose : System.IO.Stream?, TStrict : System.IO.Stream, "
                + $"TNested : {Key}[System.String?]>",
            Contract + $" method abstract System.Void Maybe<TItem : {Marker}[System.String?]>(TItem item)",
            Contract + $" method abstract System.Void Sure<TItem : {Marker}[System.String]>(TItem item)");
    }

    // Stricter than "struct": a mod that passes a struct holding references stops compiling.
    [Fact]
    public void Describe_TellsUnmanagedFromStructConstraints()
    {
        const string Contract = Space + "ISurfaceUnmanaged`1[TValue]";

        AssertSurface(typeof(ISurfaceUnmanaged<>), Contract + " type interface<TValue : unmanaged>");
    }

    [Fact]
    public void Describe_ListsNullAnalysisAttributesOfParametersAndResults()
    {
        const string Type = Space + "SurfaceAnalysedMethods";

        AssertSurface(
            typeof(SurfaceAnalysedMethods),
            Type + " type sealed class",
            Type + " constructor ()",
            Type + " field System.String? Note",
            Type + " method System.Boolean TryFind([NotNullWhen(True)] out System.String? found)",
            Type + " method System.Boolean TryTake([MaybeNullWhen(False)] out System.String taken)",
            Type + " method [NotNullIfNotNull(\"text\")] System.String? Echo(System.String? text)",
            Type + " method static [MaybeNull] System.String Lose([DisallowNull] System.String? text)",
            Type + " method System.Void Fill([AllowNull] [NotNull] ref System.String slot)",
            Type + " method static System.Void Check([DoesNotReturnIf(False)] System.Boolean condition)",
            Type + " method [DoesNotReturn] static System.Void Fail()",
            Type + " method [MemberNotNull(\"Note\")] System.Void Prepare()");
    }

    [Fact]
    public void Describe_ListsNullAnalysisAttributesOfFieldsAndProperties()
    {
        const string Type = Space + "SurfaceAnalysedState";

        AssertSurface(
            typeof(SurfaceAnalysedState),
            Type + " type sealed class",
            Type + " constructor ()",
            Type + " field [MaybeNull] System.String Loose",
            // The compiler records these two on the accessor they affect, not on the property.
            Type + " property System.String Title { get; [AllowNull] set; }",
            Type + " property System.String Found { [MaybeNull] get; }",
            Type + " property System.String Slot { [MaybeNull] get; [AllowNull] set; }",
            Type + " property [MemberNotNullWhen(True, \"Loose\")] System.Boolean Ready { get; }");
    }

    [Fact]
    public void Describe_MarksTheReceiverOfExtensionMethods()
    {
        const string Type = Space + "SurfaceExtensions";

        AssertSurface(
            typeof(SurfaceExtensions),
            Type + " type static class",
            Type + " method static System.Int32 Twice(this System.Int32 value)",
            Type + " method static System.Void Bump(this ref System.Int32 value, System.Int32 step)",
            Type + " method static System.Boolean IsBlank([NotNullWhen(False)] this System.String? text)",
            Type + " method static System.Int32 Plain(System.Int32 value)");
    }

    private static void AssertSurface(Type type, params string[] expected) =>
        Assert.Equal(expected.Order(StringComparer.Ordinal), ModApiSurface.Describe([type]));
}

// The fixtures below declare the shapes the dump must tell apart, including ones the analyzers dislike.
#pragma warning disable CA1021, CA1040, CA1045, CA1051, CA1822

public interface ISurfaceMarker<T>
{
}

public interface ISurfaceKey<T>
{
}

public class SurfaceNullBase<T>
{
}

public sealed class SurfaceNullableBases : SurfaceNullBase<string?>, ISurfaceMarker<List<string?>>
{
}

public sealed class SurfaceStrictBases : SurfaceNullBase<string>, ISurfaceMarker<List<string>>
{
}

public interface ISurfaceNullParents<T> : ISurfaceMarker<T?>, ISurfaceKey<(string?, string)>
    where T : class
{
}

public interface ISurfaceNullTypeConstraints<TLoose, TStrict, TNested>
    where TLoose : Stream?
    where TStrict : Stream
    where TNested : ISurfaceKey<string?>
{
    void Maybe<TItem>(TItem item)
        where TItem : ISurfaceMarker<string?>;

    void Sure<TItem>(TItem item)
        where TItem : ISurfaceMarker<string>;
}

public interface ISurfaceUnmanaged<TValue>
    where TValue : unmanaged
{
}

public sealed class SurfaceAnalysedMethods
{
    public string? Note;

    public static void Check([DoesNotReturnIf(false)] bool condition)
    {
        if (!condition)
        {
            Fail();
        }
    }

    [DoesNotReturn]
    public static void Fail() => throw new InvalidOperationException();

    [return: MaybeNull]
    public static string Lose([DisallowNull] string? text) => text;

    public bool TryFind([NotNullWhen(true)] out string? found)
    {
        found = Note;
        return found is not null;
    }

    public bool TryTake([MaybeNullWhen(false)] out string taken)
    {
        taken = Note;
        return taken is not null;
    }

    [return: NotNullIfNotNull(nameof(text))]
    public string? Echo(string? text) => text;

    public void Fill([AllowNull][NotNull] ref string slot) => slot ??= string.Empty;

    [MemberNotNull(nameof(Note))]
    public void Prepare() => Note = string.Empty;
}

public sealed class SurfaceAnalysedState
{
    [MaybeNull]
    public string Loose;

    private string _text = string.Empty;

    [AllowNull]
    public string Title
    {
        get => _text;
        set => _text = value ?? string.Empty;
    }

    [MaybeNull]
    public string Found => Loose;

    public string Slot
    {
        [return: MaybeNull]
        get => _text;
        [param: AllowNull]
        set => _text = value ?? string.Empty;
    }

    [MemberNotNullWhen(true, nameof(Loose))]
    public bool Ready => Loose is not null;
}

public static class SurfaceExtensions
{
    public static int Twice(this int value) => value * 2;

    public static void Bump(this ref int value, int step) => value += step;

    public static bool IsBlank([NotNullWhen(false)] this string? text) => string.IsNullOrWhiteSpace(text);

    public static int Plain(int value) => value;
}

#pragma warning restore CA1021, CA1040, CA1045, CA1051, CA1822
