using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Security.Cryptography;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

public class ForbiddenClockAndRandomTests
{
    private const string Random = "System.Random";
    private const string DateTimeType = "System.DateTime";
    private const string StringHash = "System.String.GetHashCode";
    private const string OffsetType = "System.DateTimeOffset";
    private const string StopwatchType = "System.Diagnostics.Stopwatch";
    private const string TimeProviderType = "System.TimeProvider";
    private const string CryptoRandom = "System.Security.Cryptography.RandomNumberGenerator";
    private const string ComparerHash = "System.StringComparer.GetHashCode";
    private const string EqualityHash = "System.Collections.Generic.EqualityComparer<System.String>.GetHashCode";
    private const string HashCodeType = "System.HashCode";
    private const string TextInterfaceHash = "System.Collections.Generic.IEqualityComparer<System.String>.GetHashCode";
    private const string PlainInterfaceHash = "System.Collections.IEqualityComparer.GetHashCode";
    private const string TextHolderHash = "GetHashCode of a tuple or record holding text";

    private static readonly Assembly Fixtures = typeof(ForbiddenClockAndRandomTests).Assembly;

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(ClockAndRandomFixture.NewRandom), Random)]
    [InlineData(nameof(ClockAndRandomFixture.SharedRandom), Random)]
    [InlineData(nameof(ClockAndRandomFixture.Now), DateTimeType)]
    [InlineData(nameof(ClockAndRandomFixture.NewGuid), "System.Guid.NewGuid")]
    [InlineData(nameof(ClockAndRandomFixture.Ticks), "System.Environment.get_TickCount")]
    [InlineData(nameof(ClockAndRandomFixture.LongTicks), "System.Environment.get_TickCount64")]
    [InlineData(nameof(ClockAndRandomFixture.LiteralHash), StringHash)]
    [InlineData(nameof(ClockAndRandomFixture.OffsetNow), OffsetType)]
    [InlineData(nameof(ClockAndRandomFixture.StopwatchTimestamp), StopwatchType)]
    [InlineData(nameof(ClockAndRandomFixture.ProviderTimestamp), TimeProviderType)]
    [InlineData(nameof(ClockAndRandomFixture.CryptoInteger), CryptoRandom)]
    public void ForbiddenClockOrRandomCall_IsReported(string method, string api)
    {
        AssertReported(typeof(ClockAndRandomFixture), method, ForbiddenUseKind.Instruction, api);
    }

    [Theory]
    [InlineData("_random", Random)]
    [InlineData("_moment", DateTimeType)]
    public void ForbiddenClockOrRandomField_IsReported(string field, string api)
    {
        AssertReported(typeof(ClockAndRandomFieldFixture), field, ForbiddenUseKind.Field, api);
    }

    [Fact]
    public void TypeDerivedFromRandom_IsReported()
    {
        var type = typeof(DerivedRandomFixture);

        AssertReported(type, type.Name, ForbiddenUseKind.TypeDeclaration, Random);
    }

    // Each fixture method feeds the string to GetHashCode from a different source.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(StringHashFixture.Parameter))]
    [InlineData(nameof(StringHashFixture.SecondStaticParameter))]
    [InlineData(nameof(StringHashFixture.InstanceParameter))]
    [InlineData(nameof(StringHashFixture.Field))]
    [InlineData(nameof(StringHashFixture.StaticField))]
    [InlineData(nameof(StringHashFixture.Property))]
    [InlineData(nameof(StringHashFixture.Local))]
    [InlineData(nameof(StringHashFixture.MethodResult))]
    [InlineData(nameof(StringHashFixture.ArrayElement))]
    [InlineData(nameof(StringHashFixture.ListElement))]
    [InlineData(nameof(StringHashFixture.GenericField))]
    [InlineData(nameof(StringHashFixture.NullConditional))]
    [InlineData(nameof(StringHashFixture.Coalesced))]
    [InlineData(nameof(StringHashFixture.Conditional))]
    [InlineData(nameof(StringHashFixture.ByReference))]
    [InlineData(nameof(StringHashFixture.Casted))]
    [InlineData(nameof(StringHashFixture.InsideCatch))]
    [InlineData(nameof(StringHashFixture.AsDelegate))]
    [InlineData(nameof(StringHashFixture.WithComparison))]
    [InlineData(nameof(StringHashFixture.OverSpan))]
    public void StringHashCode_IsReportedWhereverTheStringComesFrom(string method)
    {
        AssertReported(typeof(StringHashFixture), method, ForbiddenUseKind.Instruction, StringHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(ControlFlowHashFixture.AfterSwitch))]
    [InlineData(nameof(ControlFlowHashFixture.InsideFilter))]
    [InlineData(nameof(ControlFlowHashFixture.InsideFilteredHandler))]
    [InlineData(nameof(ControlFlowHashFixture.BeyondByteVariables))]
    public void StringHashCode_IsReportedThroughAnyControlFlow(string method)
    {
        AssertReported(typeof(ControlFlowHashFixture), method, ForbiddenUseKind.Instruction, StringHash);
    }

    // Guards the fixture: without these locals the wide variable opcodes would not be exercised.
    [Fact]
    public void WideVariableFixture_HasMoreLocalsThanAByteCanIndex()
    {
        var body = typeof(ControlFlowHashFixture)
            .GetMethod(nameof(ControlFlowHashFixture.BeyondByteVariables))!
            .GetMethodBody()!;

        var read = IlReader.Read(body.GetILAsByteArray()!);

        Assert.Contains(read, instruction => instruction.OpCode == ILOpCode.Ldloc && instruction.VariableIndex > byte.MaxValue);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(ErasedTextHashFixture.InObjectLocal))]
    [InlineData(nameof(ErasedTextHashFixture.LiteralInObjectLocal))]
    [InlineData(nameof(ErasedTextHashFixture.AssignedInOneBranch))]
    [InlineData(nameof(ErasedTextHashFixture.AssignedLaterInALoop))]
    [InlineData(nameof(ErasedTextHashFixture.InReassignedObjectParameter))]
    [InlineData(nameof(ErasedTextHashFixture.CopiedBetweenLocals))]
    [InlineData(nameof(ErasedTextHashFixture.InGenericLocal))]
    [InlineData(nameof(ErasedTextHashFixture.AsGenericArgument))]
    [InlineData(nameof(ErasedTextHashFixture.AsReferenceConstrainedArgument))]
    [InlineData(nameof(ErasedTextHashFixture.AsGenericDelegate))]
    [InlineData(nameof(ErasedTextHashFixture.InGenericType))]
    public void TextHashedAfterLosingItsStaticType_IsReported(string method)
    {
        AssertReported(typeof(ErasedTextHashFixture), method, ForbiddenUseKind.Instruction, StringHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(ComparerInterfaceHashFixture.Generic), TextInterfaceHash)]
    [InlineData(nameof(ComparerInterfaceHashFixture.GenericFromAParameter), TextInterfaceHash)]
    [InlineData(nameof(ComparerInterfaceHashFixture.GenericAsDelegate), TextInterfaceHash)]
    [InlineData(nameof(ComparerInterfaceHashFixture.NonGeneric), PlainInterfaceHash)]
    [InlineData(nameof(ComparerInterfaceHashFixture.NonGenericFromAParameter), PlainInterfaceHash)]
    [InlineData(nameof(ComparerInterfaceHashFixture.NonGenericOverATextTuple), PlainInterfaceHash)]
    public void TextHashThroughComparerInterface_IsReported(string method, string api)
    {
        AssertReported(typeof(ComparerInterfaceHashFixture), method, ForbiddenUseKind.Instruction, api);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(TextHolderHashFixture.Tuple))]
    [InlineData(nameof(TextHolderHashFixture.TupleParameter))]
    [InlineData(nameof(TextHolderHashFixture.NestedTuple))]
    [InlineData(nameof(TextHolderHashFixture.LongTuple))]
    [InlineData(nameof(TextHolderHashFixture.NullableTuple))]
    [InlineData(nameof(TextHolderHashFixture.ReferenceTuple))]
    [InlineData(nameof(TextHolderHashFixture.BoxedTuple))]
    [InlineData(nameof(TextHolderHashFixture.TupleAsGenericArgument))]
    [InlineData(nameof(TextHolderHashFixture.Record))]
    [InlineData(nameof(TextHolderHashFixture.RecordStruct))]
    [InlineData(nameof(TextHolderHashFixture.RecordInObjectLocal))]
    [InlineData(nameof(TextHolderHashFixture.RecordAsDelegate))]
    [InlineData(nameof(TextHolderHashFixture.RecordHoldingATuple))]
    [InlineData(nameof(TextHolderHashFixture.RecordInheritingTheText))]
    [InlineData(nameof(TextHolderHashFixture.GenericRecord))]
    public void HashOfATupleOrRecordWithText_IsReported(string method)
    {
        AssertReported(typeof(TextHolderHashFixture), method, ForbiddenUseKind.Instruction, TextHolderHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(typeof(ErasedNumberHashFixture))]
    [InlineData(typeof(AllowedComparerInterfaceFixture))]
    [InlineData(typeof(AllowedHolderHashFixture))]
    public void HashThatReachesNoText_IsNotReported(Type type)
    {
        var found = FindWithNested(type);

        Assert.Empty(found);
    }

    [Fact]
    public void HashCodeOfOtherReceivers_IsNotReported()
    {
        var found = FindIn(typeof(AllowedHashFixture));

        Assert.Empty(found);
    }

    // The compiler-generated GetHashCode of a record goes through EqualityComparer<string>.
    [Fact]
    public void RecordWithStringMember_IsNotReported()
    {
        var found = FindIn(typeof(PlainRecordFixture));

        Assert.Empty(found);
    }

    [Fact]
    public void RecordCallingStringHashCodeItself_IsReported()
    {
        AssertReported(typeof(HashingRecordFixture), "get_Key", ForbiddenUseKind.Instruction, StringHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("_offset", OffsetType)]
    [InlineData("_stopwatch", StopwatchType)]
    [InlineData("_provider", TimeProviderType)]
    [InlineData("_generator", CryptoRandom)]
    public void OtherClockOrRandomField_IsReported(string field, string api)
    {
        AssertReported(typeof(OtherClockAndRandomFieldFixture), field, ForbiddenUseKind.Field, api);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(ComparerHashFixture.Ordinal), ComparerHash)]
    [InlineData(nameof(ComparerHashFixture.IgnoringCase), ComparerHash)]
    [InlineData(nameof(ComparerHashFixture.TextAsObject), ComparerHash)]
    [InlineData(nameof(ComparerHashFixture.ComparerAsDelegate), ComparerHash)]
    [InlineData(nameof(ComparerHashFixture.DefaultEquality), EqualityHash)]
    [InlineData(nameof(ComparerHashFixture.EqualityAsDelegate), EqualityHash)]
    public void StringHashThroughComparer_IsReported(string method, string api)
    {
        AssertReported(typeof(ComparerHashFixture), method, ForbiddenUseKind.Instruction, api);
    }

    // Lambdas and local functions are user code, although the compiler marks what it emits for them.
    [Theory]
    [InlineData(nameof(ComparerHashFixture.InsideLambda))]
    [InlineData(nameof(ComparerHashFixture.InsideLocalFunction))]
    public void StringHashInsideCompilerEmittedMethod_IsReported(string method)
    {
        var found = FindWithNested(typeof(ComparerHashFixture));

        Assert.Contains(
            found,
            use => use.Api == EqualityHash && use.MemberName.Contains($"<{method}>", StringComparison.Ordinal));
    }

    [Fact]
    public void RecordHashingItsStringItself_IsReported()
    {
        AssertReported(
            typeof(OwnHashRecordFixture), nameof(GetHashCode), ForbiddenUseKind.Instruction, EqualityHash);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(HashCodeFixture.Combine))]
    [InlineData(nameof(HashCodeFixture.Accumulate))]
    public void HashCodeUse_IsReported(string method)
    {
        AssertReported(typeof(HashCodeFixture), method, ForbiddenUseKind.Instruction, HashCodeType);
    }

    [Theory]
    [InlineData(typeof(AllowedComparerFixture))]
    [InlineData(typeof(PlainRecordStructFixture))]
    public void ComparerUseThatHashesNoTextItself_IsNotReported(Type type)
    {
        var found = FindWithNested(type);

        Assert.Empty(found);
    }

    private static void AssertReported(Type type, string member, ForbiddenUseKind kind, string api)
    {
        Assert.Contains(new ForbiddenUse(type.FullName!, member, kind, api), FindIn(type));
    }

    private static List<ForbiddenUse> FindIn(Type type)
    {
        return ForbiddenApiScanner.Scan(Fixtures, [])
            .Where(use => use.TypeName == type.FullName)
            .ToList();
    }

    private static List<ForbiddenUse> FindWithNested(Type type)
    {
        return ForbiddenApiScanner.Scan(Fixtures, [])
            .Where(use => use.TypeName == type.FullName
                || use.TypeName.StartsWith($"{type.FullName}+", StringComparison.Ordinal))
            .ToList();
    }
}

