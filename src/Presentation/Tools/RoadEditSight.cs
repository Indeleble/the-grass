using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>The heights of the two ends of a deck, in metres.</summary>
public readonly record struct DeckRamp(float StartM, float EndM);

/// <summary>A piece of road to draw; a node is an axis of a single point.</summary>
/// <param name="Deck">The ramp of a footbridge; null for what lies on the ground.</param>
public sealed record RoadShape(ReadOnlyMemory<Mm2> Axis, int WidthMm, DeckRamp? Deck = null)
{
    /// <summary>The height the drawing lies at over a point of the plan, in metres.</summary>
    public float HeightAt(Vector2 metres, Func<Vector2, float> groundHeightM) =>
        Axis.IsEmpty ? 0 : groundHeightM(metres);
}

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
public sealed class RoadEditSight(RoadEditController edit, int? footbridgeTypeId)
{
    private readonly int? _footbridgeTypeId = footbridgeTypeId;
    private Dictionary<long, PublishedRoadSection> _live = [];
    private RoadEditDrawing? _drawing;

    // Each list is kept while what it is made of does not change: the drawing remakes only what is a new instance.
    private IReadOnlyList<RoadShape>? _highlightedShapes;
    private IReadOnlyList<RoadShape>? _selectedShapes;

    // The lists of the controller are new ones whenever they change.
    private (IReadOnlyList<long>? Ids, IReadOnlyList<RoadShape> Shapes) _marked;
    private (IReadOnlyList<long>? Ids, IReadOnlyList<RoadShape> Shapes) _queued;

    /// <summary>The network of the last publication taken; null before the first.</summary>
    public PublishedRoadNetwork? Network { get; private set; }

    public RoadSelection Selected { get; private set; }

    public RoadSelection Highlighted { get; private set; }

    /// <summary>The same instance while nothing of it changes.</summary>
    public RoadEditDrawing Drawing
    {
        get
        {
            Follow(ref _marked, edit.Marked);
            Follow(ref _queued, edit.Queued);
            return _drawing ??= new(
                _highlightedShapes ??= ShapesOf(Highlighted),
                _selectedShapes ??= ShapesOf(Selected),
                _marked.Shapes,
                _queued.Shapes);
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
        (_highlightedShapes, _selectedShapes, _marked, _queued, _drawing) = (null, null, default, default, null);
    }

    public void Select(RoadSelection selection)
    {
        if (selection != Selected)
        {
            Selected = selection;
            (_selectedShapes, _drawing) = (null, null);
        }
    }

    public void Highlight(RoadSelection selection)
    {
        if (selection != Highlighted)
        {
            Highlighted = selection;
            (_highlightedShapes, _drawing) = (null, null);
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

    private void Follow(
        ref (IReadOnlyList<long>? Ids, IReadOnlyList<RoadShape> Shapes) list, IReadOnlyList<long> ids)
    {
        if (!ReferenceEquals(list.Ids, ids))
        {
            list = (ids, ShapesOf(ids));
            _drawing = null;
        }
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
