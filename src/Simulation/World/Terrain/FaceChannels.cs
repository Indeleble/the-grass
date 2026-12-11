namespace TheGrass.Simulation.World.Terrain;

/// <summary>The channel of a face (ADR-0008 D4, ADR-0020 D1): there is one while its row exists, shut or not.
/// </summary>
/// <param name="Face">The face it runs along.</param>
/// <param name="WidthCm">Nominal width of its type.</param>
/// <param name="BedUnits">Bed below the elevation of the face, in units of <see cref="Elevation"/>.</param>
/// <param name="LengthMm">Its share of the length of the stroke.</param>
/// <param name="OpeningPermille">How open it is, in thousandths; 0 is shut.</param>
/// <param name="IsConduit">One of the two faces of a conduit under a wall.</param>
public readonly record struct FaceChannelRow(
    FaceIndex Face, ushort WidthCm, int BedUnits, ushort LengthMm, ushort OpeningPermille, bool IsConduit);
