using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>
/// The traced ditches as state, in an entity table (ADR-0006). The faces of each one are derived from its stroke:
/// their canals are state of the terrain grid (ADR-0020 D2).
/// </summary>
public sealed partial class Ditches : IDitchReader
{
    private const string Owner = "ditches";

    private readonly EntityTable<DitchId> _ditches = new();
    private readonly Column<int> _typeIds;
    private readonly Column<Traced> _traced;
    // Derived: given by whoever adds the ditch and resolved again after a load.
    private readonly Column<Chain> _chains;
    private readonly IContentTable<DitchType> _types;
    private readonly ITerrainReader _terrain;

    public Ditches(IContentTable<DitchType> types, ITerrainReader terrain)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(terrain);
        (_types, _terrain) = (types, terrain);
        _typeIds = _ditches.AddContentRefColumn(Owner);
        _traced = _ditches.AddColumn<Traced>(Owner);
        _chains = _ditches.AddColumn<Chain>(Owner);
    }

    public int Count => _ditches.Count;

    public ReadOnlySpan<DitchId> Ids => _ditches.Ids;

    public Ditch DitchOf(DitchId id)
    {
        var row = RowOf(id);

        var (stroke, slope, pins, state) = _traced[row];

        return new(id, stroke, _typeIds[row], slope, pins, state);
    }

    public IReadOnlyList<ResolvedFace> FacesOf(DitchId id) => _chains[RowOf(id)].Faces;

    /// <summary>
    /// Registers a ditch that is already dug, operational at once. For the handler of its command alone, which
    /// digs the faces and validates the order.
    /// </summary>
    /// <param name="stroke">What was drawn.</param>
    /// <param name="typeId">The load integer of its type.</param>
    /// <param name="slope">Fall of the bed per metre of ditch; never negative.</param>
    /// <param name="pins">Fixed beds; none in the MVP.</param>
    /// <param name="chain">The faces the stroke resolves to; without a fault.</param>
    /// <exception cref="ArgumentException">No such type, a negative slope or a chain with a fault.</exception>
    internal DitchId Add(
        Stroke stroke, int typeId, Ratio slope, IReadOnlyList<PinnedBed> pins, ChannelChain chain)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(pins);
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentOutOfRangeException.ThrowIfNegative(slope.Numerator, nameof(slope));
        if (!_types.Contains(typeId))
        {
            throw new ArgumentException($"There is no ditch type {typeId}.", nameof(typeId));
        }

        if (chain.Fault != ChannelFault.None)
        {
            throw new ArgumentException($"A chain with a fault ({chain.Fault}) is not a ditch.", nameof(chain));
        }

        var id = _ditches.Add();
        var row = _ditches.Count - 1;
        _typeIds[row] = typeId;
        _traced[row] = new(stroke, slope, Copy(pins), DitchState.Operational);
        _chains[row] = new(chain.Faces);

        return id;
    }

    private static PinnedBed[] Copy(IReadOnlyList<PinnedBed> pins)
    {
        var copy = new PinnedBed[pins.Count];
        for (var i = 0; i < copy.Length; i++)
        {
            copy[i] = pins[i];
        }

        return copy;
    }

    private int RowOf(DitchId id) =>
        _ditches.TryGetRow(id, out var row)
            ? row
            : throw new InvalidOperationException($"There is no ditch {id.Value}.");

    private readonly record struct Traced(Stroke Stroke, Ratio Slope, PinnedBed[] Pins, DitchState State);

    private readonly record struct Chain(IReadOnlyList<ResolvedFace> Faces);
}
