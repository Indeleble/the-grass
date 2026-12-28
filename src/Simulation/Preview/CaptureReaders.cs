using System;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>
/// What a plan is evaluated against when it is read from a capture (ADR-0016 D8). It has no water: the capture
/// carries none and no rule of a roads plan reads it (roads rule 9), as in <see cref="RoadStateReaders"/>.
/// </summary>
public sealed class CaptureReaders : IWorldReaders
{
    private readonly CaptureEarthworksReader? _earthworks;

    public CaptureReaders(WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);
        Roads = new CaptureRoadReader(capture);
        Terrain = new CaptureTerrainReader(capture);
        Obstacles = RoadObstacles.Over(capture.Earthworks.Stockpiles);
    }

    /// <param name="substrates">The catalogue the earthworks are priced with.</param>
    /// <param name="parameters">The terraforming parameters, already loaded.</param>
    public CaptureReaders(
        WorldCapture capture, IReadOnlyList<Substrate> substrates, TerraformingParameters parameters)
        : this(capture)
    {
        _earthworks = new CaptureEarthworksReader(Terrain, substrates, parameters, capture.Earthworks);
    }

    public IRoadNetworkReader Roads { get; }

    public ITerrainReader Terrain { get; }

    public IRoadObstacleReader Obstacles { get; }

    /// <summary>The earthworks of a road; only a capture built with the parameters of terraforming has them.
    /// </summary>
    public IRoadEarthworksReader Earthworks =>
        _earthworks ?? throw new NotSupportedException("These readers were built without the parameters to price earthworks.");

    /// <summary>A terraforming plan priced over the capture; only a capture built with the parameters has it.
    /// </summary>
    public ITerraformingReader Terraforming =>
        _earthworks ?? throw new NotSupportedException("These readers were built without the parameters to price a terraforming plan.");
}
