using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace TheGrass.Simulation.Tests.Architecture;

// Deliberate violations: they only exist so the scanner has something to find. The banned list is wider
// than ADR-0004 D5/D6: it also closes other numeric types and other doors to the same operations.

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

    public static (double, double) SinCos(double x) => Math.SinCos(x);

    public static double Asinh(double x) => Math.Asinh(x);

    public static double Acosh(double x) => Math.Acosh(x);

    public static double Atanh(double x) => Math.Atanh(x);

    public static double ReciprocalEstimate(double x) => Math.ReciprocalEstimate(x);

    public static double ReciprocalSqrtEstimate(double x) => Math.ReciprocalSqrtEstimate(x);

    public static Func<double, double> DelegateToExp() => Math.Exp;
}

internal static class ForbiddenDoubleFixture
{
    public static double Exp(double x) => double.Exp(x);

    public static double ExpM1(double x) => double.ExpM1(x);

    public static double Exp2(double x) => double.Exp2(x);

    public static double Exp2M1(double x) => double.Exp2M1(x);

    public static double Exp10(double x) => double.Exp10(x);

    public static double Exp10M1(double x) => double.Exp10M1(x);

    public static double Log(double x) => double.Log(x);

    public static double LogP1(double x) => double.LogP1(x);

    public static double Log2(double x) => double.Log2(x);

    public static double Log2P1(double x) => double.Log2P1(x);

    public static double Log10(double x) => double.Log10(x);

    public static double Log10P1(double x) => double.Log10P1(x);

    public static double Pow(double x) => double.Pow(x, x);

    public static double Sin(double x) => double.Sin(x);

    public static double Cos(double x) => double.Cos(x);

    public static double Tan(double x) => double.Tan(x);

    public static (double, double) SinCos(double x) => double.SinCos(x);

    public static double SinPi(double x) => double.SinPi(x);

    public static double CosPi(double x) => double.CosPi(x);

    public static double TanPi(double x) => double.TanPi(x);

    public static (double, double) SinCosPi(double x) => double.SinCosPi(x);

    public static double Asin(double x) => double.Asin(x);

    public static double Acos(double x) => double.Acos(x);

    public static double Atan(double x) => double.Atan(x);

    public static double Atan2(double x) => double.Atan2(x, x);

    public static double AsinPi(double x) => double.AsinPi(x);

    public static double AcosPi(double x) => double.AcosPi(x);

    public static double AtanPi(double x) => double.AtanPi(x);

    public static double Atan2Pi(double x) => double.Atan2Pi(x, x);

    public static double Sinh(double x) => double.Sinh(x);

    public static double Cosh(double x) => double.Cosh(x);

    public static double Tanh(double x) => double.Tanh(x);

    public static double Asinh(double x) => double.Asinh(x);

    public static double Acosh(double x) => double.Acosh(x);

    public static double Atanh(double x) => double.Atanh(x);

    public static double Cbrt(double x) => double.Cbrt(x);

    public static double Hypot(double x) => double.Hypot(x, x);

    public static double RootN(double x) => double.RootN(x, 3);

    public static double FusedMultiplyAdd(double x) => double.FusedMultiplyAdd(x, x, x);

    public static double ReciprocalEstimate(double x) => double.ReciprocalEstimate(x);

    public static double ReciprocalSqrtEstimate(double x) => double.ReciprocalSqrtEstimate(x);

    public static Func<double, double> DelegateToExp() => double.Exp;
}

// One call per System.Numerics interface that declares a banned member: here the IL never names System.Double.
internal static class GenericMathFixture
{
    public static T Exponential<T>(T x)
        where T : IExponentialFunctions<T> => T.Exp(x);

    public static T Logarithmic<T>(T x)
        where T : ILogarithmicFunctions<T> => T.Log(x);

    public static T Power<T>(T x)
        where T : IPowerFunctions<T> => T.Pow(x, x);

    public static T Trigonometric<T>(T x)
        where T : ITrigonometricFunctions<T> => T.Sin(x);

    public static T Hyperbolic<T>(T x)
        where T : IHyperbolicFunctions<T> => T.Sinh(x);

    public static T Root<T>(T x)
        where T : IRootFunctions<T> => T.Cbrt(x);

    public static T Ieee754<T>(T x)
        where T : IFloatingPointIeee754<T> => T.FusedMultiplyAdd(x, x, x);

    // The member is inherited, so the IL names the declaring interface and not the constraint.
    public static T InheritedThroughIeee754<T>(T x)
        where T : IFloatingPointIeee754<T> => T.Exp(x);
}

internal sealed class NumericsStructFieldFixture
{
    internal Vector2 Vector2 = Vector2.One;
    internal Vector3 Vector3 = Vector3.One;
    internal Vector4 Vector4 = Vector4.One;
    internal Quaternion Quaternion = Quaternion.Identity;
    internal Plane Plane = new(Vector4.One);
    internal Matrix3x2 Matrix3x2 = Matrix3x2.Identity;
    internal Matrix4x4 Matrix4x4 = Matrix4x4.Identity;
}

