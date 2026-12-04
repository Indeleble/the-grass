using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

public class ForbiddenNumericApiTests
{
    private const string Float = "System.Single";

    private static readonly Assembly Fixtures = typeof(ForbiddenNumericApiTests).Assembly;

    [Fact]
    public void Simulation_HasNoForbiddenNumericUse()
    {
        var found = ForbiddenApiScanner.Scan(
            Assembly.Load("TheGrass.Simulation"),
            ForbiddenApiScanner.ProductionFloatStorageExemptions);

        Assert.Empty(found);
    }

    // ModApi never gets exemptions (control manifest, ModApi).
    [Fact]
    public void ModApi_HasNoForbiddenNumericUse()
    {
        var found = ForbiddenApiScanner.Scan(Assembly.Load("TheGrass.ModApi"), []);

        Assert.Empty(found);
    }

    [Theory]
    [InlineData("_single")]
    [InlineData("_array")]
    [InlineData("_list")]
    public void FloatField_IsReported(string field)
    {
        AssertReported(typeof(FloatFieldFixture), field, ForbiddenUseKind.Field, Float);
    }

    [Fact]
    public void FloatParameter_IsReported()
    {
        AssertReported(
            typeof(FloatSignatureFixture), nameof(FloatSignatureFixture.TakesFloat), ForbiddenUseKind.Parameter, Float);
    }

    [Fact]
    public void FloatReturnType_IsReported()
    {
        AssertReported(
            typeof(FloatSignatureFixture), nameof(FloatSignatureFixture.ReturnsFloat), ForbiddenUseKind.ReturnType, Float);
    }

    [Fact]
    public void FloatLocal_IsReported()
    {
        AssertReported(typeof(FloatBodyFixture), nameof(FloatBodyFixture.FloatLocal), ForbiddenUseKind.Local, Float);
    }

    [Theory]
    [InlineData(nameof(FloatBodyFixture.StackOnlyCast))]
    [InlineData(nameof(FloatBodyFixture.Constant))]
    [InlineData(nameof(FloatBodyFixture.ForeignFloatResult))]
    [InlineData(nameof(FloatBodyFixture.FloatArray))]
    [InlineData(nameof(FloatBodyFixture.GenericArgument))]
    public void FloatInsideMethodBody_IsReported(string method)
    {
        AssertReported(typeof(FloatBodyFixture), method, ForbiddenUseKind.Instruction, Float);
    }

    [Fact]
    public void FloatInImplementedInterface_IsReported()
    {
        var comparer = typeof(FloatInterfaceFixture.Comparer);

        AssertReported(comparer, comparer.Name, ForbiddenUseKind.TypeDeclaration, Float);
    }

    [Theory]
    [InlineData("Exp")]
    [InlineData("Log")]
    [InlineData("Log2")]
    [InlineData("Log10")]
    [InlineData("Pow")]
    [InlineData("Sin")]
    [InlineData("Cos")]
    [InlineData("Tan")]
    [InlineData("Asin")]
    [InlineData("Acos")]
    [InlineData("Atan")]
    [InlineData("Atan2")]
    [InlineData("Sinh")]
    [InlineData("Cosh")]
    [InlineData("Tanh")]
    [InlineData("Cbrt")]
    [InlineData("FusedMultiplyAdd")]
    public void ForbiddenMathMember_IsReported(string member)
    {
        AssertReported(typeof(ForbiddenMathFixture), member, ForbiddenUseKind.Instruction, $"System.Math.{member}");
    }

    [Fact]
    public void ForbiddenMathMemberTakenAsDelegate_IsReported()
    {
        AssertReported(
            typeof(ForbiddenMathFixture),
            nameof(ForbiddenMathFixture.DelegateToExp),
            ForbiddenUseKind.Instruction,
            "System.Math.Exp");
    }

    [Fact]
    public void MathF_IsReported()
    {
        AssertReported(typeof(MathFFixture), nameof(MathFFixture.Sqrt), ForbiddenUseKind.Instruction, "System.MathF");
    }

