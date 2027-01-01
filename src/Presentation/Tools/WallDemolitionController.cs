using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.View;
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
/// <remarks>[PREGUNTA: aplicada la recomendada] "The whole wall" is the wall of the simulation, a straight stretch of
/// what was drawn, as deleting takes a straight stretch of road; a wall drawn with a bend is two.</remarks>
public sealed class WallDemolitionController(IPlayerCommandInbox inbox, GridShape shape)
{
    private const string ToolId = "terrain.demolish_wall";

    // A universal unit conversion.
    private const float MillimetresPerMetre = 1_000f;

    private static readonly TextKey NoSuchWall = new("tools.rejected.demolish.no_such_wall");
    private static readonly TextKey Unfinished = new("tools.rejected.demolish.unfinished");
    private static readonly TextKey HoldsAnother = new("tools.rejected.demolish.holds_another");
    private static readonly TextKey Withdrawn = new("tools.rejected.withdrawn");
    private static readonly TextKey Other = new("tools.rejected.other");

    private readonly GridShape _shape = shape;
    private readonly OrderTracker _orders = new(inbox);
    private readonly SortedSet<WallId> _marked = [];
    private readonly HashSet<WallId> _queued = [];
    private ImmutableArray<StandingWall> _walls = [];
    private WallId[] _markedList = [];

    /// <summary>The walls marked, by ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<WallId> Marked => _markedList;

    /// <summary>Why the last order was turned down, until the player acts on the marks again; null if none was.</summary>
    public ReasonCode? Rejection { get; private set; }

    /// <summary>Takes the built walls of the latest publication that carried them.</summary>
    public void Take(ImmutableArray<StandingWall> walls)
    {
        _walls = walls;
        _queued.RemoveWhere(wall => !IsStanding(wall));
        if (_marked.RemoveWhere(wall => !IsStanding(wall)) > 0)
        {
            Refresh();
        }
    }

    /// <summary>Called once with every publication, also with the tool closed.</summary>
    public void PublicationApplied(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        var earthworks = publication.Shared<PublishedEarthworks>();
        if (earthworks.Length > 0)
        {
            Take(earthworks[^1].Walls);
        }

        _orders.Read(publication);
        foreach (var order in _orders.TakeSettled(ToolId))
        {
            Settle(order);
        }
    }

    /// <summary>Marks the wall nearest to a point of the plan; one already on its way out is not marked again.</summary>
    /// <returns>False if there is no wall within the radius.</returns>
    public bool Mark(Mm2 ground, int radiusMm)
    {
        if (!TryFindNearest(ground, radiusMm, out var wall))
        {
            return false;
        }

        if (!_queued.Contains(wall) && _marked.Add(wall))
        {
            Rejection = null;
            Refresh();
        }

        return true;
    }

    /// <returns>Whether the wall that <see cref="Mark"/> would take there is already on its way out.</returns>
    public bool IsQueued(Mm2 ground, int radiusMm) =>
        TryFindNearest(ground, radiusMm, out var wall) && _queued.Contains(wall);

    /// <summary>
    /// Where the ray of the camera first meets the face of a wall, which is flat and stands on its line up to its crown.
    /// </summary>
    /// <param name="ground">The ground the ray meets, which hides what is beyond it; null with none.</param>
    /// <returns>The point of the face, with the height on Y; null if no face is seen along the ray.</returns>
    public Vector3? FaceUnder(CameraRay ray, Vector3? ground)
    {
        var nearest = ground is { } hit
            ? Vector3.Dot(hit - ray.Origin, ray.Direction) / ray.Direction.LengthSquared()
            : float.PositiveInfinity;
        Vector3? face = null;
        foreach (var section in _walls)
        {
            if (section.Line is { } line && CrossingOf(ray, line) is { } distance && distance < nearest)
            {
                var point = ray.Origin + (ray.Direction * distance);
                if (point.Y <= section.Crown.Units / (float)Elevation.UnitsPerMetre)
                {
                    (nearest, face) = (distance, point);
                }
            }
        }

        return face;
    }

    public void Discard()
    {
        _marked.Clear();
        Rejection = null;
        Refresh();
    }

    /// <summary>Sends the demolition of every marked wall, whole, and leaves no marks.</summary>
    public void Confirm()
    {
        foreach (var wall in _markedList)
        {
            var command = new DemolishWallCommand(wall);
            _orders.Submit(in command, new OrderLabel(ToolId, wall.Value));
            _queued.Add(wall);
        }

        Discard();
    }

    /// <returns>The key of the text that says why a demolition came back.</returns>
    public static TextKey TextOf(ReasonCode reason)
    {
        if (reason == DemolishWallRejections.NoSuchWall)
        {
            return NoSuchWall;
        }

        if (reason == DemolishWallRejections.WallOrderUnfinished)
        {
            return Unfinished;
        }

        if (reason == WorkOrderRejections.WallWithoutSupport)
        {
            return HoldsAnother;
        }

        if (reason == ReasonCode.None)
        {
            return Withdrawn;
        }

        return WorkOrderRejections.IdOf(reason) is { } id ? TerrainRejectionTexts.Of(id) : Other;
    }

    private void Settle(TrackedOrder order)
    {
        // An applied one stays queued: the wall falls a step later, and Take forgets it then.
        if (order.State == OrderState.Applied)
        {
            return;
        }

        var wall = new WallId(order.Label.PlanId);
        _queued.Remove(wall);
        Rejection = order.Reason;
        if (IsStanding(wall) && _marked.Add(wall))
        {
            Refresh();
        }
    }

    // How far along the ray it passes over the line, seen in plan; null if it never does or the line runs along it.
    private static float? CrossingOf(CameraRay ray, WallStretch line)
    {
        var from = new Vector2(line.From.X, line.From.Z) / MillimetresPerMetre;
        var along = (new Vector2(line.To.X, line.To.Z) / MillimetresPerMetre) - from;
        var direction = new Vector2(ray.Direction.X, ray.Direction.Z);
        var cross = Cross(direction, along);
        if (cross == 0)
        {
            return null;
        }

        var toLine = from - new Vector2(ray.Origin.X, ray.Origin.Z);
        var distance = Cross(toLine, along) / cross;
        var onLine = Cross(toLine, direction) / cross;
        return distance >= 0 && onLine is >= 0 and <= 1 ? distance : null;
    }

    private static float Cross(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    private void Refresh() => _markedList = [.. _marked];

    private bool IsStanding(WallId wall) => _walls.Any(section => section.Wall == wall);

    // The lowest id of those equally near.
    private bool TryFindNearest(Mm2 ground, int radiusMm, out WallId wall)
    {
        var near = _walls.Select(section => (section.Wall, Distance: DistanceMm(section, ground)))
            .Where(one => one.Distance <= radiusMm)
            .OrderBy(one => one.Distance)
            .ThenBy(one => one.Wall)
            .ToArray();
        wall = near.Length > 0 ? near[0].Wall : default;
        return near.Length > 0;
    }

    // To the piece of its line; a section saved before the lines were kept is told by the centre of its cell.
    private double DistanceMm(StandingWall section, Mm2 ground)
    {
        var (from, to) = section.Line is { } line ? (line.From, line.To) : CentreOf(section.Cell);
        return RoadFieldSection.DistanceToSegment(ground.X, ground.Z, from, to);
    }

    private (Mm2 From, Mm2 To) CentreOf(CellIndex cell)
    {
        var at = _shape.CellAt(cell);
        var centre = new Mm2(
            (at.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
            (at.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));
        return (centre, centre);
    }
}
