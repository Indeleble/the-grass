namespace TheGrass.Simulation.Tests.Numerics;

/// <summary>
/// Reference of the standard normal, independent of the code under test (ADR-0004 D7): its distribution function in
/// <see cref="decimal"/>, and published quantiles. It shares no coefficient with the inverse it judges.
/// </summary>
internal static class NormalReference
{
    private const decimal SqrtTwoPi = 2.5066282746310005024157652848m;

    /// <summary>
    /// Quantiles as "probability, value". The last two are the extreme tails of <c>OpenUnit</c>, 2^-53 and 1 - 2^-53.
    /// </summary>
    public static readonly (double Probability, double Value)[] Quantiles =
    [
        (0.5, 0.0),
        (0.75, 0.6744897501960817),
        (0.25, -0.6744897501960817),
        (0.9, 1.2815515655446004),
        (0.975, 1.959963984540054),
        (0.025, -1.959963984540054),
        (0.99, 2.326347874040841),
        (0.999, 3.090232306167813),
        (0.000001, -4.753424308822899),
        (1.1102230246251565e-16, -8.209536151601386),
        (0.9999999999999999, 8.209536151601386),
    ];

    /// <summary>
    /// P(Z &lt;= x) = 1/2 +- (x + x^3/3 + x^5/15 + ...) e^(-x^2/2) / sqrt(2 pi). Every term of the series is positive,
    /// and dividing by e^(x^2/2), a large number, keeps the digits of the far tail.
    /// </summary>
    public static decimal Cdf(double x)
    {
        decimal magnitude = System.Math.Abs(DecimalReference.FromDouble(x));
        decimal square = magnitude * magnitude;
        decimal sum = magnitude;
        decimal term = magnitude;
        for (int n = 1; term != 0m; n++)
        {
            term = term * square / ((2 * n) + 1);
            sum += term;
        }

        decimal tail = sum / (SqrtTwoPi * Exp(square / 2m));

        return x < 0.0 ? 0.5m - tail : 0.5m + tail;
    }

    /// <summary>e^x for a decimal argument: the rounding of x to double is corrected to first order.</summary>
    public static decimal Exp(decimal x)
    {
        double rounded = (double)x;

        return DecimalReference.Exp(rounded) * (1m + (x - DecimalReference.FromDouble(rounded)));
    }
}
