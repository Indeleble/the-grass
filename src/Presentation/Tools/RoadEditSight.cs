using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>The heights of the two ends of a deck, in metres.</summary>
public readonly record struct DeckRamp(float StartM, float EndM);

/// <summary>A piece of road to draw; a node is an axis of a single point.</summary>
/// <param name="Deck">The ramp of a footbridge; null for what lies on the ground.</param>
public sealed record RoadShape(ReadOnlyMemory<Mm2> Axis, int WidthMm, DeckRamp? Deck = null)
{
    /// <summary>The height the drawing lies at over a point of the plan, in metres: that of the ground, or on a deck
    /// that of the ramp between its nodes at the nearest point of the axis, without the lift
    /// <see cref="View.FootbridgeMesh"/> draws the deck with.</summary>
    public float HeightAt(Vector2 metres, Func<Vector2, float> groundHeightM)
    {
        ArgumentNullException.ThrowIfNull(groundHeightM);
        if (Deck is not { } deck)
        {
            return groundHeightM(metres);
        }

        var (along, length) = DistancesOf(metres);

        return length > 0 ? deck.StartM + ((deck.EndM - deck.StartM) * along / length) : deck.StartM;
    }

    // How far along the axis its nearest point to this one is, and how long the whole axis is.
    private (float Along, float Length) DistancesOf(Vector2 metres)
    {
        var axis = Axis.Span;
        var (along, length, nearest) = (0f, 0f, float.PositiveInfinity);
        for (var index = 1; index < axis.Length; index++)
        {
            var from = PlanCut.MetresOf(axis[index - 1]);
            var side = PlanCut.MetresOf(axis[index]) - from;
            var sideM = side.Length();

            // A repeated point leaves a side with no direction.
            if (sideM <= 0)
            {
                continue;
            }

            var part = Math.Clamp(Vector2.Dot(metres - from, side) / (sideM * sideM), 0, 1);
            var distance = Vector2.DistanceSquared(metres, from + (side * part));
            if (distance < nearest)
            {
                (nearest, along) = (distance, length + (sideM * part));
            }

            length += sideM;
        }

        return (along, length);
    }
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
    private const float MillimetresPerMetre = 1000f;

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

        return [DiscShapeOf(Network!.Node(selection.Id), sections)];
    }

    // A disc is flat: over decks it lies as high as any of them gets under it, so none of them hides a part of it.
    private RoadShape DiscShapeOf(PublishedRoadNode node, List<PublishedRoadSection> sections)
    {
        Mm2[] at = [node.Position];
        var widthMm = sections.Max(section => section.WidthMm);
        var radiusM = (float)RoadShapePieces.DiscRadiusMm(widthMm) / MillimetresPerMetre;
        var heights = sections.Where(IsFootbridge).Select(section => HighestNear(node, section, radiusM)).ToList();
        DeckRamp? deck = heights.Count > 0 ? new DeckRamp(heights.Max(), heights.Max()) : null;

        return new(at, widthMm, deck);
    }

    // The highest point of the ramp of a footbridge no farther than that along it from one of its ends.
    private float HighestNear(PublishedRoadNode node, PublishedRoadSection section, float reachM)
    {
        var other = Network!.Node(section.Start == node.Id ? section.End : section.Start);
        var axis = Network.Axis(section.Id).Span;
        var lengthM = 0f;
        for (var index = 1; index < axis.Length; index++)
        {
            lengthM += Vector2.Distance(PlanCut.MetresOf(axis[index - 1]), PlanCut.MetresOf(axis[index]));
        }

        var share = lengthM > reachM ? reachM / lengthM : 1;

        return HeightM(node) + (Math.Max(0, HeightM(other) - HeightM(node)) * share);
    }

    private IReadOnlyList<RoadShape> ShapesOf(IReadOnlyList<long> ids) =>
        [.. ids.Where(_live.ContainsKey).Select(id => ShapeOf(_live[id]))];

    private RoadShape ShapeOf(PublishedRoadSection section) =>
        new(Network!.Axis(section.Id), section.WidthMm, DeckOf(section));

    private DeckRamp? DeckOf(PublishedRoadSection section) => IsFootbridge(section)
        ? new DeckRamp(HeightM(Network!.Node(section.Start)), HeightM(Network.Node(section.End)))
        : null;

    private bool IsFootbridge(PublishedRoadSection section) => section.TypeId == _footbridgeTypeId;

    private static float HeightM(PublishedRoadNode node) =>
        node.HeightTenthMm / TerrainHeightSampler.ElevationUnitsPerMetre;
}
