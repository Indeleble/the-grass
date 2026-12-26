using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>Built roads that other roads join, over the network of <see cref="EditRoadGame"/> (story 143).</summary>
internal sealed class NodeMergeGame
{
    public const int Ground = EditRoadGame.Ground;

    private static readonly (int X, int Z) DefaultBranch = (0, 12_000);

    public EditRoadGame Game { get; } = new();

    public RoadNetwork Network => Game.Network;

    public IReadOnlyList<RoadSection> Live => [.. Network.SectionIds.Where(Network.HasLiveSection).Select(Network.Section)];

    public static Stroke Lines(params Mm2[] points) =>
        new([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);

    public RoadNodeId Node(Mm2 at, int heightTenthMm = Ground) => Network.AddNode(at, heightTenthMm);

    /// <summary>A built section; what is not given is that of a straight road that follows the terrain.</summary>
    public RoadSectionId Add(RoadNodeId start, RoadNodeId end, Laying laying = default)
    {
        var stroke = laying.Stroke ?? Lines(Network.Node(start).Position, Network.Node(end).Position);
        var id = Network.AddSection(new(
            laying.Road ?? Network.AddRoad(), start, end, laying.TypeId, laying.WidthMm ?? EditRoadGame.Width,
            laying.PlanMode, laying.ProfileMode, stroke));
        Network.Transition(id, RoadSectionState.UnderConstruction);
        Network.Transition(id, RoadSectionState.Built);

        return id;
    }

    /// <summary>A built section along a stroke, on nodes of its own.</summary>
    public RoadSectionId Add(Stroke stroke) =>
        Add(Node(stroke.Points[0].Position), Node(stroke.Points[^1].Position), new(Stroke: stroke));

    /// <summary>A built road that ends at the node.</summary>
    public RoadSectionId Branch(RoadNodeId node, (int X, int Z)? way = null)
    {
        var (at, (x, z)) = (Network.Node(node).Position, way ?? DefaultBranch);

        return Add(node, Node(new(at.X + x, at.Z + z)));
    }

    /// <summary>A built road that cuts another at that point of its axis, as a T.</summary>
    public (RoadNodeId Node, RoadSectionId Branch) Tee(Mm2 at)
    {
        var cut = Live.MinBy(section => RoadPlanTopology.ClosestOn(Network.Axis(section.Id), at).SquaredDistanceMm2);
        var outcome = Game.Send(new SplitSectionCommand(cut.Id, at));
        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
        var node = new RoadNodeId(outcome.ResultValue);

        return (node, Branch(node));
    }

    public void Delete(params RoadSectionId[] sections)
    {
        var outcome = Game.Send(new DeleteSegmentsCommand([.. sections.Order()]));
        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
    }

    public int BranchesAt(RoadNodeId node) => Live.Count(section => section.Start == node || section.End == node);

    public Mm2[] AxisOf(RoadSectionId id) => Network.Axis(id).ToArray();

    /// <summary>What two networks must agree on however they were left so: all but the identifiers of the sections.</summary>
    public string Layout() => string.Join('\n', Live.Select(section => string.Join(
            ' ', section.Road.Value, section.PlanMode, section.Condition.State, section.Start.Value, section.End.Value,
            string.Join(';', AxisOf(section.Id).Select(vertex => $"{vertex.X},{vertex.Z}"))))
        .Order(StringComparer.Ordinal));
}

/// <summary>How a section of these tests is laid.</summary>
internal readonly record struct Laying(
    RoadId? Road = null, Stroke? Stroke = null, int TypeId = 0, int? WidthMm = null,
    RoadPlanMode PlanMode = RoadPlanMode.Straight, RoadProfileMode ProfileMode = RoadProfileMode.FollowTerrain);

/// <summary>Lines and arcs one after another, each tangent to the one before; a positive turn goes from east to south.</summary>
internal sealed class TangentWalk(double x, double z, double headingDegrees)
{
    private double _x = x;
    private double _z = z;
    private double _heading = headingDegrees * Math.PI / 180;

    public Stroke Line(double lengthMm)
    {
        var start = Rounded();
        (_x, _z) = (_x + (lengthMm * Math.Cos(_heading)), _z + (lengthMm * Math.Sin(_heading)));

        return new([new(start), new(Rounded())], [default(Primitive)]);
    }

    public Stroke Arc(double radiusMm, double turnDegrees)
    {
        var start = Rounded();
        var (sign, turn) = (Math.Sign(turnDegrees), turnDegrees * Math.PI / 180);
        var (centreX, centreZ) = (_x - (sign * radiusMm * Math.Sin(_heading)), _z + (sign * radiusMm * Math.Cos(_heading)));
        _heading += turn;
        (_x, _z) = (centreX + (sign * radiusMm * Math.Sin(_heading)), centreZ - (sign * radiusMm * Math.Cos(_heading)));
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Cos(turn / 2)));

        return new([new(start), new(Rounded())], [new Primitive(sign * sagitta)]);
    }

    /// <summary>An arc of that many chords, each of that length.</summary>
    public Stroke Chords(double radiusMm, double chordMm, int count) =>
        Arc(Math.Abs(radiusMm), Math.Sign(radiusMm) * count * 2 * Math.Asin(chordMm / (2 * Math.Abs(radiusMm))) * 180 / Math.PI);

    private Mm2 Rounded() => new((int)Math.Round(_x), (int)Math.Round(_z));
}
