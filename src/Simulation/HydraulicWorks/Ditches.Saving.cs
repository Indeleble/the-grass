using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>The canonical export of the ditches and the way back from it (ADR-0012 D1).</summary>
public sealed partial class Ditches : ISavableState
{
    private const string TypeTable = "ditch_types";

    public string SystemId => "ditches";

    // Version 2 adds the width, the depth and the mouths of each ditch.
    public int StateVersion => 2;

    /// <summary>
    /// The table by id: stroke, type, slope, fixed beds, state and profile. The faces are not written.
    /// </summary>
    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteOwnedRows(writer, _ditches);
        ContentRefColumn.Write(writer, _typeIds.Rows, _types);
        for (var row = 0; row < _ditches.Count; row++)
        {
            Write(writer, _traced[row]);
        }
    }

    private static void Write(ICanonicalWriter writer, in Traced ditch)
    {
        StrokeState.Write(writer, ditch.Stroke);
        writer.Write(ditch.Slope.Numerator);
        writer.Write(ditch.Slope.Denominator);
        writer.WriteCount(ditch.Pins.Length);
        foreach (var pin in ditch.Pins)
        {
            writer.Write(pin.Face);
            writer.Write(pin.Bed.Units);
        }

        writer.Write((byte)ditch.State);
        writer.Write(ditch.Profile.WidthCm);
        writer.Write(ditch.Profile.DepthUnits);
        writer.Write(ditch.Profile.OpensAtStart);
        writer.Write(ditch.Profile.OpensAtEnd);
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var ditches = TableImport.ReadOwnedRows<DitchId>(reader);
        ThrowIfWithoutProfiles(savedStateVersion, ditches.Ids.Length);
        var typeIds = ContentRefColumn.Read(reader, ditches.Ids.Length, TypeTable, context);
        var rows = new Traced[ditches.Ids.Length];
        for (var row = 0; row < rows.Length; row++)
        {
            Require(typeIds[row] != ContentRefColumn.None, ditches.Ids[row], "names no ditch type of this game");
            rows[row] = ReadDitch(reader, ditches.Ids[row]);
        }

        // Last, so that a load that fails changes nothing.
        TableImport.Restore(_ditches, ditches);
        for (var row = 0; row < rows.Length; row++)
        {
            _typeIds[row] = typeIds[row];
            _traced[row] = rows[row];
        }
    }

    // [PREGUNTA: the recommended option is applied: no game holds ditches of version 1, so none is migrated.]
    // An empty section of that version is laid out as one of today.
    private static void ThrowIfWithoutProfiles(int savedStateVersion, int ditchCount)
    {
        if (savedStateVersion == 1 && ditchCount > 0)
        {
            throw new InvalidDataException(
                "The ditches cannot be loaded: this game cannot read ditches of state version 1, " +
                "which do not say their width, depth or mouths.");
        }
    }

    /// <summary>
    /// Resolves the faces of each ditch again and checks them against the canals of the grid. Every canal has to be of
    /// a ditch: the grid on its own admits any, but in a game nothing else digs one.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// The grid does not hold the canal of a ditch, holds one of no ditch, two ditches share a face, or a ditch has no
    /// faces or a fixed bed out of them.
    /// </exception>
    public void RebuildDerived(ILoadContext context)
    {
        var shape = _terrain.Shape;
        var taken = new TakenFaces();
        for (var row = 0; row < _ditches.Count; row++)
        {
            var id = _ditches.Ids[row];
            var chain = ChainOf(id, _traced[row].Stroke, shape, taken);
            Require(FitIn(_traced[row].Pins, chain), id, "has a fixed bed beyond its last face");
            RequireCanals(id, chain, _traced[row].Profile);
            taken.Take(chain);
            _chains[row] = new(chain.Faces);
        }

        RequireNoOtherCanal(shape, taken);
    }

    private void RequireNoOtherCanal(GridShape shape, IFaceReader taken)
    {
        for (var chunk = 0; chunk < shape.ChunkCount; chunk++)
        {
            foreach (var canal in _terrain.Channels(new TerrainChunk(chunk)))
            {
                if (taken.UseOf(canal.Face) == FaceUse.Free)
                {
                    throw new InvalidDataException(
                        $"The ditches cannot be loaded: the canal on face {canal.Face.Value} is of no ditch.");
                }
            }
        }
    }

    private static ChannelChain ChainOf(DitchId id, Stroke stroke, GridShape shape, IFaceReader taken)
    {
        try
        {
            var chain = ChannelResolve.ResolveChannel(stroke, shape.WidthCells, shape.HeightCells, taken);
            var where = chain.FaultFace is { } face ? $" on face {face.Value}" : string.Empty;
            Require(chain.Fault == ChannelFault.None, id, $"has a stroke that is no ditch ({chain.Fault}{where})");
            Require(chain.Faces.Count > 0, id, "has a stroke that crosses no face");

            return chain;
        }
        catch (ArgumentException error)
        {
            // An arc may bend past what a position can hold.
            throw Corrupt(id, error.Message, error);
        }
    }

    // The width is that of the ditch, not of the type: today's data rule what is dug from now on (ADR-0012 D12).
    private void RequireCanals(DitchId id, ChannelChain chain, DitchProfile profile)
    {
        for (var place = 0; place < chain.Faces.Count; place++)
        {
            var (face, lengthMm) = chain.Faces[place];
            Require(_terrain.TryGetChannel(face, out var canal), id, $"has no canal on face {face.Value}");
            Require(
                canal.WidthCm == profile.WidthCm && canal.LengthMm == lengthMm,
                id,
                $"has on face {face.Value} a canal of {canal.WidthCm} cm and {canal.LengthMm} mm " +
                $"instead of {profile.WidthCm} cm and {lengthMm} mm");
            Require(
                canal.IsIntake == profile.IsMouth(place, chain.Faces.Count),
                id,
                $"has on face {face.Value} a canal that is marked as a mouth and is none, or the other way round");
        }
    }

    private static Traced ReadDitch(ICanonicalReader reader, DitchId id)
    {
        try
        {
            var stroke = StrokeState.Read(reader);
            var slope = new Ratio(reader.ReadInt64(), reader.ReadInt64());
            var pins = new PinnedBed[reader.ReadCount()];
            for (var i = 0; i < pins.Length; i++)
            {
                pins[i] = new(reader.ReadInt32(), new Elevation(reader.ReadInt32()));
            }

            var state = (DitchState)reader.ReadByte();
            var profile = new DitchProfile(
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean());
            Require(AreInOrder(pins), id, "has fixed beds out of order");
            Require(slope.Numerator >= 0 && Enum.IsDefined(state), id, "has a wrong slope or state");
            Require(IsDiggable(profile), id, "has a width or a depth that is not positive");

            return new(stroke, slope, pins, state, profile);
        }
        catch (Exception error) when (error is ArgumentException or OverflowException)
        {
            throw Corrupt(id, error.Message, error);
        }
    }

    private static void Require(bool condition, DitchId id, string problem)
    {
        if (!condition)
        {
            throw Corrupt(id, problem);
        }
    }

    private static InvalidDataException Corrupt(DitchId id, string problem, Exception? inner = null) =>
        new($"The ditches cannot be loaded: ditch {id.Value} {problem}.", inner);

    // At a load the grid already holds every canal, so only the ditches rebuilt before can be in the way.
    private sealed class TakenFaces : IFaceReader
    {
        // Only asked for a face, never walked: its order cannot reach the state.
        private readonly HashSet<FaceIndex> _faces = [];

        public FaceUse UseOf(FaceIndex face) => _faces.Contains(face) ? FaceUse.Channel : FaceUse.Free;

        public void Take(ChannelChain chain)
        {
            foreach (var (face, _) in chain.Faces)
            {
                _faces.Add(face);
            }
        }
    }
}
