using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>Where the holes of a capture are and how a trace runs over them.</summary>
/// <remarks>A cell is a hole for what it was made for, never for its height: the water of the generated map or a trench,
/// until anything fills it.</remarks>
internal sealed class DitchHoles(WorldCapture capture, CaptureTerrainReader terrain)
{
    private readonly HashSet<CellIndex> _openTrenches = OpenTrenchesOf(capture);

    public bool Contains(CellIndex cell) =>
        _openTrenches.Contains(cell) || (capture.Water.Contains(cell) && terrain.Column(cell).FillCount == 0);

    /// <returns>The faces of a stroke and the cells they join, from its start; null if the rules of the ditch
    /// have to refuse it whole.</returns>
    public (IReadOnlyList<FaceIndex> Faces, List<CellIndex> Cells)? ChainOf(Stroke stroke)
    {
        var (width, height) = (terrain.Shape.WidthCells, terrain.Shape.HeightCells);
        ChannelChain chain;
        try
        {
            chain = ChannelResolve.ResolveChannel(stroke, width, height, DitchMouths.FreeFaces.Instance);
        }
        catch (ArgumentException)
        {
            // An arc may bend past what a position can hold.
            return null;
        }

        if (chain.Fault != ChannelFault.None)
        {
            return null;
        }

        var faces = chain.Faces.Select(face => face.Face).ToArray();

        return (faces, DitchMouths.CellsOf(stroke, faces, terrain.Shape));
    }

    // What an order dug with a shape and nothing has filled since: the fills under a trench are of the ground it was dug
    // in. An order that also filled a cell it dug was cancelled, and filled it back. What a road or a level area dug
    // has no shape.
    private static HashSet<CellIndex> OpenTrenchesOf(WorldCapture capture)
    {
        var open = new HashSet<CellIndex>();
        foreach (var excavation in capture.Earthworks.Excavations)
        {
            if (!excavation.Shapes.IsEmpty)
            {
                open.UnionWith(excavation.Cells);
            }

            open.ExceptWith(excavation.Filled);
        }

        return open;
    }
}
