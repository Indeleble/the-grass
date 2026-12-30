using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>A vertex of the ribbon of water of a ditch.</summary>
/// <param name="Point">On the map; the height is the level of the water, which is not of the mesh.</param>
/// <param name="CellFrom">The cell of the chain it lies after, by its index on the map.</param>
/// <param name="CellTo">The next cell of the chain.</param>
/// <param name="Weight">How far it lies from the first towards the second, from 0 to 1.</param>
/// <param name="Draws">False where the ribbon of another ditch draws the water of that place.</param>
public readonly record struct DitchRibbonVertex(WorldPoint Point, int CellFrom, int CellTo, float Weight, bool Draws);

/// <summary>
/// The mesh of the water of the ditches in one chunk. Each stretch has four vertices of its own, left and right of its
/// start and then of its end, and two triangles, clockwise seen from above.
/// </summary>
public sealed record DitchWaterRibbon(IReadOnlyList<DitchRibbonVertex> Vertices, IReadOnlyList<int> Indices);
