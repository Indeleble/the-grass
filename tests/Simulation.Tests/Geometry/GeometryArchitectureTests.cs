using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Tests.Architecture;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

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

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(nameof(InexactGeometryFixture.SingleCast), "System.Single")]
    [InlineData(nameof(InexactGeometryFixture.SingleRoot), "System.MathF")]
    [InlineData(nameof(InexactGeometryFixture.Sine), "System.Math.Sin")]
    [InlineData(nameof(InexactGeometryFixture.Angle), "System.Math.Atan2")]
    public void InexactOperation_IsReported(string method, string api)
    {
        var found = GeometryRules.InexactUses(
            typeof(InexactGeometryFixture).Assembly, typeof(InexactGeometryFixture).FullName!);

        Assert.Contains($"{typeof(InexactGeometryFixture).FullName}.{method}: {api}", found);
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

    [Theory]
    [InlineData(typeof(DoubleBaseTypeFixture), "DoubleBaseTypeFixture: List`1")]
    [InlineData(typeof(ExplicitDoubleFixture), "ExplicitDoubleFixture: IProgress`1")]
    public void DoubleInABaseTypeOrInterface_IsReported(Type type, string expected)
    {
        var found = GeometryRules.PublicDoubles([type]);

        Assert.Contains(expected, found);
    }

    [Fact]
    public void DoubleInAProtectedNestedType_IsReported()
    {
        var nested = typeof(ProtectedNestedFixture).GetNestedType("Inner", BindingFlags.NonPublic)!;

        var found = GeometryRules.PublicDoubles([nested]);

        Assert.Contains("Inner.Returns", found);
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
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // Banned numeric uses of the types whose full name starts with the prefix. No float storage is exempt:
    // the water exemption never reaches the geometry.
    public static IReadOnlyList<string> InexactUses(Assembly assembly, string typeNamePrefix) =>
        ForbiddenApiScanner.Scan(assembly, [])
            .Where(use => use.TypeName.StartsWith(typeNamePrefix, StringComparison.Ordinal))
            .Select(use => $"{use.TypeName}.{use.MemberName}: {use.Api}")
            .ToList();

    // Members, base types and interfaces that let a double cross the public surface.
    public static IReadOnlyList<string> PublicDoubles(IEnumerable<Type> types)
    {
        var reachable = types.Where(IsReachable).ToList();
        var members =
            from type in reachable
            from member in type.GetMembers(Declared)
            where SignatureOf(member).Any(MentionsDouble)
            select $"{type.Name}.{member.Name}";

        // An explicit implementation hides the member, but the interface still shows the double.
        var parents =
            from type in reachable
            from parent in ParentsOf(type)
            where MentionsDouble(parent)
            select $"{type.Name}: {parent.Name}";

        return members.Concat(parents).ToList();
    }

    // Visible from other assemblies, counting what only a derived class there can see.
    private static bool IsReachable(Type type) =>
        type.IsVisible || ((type.IsNestedFamily || type.IsNestedFamORAssem) && IsReachable(type.DeclaringType!));

    private static IEnumerable<Type> ParentsOf(Type type) =>
        type.BaseType is { } baseType ? type.GetInterfaces().Append(baseType) : type.GetInterfaces();

    // The types a member shows to code outside the assembly; a hidden member shows none.
    private static IEnumerable<Type> SignatureOf(MemberInfo member) => member switch
    {
        FieldInfo field when field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly => [field.FieldType],
        MethodBase method when IsExposed(method) => SignatureOfMethod(method),
        PropertyInfo property when property.GetAccessors(nonPublic: true).Any(IsExposed) => [property.PropertyType],
        EventInfo happening when IsExposed(happening.AddMethod!) => [happening.EventHandlerType!],
        _ => [],
    };

    private static bool IsExposed(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    private static IEnumerable<Type> SignatureOfMethod(MethodBase method)
    {
        var parameters = method.GetParameters().Select(parameter => parameter.ParameterType);

        return method is MethodInfo returning ? parameters.Append(returning.ReturnType) : parameters;
    }

    private static bool MentionsDouble(Type type) =>
        type == typeof(double)
        || (type.HasElementType && MentionsDouble(type.GetElementType()!))
        || type.GetGenericArguments().Any(MentionsDouble);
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

#pragma warning disable CA1710 // The name says what the check has to catch, not what the type is.
public class DoubleBaseTypeFixture : List<double>;
#pragma warning restore CA1710

public class ExplicitDoubleFixture : IProgress<double>
{
    void IProgress<double>.Report(double value)
    {
    }
}

public class ProtectedNestedFixture
{
#pragma warning disable CA1034 // A visible nested type is the case the check has to catch.
    protected static class Inner
    {
        public static double Returns() => 0;
    }
#pragma warning restore CA1034
}
