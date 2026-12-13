using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>What a cell is closed to (ADR-0008 D9).</summary>
[Flags]
public enum CellOccupancy : byte
{
    None = 0,
    NoSowing = 1 << 0,
    NoBuilding = 1 << 1,
    ChannelCell = 1 << 2,
    NoWalking = 1 << 3,
}
