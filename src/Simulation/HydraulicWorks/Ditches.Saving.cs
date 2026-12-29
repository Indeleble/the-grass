using System;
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

    public int StateVersion => 1;

    /// <summary>The table by id: stroke, type, slope, fixed beds and state. The faces are not written.</summary>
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
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var ditches = TableImport.ReadOwnedRows<DitchId>(reader);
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

    /// <summary>Resolves the faces of each ditch again and checks them against the canals of the grid.</summary>
    /// <exception cref="InvalidDataException">The grid does not hold the canal of a ditch.</exception>
    public void RebuildDerived(ILoadContext context)
    {
        var shape = _terrain.Shape;
        for (var row = 0; row < _ditches.Count; row++)
        {
            var id = _ditches.Ids[row];
            var chain = ChainOf(id, _traced[row].Stroke, shape);
            RequireCanals(id, chain, _types.Get(_typeIds[row]).WidthCm);
            _chains[row] = new(chain.Faces);
        }
    }

    private static ChannelChain ChainOf(DitchId id, Stroke stroke, GridShape shape)
    {
        try
        {
            var chain = GridResolve.ResolveChannel(stroke, shape.WidthCells, shape.HeightCells, AnyFace.Free);
            Require(chain.Fault == ChannelFault.None, id, $"has a stroke that is no ditch ({chain.Fault})");

            return chain;
        }
        catch (ArgumentException error)
        {
            // An arc may bend past what a position can hold.
            throw Corrupt(id, error.Message, error);
        }
    }

    private void RequireCanals(DitchId id, ChannelChain chain, int widthCm)
    {
        foreach (var (face, lengthMm) in chain.Faces)
        {
            Require(_terrain.TryGetChannel(face, out var canal), id, $"has no canal on face {face.Value}");
            Require(
                canal.WidthCm == widthCm && canal.LengthMm == lengthMm,
                id,
                $"has on face {face.Value} a canal of {canal.WidthCm} cm and {canal.LengthMm} mm " +
                $"instead of {widthCm} cm and {lengthMm} mm");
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
            Require(slope.Numerator >= 0 && Enum.IsDefined(state), id, "has a wrong slope or state");

            return new(stroke, slope, pins, state);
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

    // At a load the canals of each ditch are already in the grid, so no face can be in its way.
    private sealed class AnyFace : IFaceReader
    {
        public static readonly AnyFace Free = new();

        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }
}
