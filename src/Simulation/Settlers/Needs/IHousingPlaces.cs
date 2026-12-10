using System;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>A working dwelling and the places it offers (edificios, rule 9 and F2).</summary>
/// <param name="BuildingId">From 1; 0 means none.</param>
/// <param name="Places">One settler each.</param>
public readonly record struct Dwelling(int BuildingId, int Places);

/// <summary>Where buildings publish their dwellings.</summary>
public interface IHousingPlaces
{
    /// <summary>
    /// The dwellings that offer places now, each once and in any order. A demolished or flooded one is no
    /// longer among them; one being demolished still is.
    /// </summary>
    ReadOnlySpan<Dwelling> Dwellings { get; }
}
