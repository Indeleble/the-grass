using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// The spontaneous grass of every cell: its green cover, its dry biomass and the moisture it feels (vegetation, rule
/// 15). A new one is bare and dry everywhere.
/// </summary>
#pragma warning disable CA1822 // Signatures only, until the implementation.
public sealed partial class HerbaceousLayer
{
    public const int FullCover = 3000;

    public HerbaceousLayer(GridShape shape) => ArgumentNullException.ThrowIfNull(shape);

    public int CoverAt(CellIndex cell) => cell.Value * 0;

    public int DryAt(CellIndex cell) => cell.Value * 0;

    public double EffectiveMoisturePctAt(CellIndex cell) => cell.Value * 0;

    public void SetEffectiveMoisturePct(CellIndex cell, double percent)
    {
    }

    public void Grow(CellIndex cell, int units)
    {
    }

    public int Wither(CellIndex cell, int units) => 0;
}