internal static class NumericsStructParameterFixture
{
    public static int TakesVector2(Vector2 value) => value.GetHashCode();

    public static int TakesVector3(Vector3 value) => value.GetHashCode();

    public static int TakesVector4(Vector4 value) => value.GetHashCode();

    public static int TakesQuaternion(Quaternion value) => value.GetHashCode();

    public static int TakesPlane(Plane value) => value.GetHashCode();

    public static int TakesMatrix3x2(Matrix3x2 value) => value.GetHashCode();

    public static int TakesMatrix4x4(Matrix4x4 value) => value.GetHashCode();
}

// Calling a method on each local takes its address, so the slot survives in Release too.
internal static class NumericsStructLocalFixture
{
    public static int LocalVector2()
    {
        Vector2 local = default;
        return local.GetHashCode();
    }

    public static int LocalVector3()
    {
        Vector3 local = default;
        return local.GetHashCode();
    }

    public static int LocalVector4()
    {
        Vector4 local = default;
        return local.GetHashCode();
    }

    public static int LocalQuaternion()
    {
        Quaternion local = default;
        return local.GetHashCode();
    }

    public static int LocalPlane()
    {
        Plane local = default;
        return local.GetHashCode();
    }

    public static int LocalMatrix3x2()
    {
        Matrix3x2 local = default;
        return local.GetHashCode();
    }

    public static int LocalMatrix4x4()
    {
        Matrix4x4 local = default;
        return local.GetHashCode();
    }
}

internal sealed class WideNumericFieldFixture
{
    internal Complex Complex = Complex.One;
    internal Half Half = (Half)1.0;
    internal NFloat NFloat = (NFloat)1.0;
}

internal static class WideNumericParameterFixture
{
    public static int TakesComplex(Complex value) => value.GetHashCode();

    public static int TakesHalf(Half value) => value.GetHashCode();

    public static int TakesNFloat(NFloat value) => value.GetHashCode();
}

// Calling a method on each local takes its address, so the slot survives in Release too.
internal static class WideNumericLocalFixture
{
    public static int LocalComplex()
    {
        Complex local = default;
        return local.GetHashCode();
    }

    public static int LocalHalf()
    {
        Half local = default;
        return local.GetHashCode();
    }

    public static int LocalNFloat()
    {
        NFloat local = default;
        return local.GetHashCode();
    }
}

// Only double crosses each signature, so the finding has to come from the body.
internal static class WideNumericCallFixture
{
    public static double ComplexExp(double x) => Complex.Exp(x).Real;

    public static double HalfSin(double x) => (double)Half.Sin((Half)x);

    public static double NFloatPow(double x) => NFloat.Pow((NFloat)x, (NFloat)x);
}

internal static class BigIntegerLogFixture
{
    public static double Natural(BigInteger x) => BigInteger.Log(x);

    public static double WithBase(BigInteger x) => BigInteger.Log(x, 2.0);

    public static double Decimal(BigInteger x) => BigInteger.Log10(x);

    public static Func<BigInteger, double> DelegateToLog10() => BigInteger.Log10;
}

// The integer operations of BigInteger, Log2 among them, are exact.
internal static class AllowedBigIntegerFixture
{
    public static BigInteger Integers(BigInteger x) =>
        BigInteger.Log2(x) + BigInteger.ModPow(x, x, x) + BigInteger.GreatestCommonDivisor(x, x)
        + BigInteger.DivRem(x, x).Remainder + BigInteger.Abs(x) + BigInteger.Parse("1", CultureInfo.InvariantCulture);

    public static double Narrow(BigInteger x) => (double)x;
}

internal static class AllowedDoubleFixture
{
    public static double Reals(double x) =>
        double.Sqrt(x) + double.Abs(x) + double.Floor(x) + double.Round(x) + double.ScaleB(x, 2);

    public static BigInteger Integers(BigInteger x) => BigInteger.Pow((x * x) + BigInteger.One, 2) % x;

    // A banned member name on a generic type that merely takes double as an argument.
    public static double SameNameOnGenericType(double x) => Journal<double>.Log(x);

    internal static class Journal<T>
    {
        public static T Log(T entry) => entry;
    }
}

// Listed as exempt in the tests: the float32 storage exemption covers none of these.
internal sealed class StorageWithBannedNumericsFixture
{
    internal Vector2 Flow = Vector2.One;
    internal Half Level = (Half)1.0;

    public double Compute(double value) => double.Exp(value) + Flow.GetHashCode();

    public double Logarithm(BigInteger value) => BigInteger.Log(value) + Flow.X.CompareTo(0);

    public long Stamp() => Stopwatch.GetTimestamp() + Level.GetHashCode();

    public int Mix(int value) => HashCode.Combine(value, Level);

    public int Key(string text) =>
        StringComparer.Ordinal.GetHashCode(text) + EqualityComparer<string>.Default.GetHashCode(text) + Level.GetHashCode();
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