// Deliberate violations: they only exist so the scanner has something to find. The banned list is wider
// than ADR-0005: it also closes other doors to the clock, to randomness and to per-process hashes.

internal static class ClockAndRandomFixture
{
    public static int NewRandom() => new Random().Next();

    public static int SharedRandom() => Random.Shared.Next();

    public static long Now() => DateTime.Now.Ticks;

    public static string NewGuid() => Guid.NewGuid().ToString();

    public static int Ticks() => Environment.TickCount;

    public static long LongTicks() => Environment.TickCount64;

    public static int LiteralHash() => "a".GetHashCode();

    public static long OffsetNow() => DateTimeOffset.UtcNow.Ticks;

    public static long StopwatchTimestamp() => Stopwatch.GetTimestamp();

    public static long ProviderTimestamp() => TimeProvider.System.GetTimestamp();

    public static int CryptoInteger() => RandomNumberGenerator.GetInt32(2);
}

internal sealed class OtherClockAndRandomFieldFixture(
    DateTimeOffset offset, Stopwatch? stopwatch, TimeProvider? provider, RandomNumberGenerator? generator)
{
    private readonly DateTimeOffset _offset = offset;
    private readonly Stopwatch? _stopwatch = stopwatch;
    private readonly TimeProvider? _provider = provider;
    private readonly RandomNumberGenerator? _generator = generator;

    public bool Touch() => _offset == default && _stopwatch is null && _provider is null && _generator is null;
}

