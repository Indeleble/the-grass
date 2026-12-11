namespace TheGrass.Presentation.View;

/// <summary>A point on the ground, in metres from the corner (0, 0) of the map; for drawing only.</summary>
public readonly record struct WorldPoint(float X, float Z);
