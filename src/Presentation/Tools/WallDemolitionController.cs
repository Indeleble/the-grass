using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Demolishing built walls (story tools 157): marks the wall pointed at, sends an order per marked wall and gives it
/// back if the order is turned down. It belongs to the view thread.
/// </summary>
public sealed class WallDemolitionController(IPlayerCommandInbox inbox, GridShape shape)
{
    private readonly IPlayerCommandInbox _inbox = inbox;
    private readonly GridShape _shape = shape;

    /// <summary>The walls marked, by ascending id.</summary>
    public IReadOnlyList<WallId> Marked => throw new NotImplementedException();

    /// <summary>Why the last order was turned down, until the player acts on the marks again; null if none was.</summary>
    public ReasonCode? Rejection => throw new NotImplementedException();

    /// <summary>Takes the built walls of the latest publication that carried them.</summary>
    public void Take(ImmutableArray<StandingWall> walls) => throw new NotImplementedException();

    /// <summary>Called once with every publication, also with the tool closed.</summary>
    public void PublicationApplied(StepPublication publication) => throw new NotImplementedException();

    /// <summary>Marks the wall nearest to a point of the plan.</summary>
    /// <returns>False if there is no wall within the radius.</returns>
    public bool Mark(Mm2 ground, int radiusMm) => throw new NotImplementedException();

    public void Discard() => throw new NotImplementedException();

    /// <summary>Sends the demolition of every marked wall, whole, and leaves no marks.</summary>
    public void Confirm() => throw new NotImplementedException();

    public static TextKey TextOf(ReasonCode reason) => throw new NotImplementedException();
}
