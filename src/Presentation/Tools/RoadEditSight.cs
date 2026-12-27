using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>A piece of road to draw; a node is an axis of a single point.</summary>
public sealed record RoadShape(ReadOnlyMemory<Mm2> Axis, int WidthMm);

/// <summary>What Edit draws over the roads, one list per look.</summary>
public sealed record RoadEditDrawing(
    IReadOnlyList<RoadShape> Highlighted,
    IReadOnlyList<RoadShape> Selected,
    IReadOnlyList<RoadShape> Marked,
    IReadOnlyList<RoadShape> Queued);

public sealed class RoadEditSight(RoadEditController edit)
{
    public PublishedRoadNetwork? Network => throw new NotImplementedException();

    public RoadSelection Selected => throw new NotImplementedException();

    public RoadSelection Highlighted => throw new NotImplementedException();

    public RoadEditDrawing Drawing => throw new NotImplementedException(edit.ToString());

    public void Take(PublishedRoadNetwork network) => throw new NotImplementedException();

    public void Select(RoadSelection selection) => throw new NotImplementedException();

    public void Highlight(RoadSelection selection) => throw new NotImplementedException();

    public bool TryRelease() => throw new NotImplementedException();
}
