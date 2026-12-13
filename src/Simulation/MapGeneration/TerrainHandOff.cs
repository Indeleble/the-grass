using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The valley as the terrain grid takes it (ADR-0009 D11; ADR-0008 D3): from here on the grid is the only owner
/// of heights and strata. The rock of an outcrop goes in as a stratum of the pile, resting on its base.
/// </summary>
internal static class TerrainHandOff
{
    public static InitialTerrain Of(ValleyContent content)
    {
        var (relief, column) = (content.Relief, content.Column);
        var side = relief.SideCells;
        return new InitialTerrain
        {
            Shape = new GridShape(side, side, ChunkRelief.ChunkSideCells),
            SubstrateIds = column.SubstrateIds,
            Surface = relief.Heights,
            ReferenceSurface = column.Reference,
            TopLayerSubstrate = column.TopLayer,
            BottomSubstrate = column.Bottom,
            BottomTop = column.BottomTop,
            Occupancy = new byte[relief.Heights.Length],
            FillStrata =
            [
                // The cells of an outcrop are rock, and rock never carries soil.
                .. content.Skeleton.Outcrops.SelectMany(outcrop => outcrop.Cells).Select(cell => new FillStratumRow(
                    new CellIndex(cell.Cell),
                    column.TopLayer[cell.Cell],
                    relief.Heights[cell.Cell] - cell.Base,
                    HasSoil: false)),
            ],
            RiverInlets = Cells(content.Water.Entries),
            RiverOutlets = Cells(content.Water.Exits),
        };
    }

    private static CellIndex[] Cells(int[] indices) => [.. indices.Select(index => new CellIndex(index))];
}