    [Fact]
    public void Intrinsics_AreReported()
    {
        AssertReported(
            typeof(IntrinsicsFixture),
            nameof(IntrinsicsFixture.Intrinsic),
            ForbiddenUseKind.Instruction,
            "System.Runtime.Intrinsics.Vector128");
    }

    [Theory]
    [InlineData(nameof(VectorFixture.GenericVector), "System.Numerics.Vector`1")]
    [InlineData(nameof(VectorFixture.VectorHelpers), "System.Numerics.Vector")]
    public void NumericsVector_IsReported(string method, string api)
    {
        AssertReported(typeof(VectorFixture), method, ForbiddenUseKind.Instruction, api);
    }

    [Fact]
    public void AllowedMathMembers_AreNotReported()
    {
        var found = FindIn(typeof(AllowedMathFixture), []);

        Assert.Empty(found);
    }

    [Fact]
    public void ProductionExemptionList_IsEmpty()
    {
        Assert.Empty(ForbiddenApiScanner.ProductionFloatStorageExemptions);
    }

    [Fact]
    public void ExemptType_MayStoreFloat()
    {
        var found = FindIn(typeof(FloatStorageFixture), [typeof(FloatStorageFixture).FullName!]);

        Assert.Empty(found);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("FloatStorageFixture")]
    [InlineData("TheGrass.Simulation.Tests.Arquitectura")]
    public void StorageNotListedByFullName_IsReported(string? listedName)
    {
        string[] exemptions = listedName is null ? [] : [listedName];

        var found = FindIn(typeof(FloatStorageFixture), exemptions);

        Assert.Contains(found, use => use.Kind == ForbiddenUseKind.Field && use.MemberName == "Single");
        Assert.Contains(found, use => use.Kind == ForbiddenUseKind.Instruction && use.MemberName == "Write");
    }

    [Theory]
    [InlineData(nameof(LeakyStorageFixture.Expose), nameof(ForbiddenUseKind.ReturnType), Float)]
    [InlineData(nameof(LeakyStorageFixture.Accept), nameof(ForbiddenUseKind.Parameter), Float)]
    [InlineData(nameof(LeakyStorageFixture.Local), nameof(ForbiddenUseKind.Local), Float)]
    [InlineData(nameof(LeakyStorageFixture.Compute), nameof(ForbiddenUseKind.Instruction), "System.MathF")]
    [InlineData(nameof(LeakyStorageFixture.Literal), nameof(ForbiddenUseKind.Instruction), Float)]
    public void ExemptType_MayOnlyStore(string method, string kind, string api)
    {
        var found = FindIn(typeof(LeakyStorageFixture), [typeof(LeakyStorageFixture).FullName!]);

        Assert.Contains(
            found,
            use => use.MemberName == method && use.Kind == Enum.Parse<ForbiddenUseKind>(kind) && use.Api == api);
    }

    [Theory]
    [InlineData(typeof(FloatBodyFixture), nameof(FloatBodyFixture.FloatLocal))]
    [InlineData(typeof(FloatBodyFixture), nameof(FloatBodyFixture.StackOnlyCast))]
    [InlineData(typeof(StorageReaderFixture), nameof(StorageReaderFixture.ReadForeignStorage))]
    public void Exemption_DoesNotReachOtherTypes(Type type, string method)
    {
        var found = FindIn(type, [typeof(FloatStorageFixture).FullName!]);

        Assert.Contains(found, use => use.MemberName == method && use.Api == Float);
    }

    private static void AssertReported(Type type, string member, ForbiddenUseKind kind, string api)
    {
        Assert.Contains(new ForbiddenUse(type.FullName!, member, kind, api), FindIn(type, []));
    }

    private static List<ForbiddenUse> FindIn(Type type, IReadOnlyCollection<string> exemptions)
    {
        return ForbiddenApiScanner.Scan(Fixtures, exemptions)
            .Where(use => use.TypeName == type.FullName)
            .ToList();
    }
}
