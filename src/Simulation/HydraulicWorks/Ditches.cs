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
        var (stroke, slope, pins, state, profile) = _traced[row];

        return new(id, stroke, _typeIds[row], slope, pins, state, profile);
    }

    public IReadOnlyList<ResolvedFace> FacesOf(DitchId id) => _chains[RowOf(id)].Faces;

    /// <summary>
    /// Registers a ditch that is already dug, operational at once. For the handler of its command alone, which
    /// digs the faces and validates the order.
    /// </summary>
    /// <param name="stroke">What was drawn.</param>
    /// <param name="typeId">The load integer of its type.</param>
    /// <param name="profile">Its width and depth, both positive, and its mouths.</param>
    /// <param name="slope">Fall of the bed per metre of ditch; never negative.</param>
    /// <param name="pins">Fixed beds, in the order of the chain and one per face at most; none in the MVP.</param>
    /// <param name="chain">The faces the stroke resolves to; at least one and without a fault.</param>
    /// <exception cref="ArgumentException">
    /// No such type, a width or depth that is not positive, a negative slope, a chain with a fault or without faces,
    /// or fixed beds out of it or of order.
    /// </exception>
    internal DitchId Add(
        Stroke stroke, int typeId, DitchProfile profile, Ratio slope, IReadOnlyList<PinnedBed> pins,
        ChannelChain chain)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(pins);
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentOutOfRangeException.ThrowIfNegative(slope.Numerator, nameof(slope));
        if (!_types.Contains(typeId))
        {
            throw new ArgumentException($"There is no ditch type {typeId}.", nameof(typeId));
        }

        if (!IsDiggable(profile))
        {
            throw new ArgumentException($"A ditch has a width and a depth: {profile}.", nameof(profile));
        }

        if (chain.Fault != ChannelFault.None)
        {
            throw new ArgumentException($"A chain with a fault ({chain.Fault}) is not a ditch.", nameof(chain));
        }

        if (chain.Faces.Count == 0)
        {
            throw new ArgumentException("A stroke that crosses no face is not a ditch.", nameof(chain));
        }

        var ownPins = Copy(pins);
        if (!AreInOrder(ownPins) || !FitIn(ownPins, chain))
        {
            throw new ArgumentException("The fixed beds are out of the chain or of its order.", nameof(pins));
        }

        var id = _ditches.Add();
        var row = _ditches.Count - 1;
        _typeIds[row] = typeId;
        _traced[row] = new(stroke, slope, ownPins, DitchState.Operational, profile);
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

    // Not against the ranges of the type: a mod may change them, and what was dug stays.
    private static bool IsDiggable(DitchProfile profile) => profile.WidthCm > 0 && profile.DepthUnits > 0;

    // One order alone, so that the same ditch always has the same hash.
    private static bool AreInOrder(PinnedBed[] pins)
    {
        var previous = -1;
        foreach (var pin in pins)
        {
            if (pin.Face <= previous)
            {
                return false;
            }

            previous = pin.Face;
        }

        return true;
    }

    /// <param name="pins">Already in order.</param>
    private static bool FitIn(PinnedBed[] pins, ChannelChain chain) =>
        pins.Length == 0 || pins[^1].Face < chain.Faces.Count;

    private int RowOf(DitchId id) =>
        _ditches.TryGetRow(id, out var row)
            ? row
            : throw new InvalidOperationException($"There is no ditch {id.Value}.");

    private readonly record struct Traced(
        Stroke Stroke, Ratio Slope, PinnedBed[] Pins, DitchState State, DitchProfile Profile);

    private readonly record struct Chain(IReadOnlyList<ResolvedFace> Faces);
}