internal static class ComparerHashFixture
{
    public static int Ordinal(string text) => StringComparer.Ordinal.GetHashCode(text);

    public static int IgnoringCase(string text) => StringComparer.OrdinalIgnoreCase.GetHashCode(text);

    public static int TextAsObject(object text) => StringComparer.Ordinal.GetHashCode(text);

    public static Func<string, int> ComparerAsDelegate() => StringComparer.Ordinal.GetHashCode;

    public static int DefaultEquality(string text) => EqualityComparer<string>.Default.GetHashCode(text);

    public static Func<string, int> EqualityAsDelegate() => EqualityComparer<string>.Default.GetHashCode;

    public static Func<string, int> InsideLambda() => text => EqualityComparer<string>.Default.GetHashCode(text);

    public static int InsideLocalFunction(string text)
    {
        return Hash(text) + Hash(text);

        static int Hash(string value) => EqualityComparer<string>.Default.GetHashCode(value);
    }
}

internal static class HashCodeFixture
{
    public static int Combine(int first, int second) => HashCode.Combine(first, second);

    public static int Accumulate(int value)
    {
        var hash = new HashCode();
        hash.Add(value);
        return hash.ToHashCode();
    }
}

internal static class AllowedComparerFixture
{
    public static int OrdinalDictionary(string key) =>
        new Dictionary<string, int>(StringComparer.Ordinal) { [key] = 1 }[key];

