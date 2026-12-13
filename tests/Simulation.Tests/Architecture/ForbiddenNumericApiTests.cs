using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

public class ForbiddenNumericApiTests
{
    private const string Float = "System.Single";

    private static readonly Assembly Fixtures = typeof(ForbiddenNumericApiTests).Assembly;

    // One scan covers every banned list. ModApi never gets exemptions (control manifest, ModApi).
    [Theory]
    [InlineData("TheGrass.Simulation", true)]
    [InlineData("TheGrass.ModApi", false)]
    public void ProductionAssembly_HasNoForbiddenUse(string assemblyName, bool mayExempt)
    {
        var found = ForbiddenApiScanner.Scan(
            Assembly.Load(assemblyName),
            mayExempt ? ForbiddenApiScanner.ProductionFloatStorageExemptions : []);

        Assert.Empty(found);
    }

    [Trait("Category", "Slow")]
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

    [Trait("Category", "Slow")]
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

    [Trait("Category", "Slow")]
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
    [InlineData("SinCos")]
    [InlineData("Asinh")]
    [InlineData("Acosh")]
    [InlineData("Atanh")]
    [InlineData("ReciprocalEstimate")]
    [InlineData("ReciprocalSqrtEstimate")]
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

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("Exp")]
    [InlineData("ExpM1")]
    [InlineData("Exp2")]
    [InlineData("Exp2M1")]
    [InlineData("Exp10")]
    [InlineData("Exp10M1")]
    [InlineData("Log")]
    [InlineData("LogP1")]
    [InlineData("Log2")]
    [InlineData("Log2P1")]
    [InlineData("Log10")]
    [InlineData("Log10P1")]
    [InlineData("Pow")]
    [InlineData("Sin")]
    [InlineData("Cos")]
    [InlineData("Tan")]
    [InlineData("SinCos")]
    [InlineData("SinPi")]
    [InlineData("CosPi")]
    [InlineData("TanPi")]
    [InlineData("SinCosPi")]
    [InlineData("Asin")]
    [InlineData("Acos")]
    [InlineData("Atan")]
    [InlineData("Atan2")]
    [InlineData("AsinPi")]
    [InlineData("AcosPi")]
    [InlineData("AtanPi")]
    [InlineData("Atan2Pi")]
    [InlineData("Sinh")]
    [InlineData("Cosh")]
    [InlineData("Tanh")]
    [InlineData("Asinh")]
    [InlineData("Acosh")]
    [InlineData("Atanh")]
    [InlineData("Cbrt")]
    [InlineData("Hypot")]
    [InlineData("RootN")]
    [InlineData("FusedMultiplyAdd")]
    [InlineData("ReciprocalEstimate")]
    [InlineData("ReciprocalSqrtEstimate")]
    public void ForbiddenDoubleMember_IsReported(string member)
    {
        AssertReported(typeof(ForbiddenDoubleFixture), member, ForbiddenUseKind.Instruction, $"System.Double.{member}");
    }

    [Fact]
    public void ForbiddenDoubleMemberTakenAsDelegate_IsReported()
    {
        AssertReported(
            typeof(ForbiddenDoubleFixture),
            nameof(ForbiddenDoubleFixture.DelegateToExp),
            ForbiddenUseKind.Instruction,
            "System.Double.Exp");
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(GenericMathFixture.Exponential), "IExponentialFunctions`1.Exp")]
    [InlineData(nameof(GenericMathFixture.Logarithmic), "ILogarithmicFunctions`1.Log")]
    [InlineData(nameof(GenericMathFixture.Power), "IPowerFunctions`1.Pow")]
    [InlineData(nameof(GenericMathFixture.Trigonometric), "ITrigonometricFunctions`1.Sin")]
    [InlineData(nameof(GenericMathFixture.Hyperbolic), "IHyperbolicFunctions`1.Sinh")]
    [InlineData(nameof(GenericMathFixture.Root), "IRootFunctions`1.Cbrt")]
    [InlineData(nameof(GenericMathFixture.Ieee754), "IFloatingPointIeee754`1.FusedMultiplyAdd")]
    [InlineData(nameof(GenericMathFixture.InheritedThroughIeee754), "IExponentialFunctions`1.Exp")]
    public void ForbiddenMemberThroughNumericsInterface_IsReported(string method, string api)
    {
        AssertReported(typeof(GenericMathFixture), method, ForbiddenUseKind.Instruction, $"System.Numerics.{api}");
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("Vector2")]
    [InlineData("Vector3")]
    [InlineData("Vector4")]
    [InlineData("Quaternion")]
    [InlineData("Plane")]
    [InlineData("Matrix3x2")]
    [InlineData("Matrix4x4")]
    public void NumericsFloatStruct_IsReportedAsFieldParameterAndLocal(string type)
    {
        var api = $"System.Numerics.{type}";

        AssertReported(typeof(NumericsStructFieldFixture), type, ForbiddenUseKind.Field, api);
        AssertReported(typeof(NumericsStructParameterFixture), $"Takes{type}", ForbiddenUseKind.Parameter, api);
        AssertReported(typeof(NumericsStructLocalFixture), $"Local{type}", ForbiddenUseKind.Local, api);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("Complex", "System.Numerics.Complex")]
    [InlineData("Half", "System.Half")]
    [InlineData("NFloat", "System.Runtime.InteropServices.NFloat")]
    public void WideNumericType_IsReportedAsFieldParameterAndLocal(string type, string api)
    {
        AssertReported(typeof(WideNumericFieldFixture), type, ForbiddenUseKind.Field, api);
        AssertReported(typeof(WideNumericParameterFixture), $"Takes{type}", ForbiddenUseKind.Parameter, api);
        AssertReported(typeof(WideNumericLocalFixture), $"Local{type}", ForbiddenUseKind.Local, api);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(WideNumericCallFixture.ComplexExp), "System.Numerics.Complex")]
    [InlineData(nameof(WideNumericCallFixture.HalfSin), "System.Half")]
    [InlineData(nameof(WideNumericCallFixture.NFloatPow), "System.Runtime.InteropServices.NFloat")]
    public void CallToWideNumericMember_IsReported(string method, string api)
    {
        AssertReported(typeof(WideNumericCallFixture), method, ForbiddenUseKind.Instruction, api);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(BigIntegerLogFixture.Natural), "Log")]
    [InlineData(nameof(BigIntegerLogFixture.WithBase), "Log")]
    [InlineData(nameof(BigIntegerLogFixture.Decimal), "Log10")]
    [InlineData(nameof(BigIntegerLogFixture.DelegateToLog10), "Log10")]
    public void BigIntegerLogarithm_IsReported(string method, string member)
    {
        AssertReported(
            typeof(BigIntegerLogFixture), method, ForbiddenUseKind.Instruction, $"System.Numerics.BigInteger.{member}");
    }

    [Fact]
    public void OtherBigIntegerMembers_AreNotReported()
    {
        var found = FindIn(typeof(AllowedBigIntegerFixture), []);

        Assert.Empty(found);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Flow), nameof(ForbiddenUseKind.Field), "System.Numerics.Vector2")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Compute), nameof(ForbiddenUseKind.Instruction), "System.Double.Exp")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Level), nameof(ForbiddenUseKind.Field), "System.Half")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Logarithm), nameof(ForbiddenUseKind.Instruction), "System.Numerics.BigInteger.Log")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Stamp), nameof(ForbiddenUseKind.Instruction), "System.Diagnostics.Stopwatch")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Mix), nameof(ForbiddenUseKind.Instruction), "System.HashCode")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Key), nameof(ForbiddenUseKind.Instruction), "System.StringComparer.GetHashCode")]
    [InlineData(nameof(StorageWithBannedNumericsFixture.Key), nameof(ForbiddenUseKind.Instruction), "System.Collections.Generic.EqualityComparer<System.String>.GetHashCode")]
    public void ExemptType_MayNotUseBannedNumerics(string member, string kind, string api)
    {
        var type = typeof(StorageWithBannedNumericsFixture);

        var found = FindIn(type, [type.FullName!]);

        Assert.Contains(new ForbiddenUse(type.FullName!, member, Enum.Parse<ForbiddenUseKind>(kind), api), found);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void AllowedDoubleMembersAndBigInteger_AreNotReported()
    {
        var found = FindIn(typeof(AllowedDoubleFixture), []);

        Assert.Empty(found);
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

    [Trait("Category", "Slow")]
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
    public void ProductionExemptionList_HoldsOnlyTheWaterState()
    {
        Assert.Equal(
            ["TheGrass.Simulation.Water.WaterState"], ForbiddenApiScanner.ProductionFloatStorageExemptions);
    }

    [Fact]
    public void ExemptType_MayStoreFloat()
    {
        var found = FindIn(typeof(FloatStorageFixture), [typeof(FloatStorageFixture).FullName!]);

        Assert.Empty(found);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(null)]
    [InlineData("FloatStorageFixture")]
    [InlineData("TheGrass.Simulation.Tests.Architecture")]
    public void StorageNotListedByFullName_IsReported(string? listedName)
    {
        string[] exemptions = listedName is null ? [] : [listedName];

        var found = FindIn(typeof(FloatStorageFixture), exemptions);

        Assert.Contains(found, use => use.Kind == ForbiddenUseKind.Field && use.MemberName == "Single");
        Assert.Contains(found, use => use.Kind == ForbiddenUseKind.Instruction && use.MemberName == "Write");
    }

    [Trait("Category", "Slow")]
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

    [Trait("Category", "Slow")]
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
