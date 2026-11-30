// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
using System.Text.Json;

namespace Base;

public sealed record NumParams(
    ulong Seed, int Colonists, int ReferenceColonists, int Years, int DaysPerYear,
    double TasaAtributoPorAnio, double DiasAnio, double DiasPracticaMax,
    double EdadPleno, double EdadFin, double FactorMin, double PesoSecundario,
    int Samples, double RadioMin, double RadioMax, double LadoCelda,
    double WeibullK, double WeibullLambda, double F7KIMax, double ToblerA, double ToblerB,
    int ReductionPartitions, long KNumerator, long KDenominator, int CostCalls)
{
    public static NumParams Load(string path) =>
        JsonSerializer.Deserialize<NumParams>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new InvalidDataException(path);
}

/// <summary>Keyed randomness for the spike only (SplitMix64 finalizer). ADR-0005 picks the real H.</summary>
public static class Keyed
{
    public static ulong Mix(ulong z)
    {
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public static ulong Bits(ulong seed, ulong a, ulong b, ulong c) => Mix(Mix(Mix(seed ^ a) ^ b) ^ c);

    /// <summary>32-bit uniform numerator: u = U32 / 2^32, exactly representable in double, decimal and Q32.32.</summary>
    public static uint U32(ulong seed, ulong a, ulong b, ulong c) => (uint)(Bits(seed, a, b, c) >> 32);

    /// <summary>Strictly inside (0,1): avoids log(0) and log(1) = 0 in -ln(u) for Weibull.</summary>
    public static uint U32Open(ulong seed, ulong a, ulong b, ulong c)
    {
        uint v = U32(seed, a, b, c);
        return v == 0 ? 1u : v;
    }

    public const double TwoPow32 = 4294967296.0;
}