    public static bool OrdinalEquality(string text) =>
        StringComparer.Ordinal.Equals(text, text) && EqualityComparer<string>.Default.Equals(text, text);

    // The hash of the comparer object itself, not of a text.
    public static int OfTheComparer() => StringComparer.Ordinal.GetHashCode();

    public static int OfNumber(int number) => EqualityComparer<int>.Default.GetHashCode(number);

    // An array hashes by reference, whatever its elements are.
    public static int OfTextArray(string[] texts) => EqualityComparer<string[]>.Default.GetHashCode(texts);
}

internal sealed record OwnHashRecordFixture(string Name)
{
    public override int GetHashCode() => EqualityComparer<string>.Default.GetHashCode(Name);
}

internal readonly record struct PlainRecordStructFixture(string Name, string Other);

internal sealed class ClockAndRandomFieldFixture(Random? random, DateTime moment)
{
    private readonly Random? _random = random;
    private readonly DateTime _moment = moment;

    public bool Touch() => _random is null && _moment == default;
}

internal sealed class DerivedRandomFixture : Random;

internal sealed class StringHashFixture
{
    private static readonly string SharedText = "shared";

    private readonly string _text = "field";

    private readonly (string Name, int Count) _pair = ("pair", 1);

    private string Text => _text;

    public static int Parameter(string text) => text.GetHashCode();

