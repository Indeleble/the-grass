using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Tests.Arquitectura;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometria;

// CA-GEO001-5 and the determinism criterion: only exact operations in Simulation.Geometry (ADR-0016 D2).
public class GeometryArchitectureTests
{
    private const string GeometryPrefix = "TheGrass.Simulation.Geometry.";

    private static readonly Assembly Simulation = Assembly.Load("TheGrass.Simulation");

    [Fact]
    public void SimulationGeometry_HasTypesToCheck()
    {
        Assert.NotEmpty(GeometryTypes());
    }

    [Fact]
    public void SimulationGeometry_UsesOnlyExactOperations()
    {
        Assert.Empty(GeometryRules.InexactUses(Simulation, GeometryPrefix));
    }

    [Fact]
    public void SimulationGeometry_ExposesNoDoubleInPublicSignatures()
    {
        Assert.Empty(GeometryRules.PublicDoubles(GeometryTypes()));
    }

    [Theory]
    [InlineData(nameof(InexactGeometryFixture.SingleCast), "System.Single")]
    [InlineData(nameof(InexactGeometryFixture.SingleRoot), "System.MathF")]
    [InlineData(nameof(InexactGeometryFixture.Sine), "System.Math.Sin")]
    [InlineData(nameof(InexactGeometryFixture.Angle), "System.Math.Atan2")]
    public void InexactOperation_IsReported(string method, string api)
    {
        var found = GeometryRules.InexactUses(
            typeof(InexactGeometryFixture).Assembly, typeof(InexactGeometryFixture).FullName!);

        Assert.Contains($"{method}: {api}", found);
    }

    [Fact]
    public void ExactOperations_AreNotReported()
    {
        var found = GeometryRules.InexactUses(
            typeof(ExactGeometryFixture).Assembly, typeof(ExactGeometryFixture).FullName!);

        Assert.Empty(found);
    }

    [Theory]
    [InlineData("Field")]
    [InlineData("Property")]
    [InlineData("Event")]
    [InlineData(".ctor")]
    [InlineData("Returns")]
    [InlineData("Takes")]
    [InlineData("TakesByReference")]
    [InlineData("Array")]
    [InlineData("Generic")]
    [InlineData("Protected")]
    public void DoubleInAPublicSignature_IsReported(string member)
    {
        var found = GeometryRules.PublicDoubles([typeof(PublicDoubleFixture)]);

        Assert.Contains($"{nameof(PublicDoubleFixture)}.{member}", found);
    }

    [Fact]
    public void DoubleBehindTheSurface_IsNotReported()
    {
        var found = GeometryRules.PublicDoubles([typeof(HiddenDoubleFixture), typeof(InternalDoubleFixture)]);

        Assert.Empty(found);
    }

    private static List<Type> GeometryTypes() => Simulation.GetTypes()
        .Where(type => type.FullName!.StartsWith(GeometryPrefix, StringComparison.Ordinal))
        .ToList();
}

internal static class GeometryRules
{
    // Banned numeric uses of the types whose full name starts with the prefix.
    public static IReadOnlyList<string> InexactUses(Assembly assembly, string typeNamePrefix) =>
        throw new NotImplementedException();

    // Members of visible types that let a double cross the public surface.
    public static IReadOnlyList<string> PublicDoubles(IEnumerable<Type> types) => throw new NotImplementedException();
}

internal static class InexactGeometryFixture
{
    public static double SingleCast(double value) => (float)value;

    public static double SingleRoot() => MathF.Sqrt(2);

    public static double Sine(double value) => Math.Sin(value);

    public static double Angle(double z, double x) => Math.Atan2(z, x);
}

internal static class ExactGeometryFixture
{
    public static double Length(double x, double z) => Math.Sqrt((x * x) + (z * z));

    public static double Rounded(double value) => Math.Round(value, MidpointRounding.AwayFromZero);
}

// Deliberately exposes double in every kind of public signature.
public class PublicDoubleFixture
{
#pragma warning disable CA1051 // A visible field is one of the cases the check has to catch.
    public readonly double Field;
#pragma warning restore CA1051

    public PublicDoubleFixture(double value) => Field = value;

    public event Action<double>? Event;

    public double Property => Field;

    public double Returns() => Field;

    public int Takes(double value) => value > Field ? 1 : 0;

    public void TakesByReference(out double value) => value = Field;

    public int Array(double[] values) => Takes(values.Length);

    public IReadOnlyList<double?> Generic() => [Field];

    protected double Protected() => Field;

    public void Raise() => Event?.Invoke(Field);
}

public class HiddenDoubleFixture
{
    private readonly double _value = 1;

    public int Truncated() => (int)Private(_value);

    internal double Internal() => _value;

    private static double Private(double value) => value;
}

internal static class InternalDoubleFixture
{
    public static double Returns(double value) => value;
}
