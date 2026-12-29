using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

#pragma warning disable CS9113 // Signatures only, until the green step.
namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>What holds each face for a new ditch, the same for the tool and for the command handler.</summary>
public sealed class DitchFaceUse(
    ITerrainReader terrain, IRoadFootprintReader roads, RoadNetwork network, IRoadDecks decks)
    : IFaceReader
{
    public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
}
