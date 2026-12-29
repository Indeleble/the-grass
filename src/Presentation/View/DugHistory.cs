using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// What the orders have done to each cell, to say whether a shape holds there at the height of its ground. The rule is
/// that of <see cref="PublishedEarthworks.Excavations"/>.
/// </summary>
internal sealed class DugHistory
{
    private readonly Dictionary<int, long> _lastCut = [];
    private readonly Dictionary<int, long> _lastFill = [];

    // The bottoms of the shapes that no later cut voids, by cell: with the ground at one of them that shape holds.
    private readonly HashSet<(int Cell, int Bottom)> _standing = [];

    // For each cell, the cuts that no fill has undone: the order and the bottom of the shape it cut with.
    private readonly Dictionary<int, List<(long Order, int Bottom)>> _cuts = [];

    /// <param name="excavations">By ascending order.</param>
    /// <param name="shapes">Those of all of them.</param>
    public void Take(ImmutableArray<PublishedExcavation> excavations, IReadOnlyCollection<DugShape> shapes)
    {
        _lastCut.Clear();
        _lastFill.Clear();
        _standing.Clear();
        _cuts.Clear();
        foreach (var entry in excavations)
        {
            foreach (var cell in entry.Cells)
            {
                _lastCut[cell.Value] = entry.Order;
            }

            foreach (var cell in entry.Filled)
            {
                _lastFill[cell.Value] = entry.Order;
            }
        }

        var cutByOrder = excavations.ToDictionary(
            entry => entry.Order, entry => entry.Cells.Select(cell => cell.Value).ToHashSet());
        foreach (var shape in shapes)
        {
            Take(shape, cutByOrder[shape.Order]);
        }
    }

    /// <returns>The last order that cut the cell; null if none has.</returns>
    public long? LastOrderOf(int cell) => _lastCut.TryGetValue(cell, out var order) ? order : null;

    /// <summary>For a cell of the band of the shape.</summary>
    public bool Holds(DugShape shape, int cell, int ground)
    {
        if (ground == shape.BottomUnits)
        {
            return !IsVoided(shape, cell);
        }

        return ground < shape.BottomUnits && _standing.Contains((cell, ground)) && WasCutDownTo(shape, cell);
    }

    private void Take(DugShape shape, HashSet<int> cut)
    {
        foreach (var cell in shape.Cells)
        {
            if (!IsVoided(shape, cell))
            {
                _standing.Add((cell, shape.BottomUnits));
            }

            if (cut.Contains(cell) && !IsFilledSince(cell, shape.Order))
            {
                CutsOf(cell).Add((shape.Order, shape.BottomUnits));
            }
        }
    }

    private List<(long Order, int Bottom)> CutsOf(int cell)
    {
        if (!_cuts.TryGetValue(cell, out var cuts))
        {
            _cuts.Add(cell, cuts = []);
        }

        return cuts;
    }

    private bool IsVoided(DugShape shape, int cell) => _lastCut.TryGetValue(cell, out var last) && shape.Order < last;

    // The closing fill of a cancelled order comes after its own cuts.
    private bool IsFilledSince(int cell, long order) => _lastFill.TryGetValue(cell, out var fill) && fill >= order;

    private bool WasCutDownTo(DugShape shape, int cell) =>
        _cuts.TryGetValue(cell, out var cuts)
        && cuts.Exists(cut => cut.Order <= shape.Order && cut.Bottom <= shape.BottomUnits);
}
