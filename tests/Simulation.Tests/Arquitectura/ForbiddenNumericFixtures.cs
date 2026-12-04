using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.Intrinsics;

namespace TheGrass.Simulation.Tests.Arquitectura;

// Deliberate violations of ADR-0004 D5/D6: they only exist so the scanner has something to find.

internal sealed class FloatFieldFixture
{
    private float _single;
    private readonly float[] _array = new float[1];
    private readonly List<float> _list = [];

    public double Touch(double value)
    {
        _single = (float)value;
        _array[0] = _single;
        _list.Add(_single);
        return _array[0] + _list[0];
    }
}

internal static class FloatSignatureFixture
{
    public static double TakesFloat(float value) => value;

    public static float ReturnsFloat() => default;
}

internal static class FloatBodyFixture
{
    public static string FloatLocal()
    {
        // Calling a method on the local takes its address, so the slot survives in Release too.
        float local = default;
        return local.ToString(CultureInfo.InvariantCulture);
    }

    public static double StackOnlyCast(double value) => (double)(float)value;

    // Boxed: with a double return type the compiler would fold the literal into a double constant.
    public static object Constant() => 1.5f;

    public static double ForeignFloatResult(string text) => Convert.ToSingle(text, CultureInfo.InvariantCulture);

    public static int FloatArray() => new float[2].Length;

    public static int GenericArgument() => Array.Empty<float>().Length;
}

internal static class FloatInterfaceFixture
{
    internal sealed class Comparer : IComparer<float>
    {
        int IComparer<float>.Compare(float x, float y) => 0;
    }
}

internal static class ForbiddenMathFixture
{
    public static double Exp(double x) => Math.Exp(x);

    public static double Log(double x) => Math.Log(x);

    public static double Log2(double x) => Math.Log2(x);

    public static double Log10(double x) => Math.Log10(x);

    public static double Pow(double x) => Math.Pow(x, x);

    public static double Sin(double x) => Math.Sin(x);

    public static double Cos(double x) => Math.Cos(x);

    public static double Tan(double x) => Math.Tan(x);

    public static double Asin(double x) => Math.Asin(x);

    public static double Acos(double x) => Math.Acos(x);

    public static double Atan(double x) => Math.Atan(x);

    public static double Atan2(double x) => Math.Atan2(x, x);

    public static double Sinh(double x) => Math.Sinh(x);

    public static double Cosh(double x) => Math.Cosh(x);

    public static double Tanh(double x) => Math.Tanh(x);

    public static double Cbrt(double x) => Math.Cbrt(x);

    public static double FusedMultiplyAdd(double x) => Math.FusedMultiplyAdd(x, x, x);

    public static Func<double, double> DelegateToExp() => Math.Exp;
}

internal static class MathFFixture
{
    // Only double crosses the signature, so the finding has to come from the MathF call itself.
    public static double Sqrt(double x) => MathF.Sqrt((float)x);
}

internal static class IntrinsicsFixture
{
    public static double Intrinsic(double x) => Vector128.Create(x).GetElement(0);
}

internal static class VectorFixture
{
    public static int GenericVector() => Vector<double>.Count;

    public static bool VectorHelpers() => Vector.IsHardwareAccelerated;
}

internal static class AllowedMathFixture
{
    public static double Reals(double x) =>
        Math.Sqrt(x) + Math.Abs(x) + Math.Floor(x) + Math.Ceiling(x) + Math.Round(x) + Math.Truncate(x)
        + Math.Min(x, 1.0) + Math.Max(x, 1.0) + Math.Sign(x) + Math.ScaleB(x, 2);

    public static long Integers(long x) => Math.Abs(x) + Math.BigMul(x, x, out long low) + low;
}

// Plays the role of a water state type: float32 storage behind a double surface.
internal sealed class FloatStorageFixture
{
    internal float Single;
    private readonly float[] _flows = new float[4];

    public double Read(int index) => _flows[index] + (double)Single;

    public void Write(int index, double value)
    {
        _flows[index] = (float)value;
        Single = (float)value;
    }
}

// Listed as exempt in the tests, but does more than store.
internal sealed class LeakyStorageFixture
{
    private float _flow;

    public float Expose() => _flow;

    public void Accept(float value) => _flow = value;

    public string Local()
    {
        float local = _flow;
        return local.ToString(CultureInfo.InvariantCulture);
    }

    public double Compute() => MathF.Sqrt(_flow);

    public double Literal() => _flow * 2.5f;
}

internal static class StorageReaderFixture
{
    public static double ReadForeignStorage(FloatStorageFixture storage) => storage.Single;
}