    public static int SecondStaticParameter(int other, string text) => other + text.GetHashCode();

    public int InstanceParameter(string text) => _text.Length + text.GetHashCode();

    public int Field() => _text.GetHashCode();

    public static int StaticField() => SharedText.GetHashCode();

    public int Property() => Text.GetHashCode();

    public static int Local(int number)
    {
        var text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return text.GetHashCode() + text.Length;
    }

    public static int MethodResult(int[] values) => string.Join(",", values).GetHashCode();

    public static int ArrayElement(string[] texts) => texts[0].GetHashCode();

    public static int ListElement(List<string> texts) => texts[0].GetHashCode();

    public int GenericField() => _pair.Name.GetHashCode();

    public static int? NullConditional(string? text) => text?.GetHashCode();

    public static int Coalesced(string? text) => (text ?? "none").GetHashCode();

    public static int Conditional(bool first, string text, object other) =>
        (first ? text : other.ToString()!).GetHashCode();

    public static int ByReference(ref string text) => text.GetHashCode();

    public static int Casted(object value) => ((string)value).GetHashCode();

    public static int InsideCatch(string text)
    {
        try
        {
            return int.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException error)
        {
            return error.Message.GetHashCode();
        }
    }

    public static Func<int> AsDelegate(string text) => text.GetHashCode;

    public static int WithComparison(string text) => text.GetHashCode(StringComparison.Ordinal);

    public static int OverSpan(string text) => string.GetHashCode(text.AsSpan());
}

internal static class AllowedHashFixture
{
    public static int OfObject(object value) => value.GetHashCode();

    public static int OfLength(string text) => text.Length.GetHashCode();

    public static int OfNumber(int number) => number.GetHashCode();

    public static int OfGuid() => Guid.Empty.GetHashCode();

    // A string waits on the stack while another receiver is hashed.
    public static string StringBelowTheReceiver(string text, object value) => string.Concat(text, value.GetHashCode());

    public static int AfterStringBranch(bool first, string text, object value) =>
        (first ? text.Length : 0) + value.GetHashCode();
}

internal sealed record PlainRecordFixture(string Name);

internal sealed record HashingRecordFixture(string Name)
{
    public int Key => Name.GetHashCode();
}
