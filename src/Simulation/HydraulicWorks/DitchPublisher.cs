using System;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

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
        var trace = GridResolve.PolylineOf(ditch.Stroke);
        var cells = new CellIndex[chain.Count + 1];
        cells[0] = ChannelResolve.StartCellOf(trace, _terrain.Shape.WidthCells);
        var widthCm = 0;
        for (var i = 0; i < faces.Length; i++)
        {
            var (face, lengthMm) = chain[i];
            var canal = CanalOf(face);
            widthCm = canal.WidthCm;
            var (owner, neighbour) = _faces.CellsOf(face);
            var ground = DitchBed.GroundOf(_terrain.Surface(owner), _terrain.Surface(neighbour));
            cells[i + 1] = cells[i] == owner ? neighbour : owner;
            faces[i] = new(lengthMm, ground.Units - canal.BedUnits);
        }

        // The width is that of the canals: the data of today may give its type another one (ADR-0012 D12).
        return new(
            id.Value, ditch.TypeId, widthCm * MillimetresPerCentimetre, trace, faces, cells);
    }

    private FaceChannelRow CanalOf(FaceIndex face) =>
        _terrain.TryGetChannel(face, out var canal)
            ? canal
            : throw new InvalidOperationException($"The face {face.Value} of a ditch has no canal.");
}
