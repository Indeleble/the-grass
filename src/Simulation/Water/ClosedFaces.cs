using System.Collections.Generic;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

public sealed class ClosedFaces
{
    private readonly bool[] _closed;

    private ClosedFaces(bool[] closed) => _closed = closed;

    public static ClosedFaces Derive(ITerrainReader terrain, IEnumerable<StandingWall> walls, int verticalStepMinUnits) =>
        new(new bool[terrain.Shape.FaceCount]);

    public bool IsClosed(FaceIndex face) => _closed[face.Value];
}
