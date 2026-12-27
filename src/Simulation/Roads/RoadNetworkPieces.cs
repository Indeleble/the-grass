#pragma warning disable CA1822 // Signatures only: the implementation reads the state.
namespace TheGrass.Simulation.Roads;

public sealed partial class RoadNetwork
{
    /// <summary>Whether the network keeps the pieces of its roads: only one made by Create, which has the rules.</summary>
    public bool HasPieces => false;

    /// <summary>How many pieces have been made again so far, for the tests.</summary>
    internal long PiecesRemade => 0;

    /// <summary>The pieces of every section that is not in a final state and of the junctions at their ends.</summary>
    public RoadPieces Pieces() => RoadPieces.Empty;

    /// <summary>The whole pieces that touch a chunk, borders included, with their edges on the border of the network.</summary>
    public RoadPieces PiecesInChunk(int chunk) => RoadPieces.Empty;
}
