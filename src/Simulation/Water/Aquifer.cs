using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Water;

/// <summary>What a well asks of the aquifer of its reach at the close of a day.</summary>
public readonly record struct WellRequest(long Id, int Reach, long TenthsOfLitre);

public readonly record struct WellSupply(long Id, long TenthsOfLitre);

/// <summary>
/// The linear reservoir under each reach of the channel (hydrology F5 and rule 10, ADR-0013 D6). Volumes,
/// percolation and discharge are in units f of 0.1 L / 65,536 (D3). The volumes are state.
/// </summary>
public sealed class Aquifer
{
    // Technical: binary places of the two daily factors, so that their rounding stays far below 0.1 L.
    private const int FactorShift = 48;

    // Units f in a unit of 0.1 L (ADR-0013 D3).
    private const long FinePerTenthOfLitre = 65_536;

    // Universal: tenths of a litre in a cubic metre and square metres in a hectare.
    private const double TenthsOfLitrePerM3 = 10_000;
    private const double SquareMetresPerHectare = 10_000;

    private readonly long[] _volumes;
    private readonly long[] _capacities;

    // What is left after a day of what was stored, and of what percolated evenly along it.
    private readonly long _keptOfStored;
    private readonly long _keptOfPercolation;

    /// <param name="parameters">The aquifer parameters of hydrology; the discharge is per natural day.</param>
    /// <param name="naturalDaysPerDay">"factor_calendario": the natural days a day of the game integrates.</param>
    /// <param name="cellsPerReach">The surface of each reach, in cells.</param>
    public Aquifer(HydrologyAquiferParameters parameters, Ratio naturalDaysPerDay, IReadOnlyList<int> cellsPerReach)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(cellsPerReach);

        var exponent = Value(parameters.DischargePerDay) * Value(naturalDaysPerDay);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(exponent, nameof(parameters));

        var decay = DetMath.Exp(-exponent);
        _keptOfStored = InFactorUnits(decay);
        _keptOfPercolation = InFactorUnits((1 - decay) / exponent);

        _capacities = [.. cellsPerReach.Select(cells => CapacityFine(cells, parameters.CapacityM3PerHa))];
        var initial = parameters.InitialLevelFraction;
        _volumes = [.. _capacities.Select(capacity => (long)((Int128)capacity * initial.Numerator / initial.Denominator))];
    }

    public long VolumeOf(int reach) => _volumes[reach];

    public long CapacityOf(int reach) => _capacities[reach];

    /// <summary>What still fits in the reach; the percolation factor of the next day is fixed from it.</summary>
    public long RoomOf(int reach) => _capacities[reach] - _volumes[reach];

    public void Restore(ReadOnlySpan<long> volumes)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(volumes.Length, _volumes.Length, nameof(volumes));
        for (var reach = 0; reach < volumes.Length; reach++)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(volumes[reach], nameof(volumes));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(volumes[reach], _capacities[reach], nameof(volumes));
        }

        volumes.CopyTo(_volumes);
    }

    /// <summary>Closes a day of the game with the exact solution of the reservoir.</summary>
    /// <param name="percolation">What each reach received along the day.</param>
    /// <returns>What each reach discharges, including what did not fit.</returns>
    public IReadOnlyList<long> CloseDay(ReadOnlySpan<long> percolation)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(percolation.Length, _volumes.Length, nameof(percolation));

        var discharge = new long[_volumes.Length];
        for (var reach = 0; reach < _volumes.Length; reach++)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(percolation[reach], nameof(percolation));

            var kept = Scaled(_volumes[reach], _keptOfStored) + Scaled(percolation[reach], _keptOfPercolation);
            var next = Math.Min(kept, _capacities[reach]);
            discharge[reach] = checked(_volumes[reach] + percolation[reach] - next);
            _volumes[reach] = next;
        }

        return discharge;
    }

    /// <summary>
    /// Closes a day of the settlement: each reach discharges what its fixed volume gives and does not change
    /// (hydrology rule 16). This phase does not conserve water.
    /// </summary>
    public IReadOnlyList<long> CloseSettlingDay() =>
        Array.ConvertAll(_volumes, volume => volume - Scaled(volume, _keptOfStored));

    /// <summary>Serves the wells in the order of their identifier, each with what its reach still holds.</summary>
    /// <returns>What each well got, in that order.</returns>
    public IReadOnlyList<WellSupply> ServeWells(IReadOnlyList<WellRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests);

        var ordered = requests.OrderBy(request => request.Id).ToArray();
        Validate(ordered);

        var supplies = new WellSupply[ordered.Length];
        for (var i = 0; i < ordered.Length; i++)
        {
            var (id, reach, asked) = ordered[i];
            var served = Math.Min(asked, _volumes[reach] / FinePerTenthOfLitre);
            _volumes[reach] -= served * FinePerTenthOfLitre;
            supplies[i] = new WellSupply(id, served);
        }

        return supplies;
    }

    // All of them before the first one is served, so that a rejected list leaves the volumes as they were.
    private void Validate(WellRequest[] requests)
    {
        for (var i = 0; i < requests.Length; i++)
        {
            var (id, reach, asked) = requests[i];
            if (i > 0 && requests[i - 1].Id == id)
            {
                throw new ArgumentException($"Well {id} asks twice.", nameof(requests));
            }

            if (asked < 0 || reach < 0 || reach >= _volumes.Length)
            {
                throw new ArgumentException($"Well {id} has a negative amount or an unknown reach.", nameof(requests));
            }
        }
    }

    // A cubic metre per hectare over an area in square metres: the two constants cancel, but naming both keeps the units.
    private static long CapacityFine(int cells, double capacityM3PerHa)
    {
        const double cellSideM = GridResolve.CellSizeMm / 1_000.0;
        var tenths = cells * cellSideM * cellSideM / SquareMetresPerHectare * capacityM3PerHa * TenthsOfLitrePerM3;

        return DetMath.ToInt64Checked(Math.Round(tenths * FinePerTenthOfLitre));
    }

    private static double Value(Ratio ratio) => (double)ratio.Numerator / ratio.Denominator;

    private static long InFactorUnits(double factor) =>
        DetMath.ToInt64Checked(Math.Round(Math.ScaleB(factor, FactorShift)));

    private static long Scaled(long fine, long factor) => (long)(((Int128)fine * factor) >> FactorShift);
}
