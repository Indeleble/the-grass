using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>One face of the chain of a published ditch.</summary>
/// <param name="LengthMm">Its share of the length of the trace.</param>
/// <param name="BedElevationUnits">The elevation of its bed, in units of <see cref="ModApi.Numerics.Elevation"/>.</param>
public readonly record struct PublishedDitchFace(FaceIndex Face, int LengthMm, int BedElevationUnits);

/// <summary>A ditch as published.</summary>
/// <param name="TypeId">The load integer of its type.</param>
/// <param name="WidthMm">The width it was dug with.</param>
/// <param name="Trace">The polyline its faces were resolved from.</param>
/// <param name="Faces">From the start of the trace.</param>
public sealed record PublishedDitch(
    long Id, int TypeId, int WidthMm, IReadOnlyList<Mm2> Trace, IReadOnlyList<PublishedDitchFace> Faces);

/// <summary>The ditches of one step, shared by reference, in ascending id order.</summary>
public sealed class PublishedDitches : SharedSnapshot
{
    public PublishedDitches(IReadOnlyList<PublishedDitch> ditches) => Ditches = ditches;

    public IReadOnlyList<PublishedDitch> Ditches { get; }
}

/// <summary>
/// Publishes the ditches as an immutable object, rebuilt only when there are others: a ditch never changes and its
/// id is never given again, so the ids tell.
/// </summary>
public sealed class DitchPublisher : IStatePublisher
{
    private const int MillimetresPerCentimetre = 10;

    private readonly IDitchReader _ditches;
    private readonly ITerrainReader _terrain;
    private readonly FaceChannels _faces;
    private PublishedDitches? _current;
    private DitchId[] _published = [];

    public DitchPublisher(IDitchReader ditches, ITerrainReader terrain)
    {
        ArgumentNullException.ThrowIfNull(ditches);
        ArgumentNullException.ThrowIfNull(terrain);
        (_ditches, _terrain) = (ditches, terrain);
        _faces = new FaceChannels(terrain.Shape);
    }

    public string PublisherId => "ditches.traces";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (_current is null || !_ditches.Ids.SequenceEqual(_published))
        {
            _current?.Retire();
            _published = _ditches.Ids.ToArray();
            _current = new PublishedDitches(Array.ConvertAll(_published, RowOf));
        }

        writer.Share(_current);
    }

    private PublishedDitch RowOf(DitchId id)
    {
        var ditch = _ditches.DitchOf(id);
        var chain = _ditches.FacesOf(id);
        var faces = new PublishedDitchFace[chain.Count];
        var widthCm = 0;
        for (var i = 0; i < faces.Length; i++)
        {
            var (face, lengthMm) = chain[i];
            var canal = CanalOf(face);
            widthCm = canal.WidthCm;
            var (owner, neighbour) = _faces.CellsOf(face);
            var ground = DitchBed.GroundOf(_terrain.Surface(owner), _terrain.Surface(neighbour));
            faces[i] = new(face, lengthMm, ground.Units - canal.BedUnits);
        }

        // The width is that of the canals: the data of today may give its type another one (ADR-0012 D12).
        return new(
            id.Value, ditch.TypeId, widthCm * MillimetresPerCentimetre,
            GridResolve.PolylineOf(ditch.Stroke), faces);
    }

    private FaceChannelRow CanalOf(FaceIndex face) =>
        _terrain.TryGetChannel(face, out var canal)
            ? canal
            : throw new InvalidOperationException($"The face {face.Value} of a ditch has no canal.");
}
