using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>How much material one cell loses or gains, in units of <see cref="Elevation"/>.</summary>
public readonly record struct CellThickness(CellIndex Cell, int Units);

/// <summary>The material an edit took out of the terrain or laid on it, always as a positive amount.</summary>
public readonly record struct MaterialVolume(byte Substrate, bool HasSoil, Volume Volume);

/// <summary>An excavation or a fill of a set of cells, applied as a whole (ADR-0008 D7).</summary>
public readonly struct TerrainEdit
{
    private TerrainEdit(ReadOnlyMemory<CellThickness> cells, bool isFill, byte substrate, bool hasSoil)
    {
        Cells = cells;
        IsFill = isFill;
        Substrate = substrate;
        HasSoil = hasSoil;
    }

    /// <summary>In any order; the editor walks them by index.</summary>
    public ReadOnlyMemory<CellThickness> Cells { get; }

    public bool IsFill { get; }

    /// <summary>Of the material laid by a fill.</summary>
    public byte Substrate { get; }

    /// <summary>Of the material laid by a fill.</summary>
    public bool HasSoil { get; }

    public static TerrainEdit Excavation(ReadOnlyMemory<CellThickness> cells) => new(cells, false, 0, false);

    public static TerrainEdit Fill(ReadOnlyMemory<CellThickness> cells, byte substrate, bool hasSoil) =>
        new(cells, true, substrate, hasSoil);

    public static TerrainEdit ObstacleRise(ReadOnlyMemory<CellThickness> cells) =>
        throw new NotImplementedException();
}

/// <summary>Why the terrain refuses an edit.</summary>
public static class TerrainEditReasons
{
    public static ReasonCode RiseNegative => new(7);

    public static ReasonCode OffMap => new(1);

    public static ReasonCode CellBlocked => new(2);

    public static ReasonCode RepeatedCell => new(3);

    public static ReasonCode ThicknessNotPositive => new(4);

    public static ReasonCode UnknownSubstrate => new(5);

    public static ReasonCode ElevationOutOfRange => new(6);
}
