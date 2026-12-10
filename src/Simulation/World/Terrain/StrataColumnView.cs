using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The column of a cell from top to bottom (ADR-0008 D3): the fills, what is left of the top layer with
/// soil and the bottom layer, which has no floor. Valid only until the terrain changes.
/// </summary>
public readonly ref struct StrataColumnView
{
    public int FillCount => throw new NotImplementedException();

    public byte TopLayerSubstrate => throw new NotImplementedException();

    /// <summary>In units of <see cref="Elevation"/>; zero when nothing is left.</summary>
    public int TopLayerThickness => throw new NotImplementedException();

    public byte BottomSubstrate => throw new NotImplementedException();

    public Elevation BottomTop => throw new NotImplementedException();

    /// <summary>The fill at a depth, where zero is the one on top.</summary>
    public FillStratumRow FillFromTop(int depth) => throw new NotImplementedException();
}
