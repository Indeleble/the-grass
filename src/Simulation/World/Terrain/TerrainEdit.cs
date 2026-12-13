using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>How much material one cell loses or gains, in units of <see cref="Elevation"/>.</summary>
public readonly record struct CellThickness(CellIndex Cell, int Units);

/// <summary>The material an edit took out of the terrain or laid on it, always as a positive amount.</summary>
public readonly record struct MaterialVolume(byte Substrate, bool HasSoil, Volume Volume);

/// <summary>What an edit does to its cells.</summary>
public enum TerrainEditKind : byte
{
    Excavation,
    Fill,
    ObstacleRise,
    ChannelPlacement,
    ChannelRemoval,
    WalkingClosure,
    WalkingOpening,
}

/// <summary>An excavation, a fill, a change of obstacle rises or of occupancy over a set of cells, or a change
/// of channels over a set of faces, applied as a whole (ADR-0008 D4, D6 and D7).</summary>
public readonly struct TerrainEdit
{
    private TerrainEdit(TerrainEditKind kind, ReadOnlyMemory<CellThickness> cells, byte substrate, bool hasSoil)
    {
        Kind = kind;
        Cells = cells;
        Substrate = substrate;
        HasSoil = hasSoil;
    }

    public TerrainEditKind Kind { get; }

    /// <summary>In any order; the editor walks them by index.</summary>
    public ReadOnlyMemory<CellThickness> Cells { get; }

    /// <summary>Of a channel placement, in any order.</summary>
    public ReadOnlyMemory<FaceChannelRow> Channels { get; private init; }

    /// <summary>Of a channel removal, in any order.</summary>
    public ReadOnlyMemory<FaceIndex> Faces { get; private init; }

    /// <summary>Of a closure or an opening to walking, in any order.</summary>
    public ReadOnlyMemory<CellIndex> OccupancyCells { get; private init; }

    /// <summary>Of the material laid by a fill.</summary>
    public byte Substrate { get; }

    /// <summary>Of the material laid by a fill.</summary>
    public bool HasSoil { get; }

    public static TerrainEdit Excavation(ReadOnlyMemory<CellThickness> cells) =>
        new(TerrainEditKind.Excavation, cells, 0, false);

    public static TerrainEdit Fill(ReadOnlyMemory<CellThickness> cells, byte substrate, bool hasSoil) =>
        new(TerrainEditKind.Fill, cells, substrate, hasSoil);

    /// <param name="cells">For each cell, the rise it ends with, not what is added; 0 removes it.</param>
    public static TerrainEdit ObstacleRise(ReadOnlyMemory<CellThickness> cells) =>
        new(TerrainEditKind.ObstacleRise, cells, 0, false);

    /// <param name="channels">For each face, the channel it ends with, whether it had one or not.</param>
    public static TerrainEdit ChannelPlacement(ReadOnlyMemory<FaceChannelRow> channels) =>
        new(TerrainEditKind.ChannelPlacement, default, 0, false) { Channels = channels };

    public static TerrainEdit ChannelRemoval(ReadOnlyMemory<FaceIndex> faces) =>
        new(TerrainEditKind.ChannelRemoval, default, 0, false) { Faces = faces };

    /// <summary>Sets <see cref="CellOccupancy.NoWalking"/>; who else shares the cell is for the owner of the
    /// entities to say.</summary>
    public static TerrainEdit CloseToWalking(ReadOnlyMemory<CellIndex> cells) =>
        new(TerrainEditKind.WalkingClosure, default, 0, false) { OccupancyCells = cells };

    public static TerrainEdit OpenToWalking(ReadOnlyMemory<CellIndex> cells) =>
        new(TerrainEditKind.WalkingOpening, default, 0, false) { OccupancyCells = cells };
}

/// <summary>Why the terrain refuses an edit.</summary>
public static class TerrainEditReasons
{
    public static ReasonCode RiseNegative => new(7);

    public static ReasonCode RepeatedFace => new(8);

    public static ReasonCode InvalidChannel => new(9);

    public static ReasonCode OffMap => new(1);

    public static ReasonCode CellBlocked => new(2);

    public static ReasonCode RepeatedCell => new(3);

    public static ReasonCode ThicknessNotPositive => new(4);

    public static ReasonCode UnknownSubstrate => new(5);

    public static ReasonCode ElevationOutOfRange => new(6);
}
