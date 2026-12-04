using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

public class ForbiddenClockAndRandomTests
{
    private const string Random = "System.Random";
    private const string DateTimeType = "System.DateTime";
    private const string StringHash = "System.String.GetHashCode";

    private static readonly Assembly Fixtures = typeof(ForbiddenClockAndRandomTests).Assembly;

    [Fact]
    public void Simulation_HasNoForbiddenClockOrRandomUse()
    {
        var found = ForbiddenApiScanner.Scan(
            Assembly.Load("TheGrass.Simulation"),
            ForbiddenApiScanner.ProductionFloatStorageExemptions);

        Assert.Empty(found);
    }

    [Fact]
    public void ModApi_HasNoForbiddenClockOrRandomUse()
    {
        var found = ForbiddenApiScanner.Scan(Assembly.Load("TheGrass.ModApi"), []);

        Assert.Empty(found);
    }

    [Theory]
    [InlineData(nameof(ClockAndRandomFixture.NewRandom), Random)]
    [InlineData(nameof(ClockAndRandomFixture.SharedRandom), Random)]
    [InlineData(nameof(ClockAndRandomFixture.Now), DateTimeType)]
    [InlineData(nameof(ClockAndRandomFixture.NewGuid), "System.Guid.NewGuid")]
    [InlineData(nameof(ClockAndRandomFixture.Ticks), "System.Environment.get_TickCount")]
    [InlineData(nameof(ClockAndRandomFixture.LongTicks), "System.Environment.get_TickCount64")]
    [InlineData(nameof(ClockAndRandomFixture.LiteralHash), StringHash)]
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
}

// Deliberate violations of ADR-0005: they only exist so the scanner has something to find.

internal static class ClockAndRandomFixture
{
    public static int NewRandom() => new Random().Next();

    public static int SharedRandom() => Random.Shared.Next();

    public static long Now() => DateTime.Now.Ticks;

    public static string NewGuid() => Guid.NewGuid().ToString();

    public static int Ticks() => Environment.TickCount;

    public static long LongTicks() => Environment.TickCount64;

    public static int LiteralHash() => "a".GetHashCode();
}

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
