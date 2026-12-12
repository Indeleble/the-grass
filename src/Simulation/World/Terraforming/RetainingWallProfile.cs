namespace TheGrass.Simulation.World.Terraforming;

/// <summary>How a drop is held at an edge with a wall: the wall, and the rest battered above it (F5).</summary>
/// <param name="WallHeightUnits">In units of elevation.</param>
/// <param name="ExcessUnits">The drop left above the crown.</param>
public readonly record struct RetainingWallProfile(int WallHeightUnits, int ExcessUnits)
{
    public static RetainingWallProfile Of(WallMaterialParameters material, int dropUnits)
    {
        var height = WallMaterial.HeightUnits(material, dropUnits);
        return new RetainingWallProfile(height, dropUnits - height);
    }
}
