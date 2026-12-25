using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Vegetation;

public sealed partial class HerbaceousLayer : IHashableState
{
    public string SystemId => "vegetation.herbaceous";

    public void WriteState(ICanonicalWriter writer)
    {
    }
}
