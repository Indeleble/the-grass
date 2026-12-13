namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Which earth of which stockpile a fill takes.</summary>
public sealed class EarthReservations(
    Stockpiles stockpiles, StockpilePlacement placement, ExcavatedMaterials materials,
    TerraformingParameters parameters)
{
    public override string ToString() => $"{stockpiles}{placement}{materials}{parameters}";
}
