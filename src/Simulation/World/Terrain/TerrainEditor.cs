using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The edits of a <see cref="TerrainGrid"/>.</summary>
public sealed class TerrainEditor(TerrainGrid grid) : ITerrainEditor
{
    public bool CanApply(in TerrainEdit edit, out ReasonCode reason) =>
        throw new NotImplementedException($"{grid.Shape.CellCount}");

    public ImmutableArray<MaterialVolume> Apply(in TerrainEdit edit) => throw new NotImplementedException();
}
