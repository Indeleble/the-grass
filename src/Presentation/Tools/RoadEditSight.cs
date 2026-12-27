using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>A piece of road to draw; a node is an axis of a single point.</summary>
public sealed record RoadShape(ReadOnlyMemory<Mm2> Axis, int WidthMm);

/// <summary>What Edit draws over the roads, one list per look.</summary>
/// <param name="Highlighted">What a click would select.</param>
/// <param name="Marked">What is marked to be erased, not confirmed yet.</param>
/// <param name="Queued">What the orders in the queue will erase.</param>
public sealed record RoadEditDrawing(
    IReadOnlyList<RoadShape> Highlighted,
    IReadOnlyList<RoadShape> Selected,
    IReadOnlyList<RoadShape> Marked,
    IReadOnlyList<RoadShape> Queued);

/// <summary>
/// What Edit has selected and under the cursor, and the drawing of it (drawing tools, rules 7 and 15). What is no longer
/// live is let go. It belongs to the view thread.
/// </summary>
public sealed class RoadEditSight(RoadEditController edit)
{
    private Dictionary<long, PublishedRoadSection> _live = [];
    private RoadEditDrawing? _drawing;

    // What the drawing was made of: the lists of the controller are new ones whenever they change.
    private (IReadOnlyList<long> Marked, IReadOnlyList<long> Queued) _drawn;

    /// <summary>The network of the last publication taken; null before the first.</summary>
    public PublishedRoadNetwork? Network { get; private set; }

    public RoadSelection Selected { get; private set; }

    public RoadSelection Highlighted { get; private set; }

    /// <summary>The same instance while nothing of it changes.</summary>
    public RoadEditDrawing Drawing
    {
        get
        {
            var lists = (edit.Marked, edit.Queued);
            if (_drawing is null || !ReferenceEquals(lists.Marked, _drawn.Marked) || !ReferenceEquals(lists.Queued, _drawn.Queued))
            {
                _drawn = lists;
                _drawing = new(ShapesOf(Highlighted), ShapesOf(Selected), ShapesOf(edit.Marked), ShapesOf(edit.Queued));
            }

            return _drawing;
        }
    }

    public void Take(PublishedRoadNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        if (ReferenceEquals(network, Network))
        {
            return;
        }

        Network = network;
        _live = network.SectionsNear(new(int.MinValue, int.MinValue), new(int.MaxValue, int.MaxValue))
            .Select(network.Section)
            .ToDictionary(section => section.Id);
        Selected = StillLive(Selected);
        Highlighted = StillLive(Highlighted);
        _drawing = null;
    }

    public void Select(RoadSelection selection)
    {
        if (selection != Selected)
        {
            Selected = selection;
            _drawing = null;
        }
    }

    public void Highlight(RoadSelection selection)
    {
        if (selection != Highlighted)
        {
            Highlighted = selection;
            _drawing = null;
        }
    }

    /// <summary>Lets go of the selection and of the highlight.</summary>
    /// <returns>False if nothing was selected.</returns>
    public bool TryRelease()
    {
        var had = Selected.Kind != RoadSelectionKind.None;
        Select(default);
        Highlight(default);
        return had;
    }

    private RoadSelection StillLive(RoadSelection selection) =>
        SectionsOf(selection).Any() ? selection : default;

    private IEnumerable<PublishedRoadSection> SectionsOf(RoadSelection selection) =>
        selection.Kind switch
        {
            RoadSelectionKind.Road => _live.Values.Where(section => section.Road == selection.Id).OrderBy(section => section.Id),
            RoadSelectionKind.Section => _live.TryGetValue(selection.Id, out var section) ? [section] : [],
            RoadSelectionKind.Node => _live.Values.Where(section => section.Start == selection.Id || section.End == selection.Id),
            _ => [],
        };

    private IReadOnlyList<RoadShape> ShapesOf(RoadSelection selection)
    {
        var sections = SectionsOf(selection).ToList();
        if (selection.Kind != RoadSelectionKind.Node || sections.Count == 0)
        {
            return [.. sections.Select(ShapeOf)];
        }

        Mm2[] at = [Network!.Node(selection.Id).Position];

        return [new(at, sections.Max(section => section.WidthMm))];
    }

    private IReadOnlyList<RoadShape> ShapesOf(IReadOnlyList<long> ids) =>
        [.. ids.Where(_live.ContainsKey).Select(id => ShapeOf(_live[id]))];

    private RoadShape ShapeOf(PublishedRoadSection section) => new(Network!.Axis(section.Id), section.WidthMm);
}
