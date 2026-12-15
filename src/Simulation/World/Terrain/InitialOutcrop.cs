using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>A cell of an outcrop and the height, in units of <see cref="Elevation"/>, the ground would have there without it.</summary>
public readonly record struct InitialOutcropCell(CellIndex Cell, int Base);

/// <summary>
/// An outcrop as generation hands it over (terraforming rule 7): derived from the seed, so it is never saved.
/// The cells and their base never change; the live volume belongs to terraforming.
/// </summary>
/// <param name="Id">Stable text ID, by order of generation.</param>
/// <param name="Cells">In the order of generation.</param>
/// <param name="InitialVolume">The rock the outcrop starts with.</param>
public sealed record InitialOutcrop(string Id, IReadOnlyList<InitialOutcropCell> Cells, Volume InitialVolume);
