using System;
using System.Collections.Immutable;
using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>The codec of <c>ditches.build</c> (ADR-0003 D11).</summary>
public static class BuildDitchCodecs
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    // The count of traces and, for each one, its stroke, type, profile, slope, fixed beds and faces. Version 1 had no
    // profile and version 2 one trace without a count: neither is read. [PREGUNTA: the recommended option is applied:
    // no game or replay holds them, so they are not migrated.]
    private sealed class Codec : ICommandCodec<BuildDitchCommand>
    {
        public void Write(in BuildDitchCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Traces.Length);
            foreach (var trace in command.Traces)
            {
                Write(trace, writer);
            }
        }

        private static void Write(in DitchTraceOrder trace, ICanonicalWriter writer)
        {
            StrokeState.Write(writer, BuildDitches.StrokeOf(trace));
            writer.Write(trace.TypeId);
            writer.Write(trace.Profile.WidthCm);
            writer.Write(trace.Profile.DepthUnits);
            writer.Write(trace.Profile.OpensAtStart);
            writer.Write(trace.Profile.OpensAtEnd);
            writer.Write(trace.Slope.Numerator);
            writer.Write(trace.Slope.Denominator);
            writer.WriteCount(trace.Pins.Length);
            foreach (var pin in trace.Pins)
            {
                writer.Write(pin.Face);
                writer.Write(pin.Bed.Units);
            }

            writer.WriteCount(trace.Faces.Length);
            foreach (var face in trace.Faces)
            {
                writer.Write(face.Value);
            }
        }

        public BuildDitchCommand Read(ICanonicalReader reader, int version)
        {
            if (version != BuildDitchCommand.Declaration.Version)
            {
                throw new InvalidDataException($"Version {version} of the order of a ditch is not read.");
            }

            try
            {
                return new BuildDitchCommand(ReadTraces(reader));
            }
            catch (Exception error) when (error is ArgumentException or OverflowException)
            {
                throw new InvalidDataException($"It is not a ditch: {error.Message}", error);
            }
        }

        private static ImmutableArray<DitchTraceOrder> ReadTraces(ICanonicalReader reader)
        {
            var count = reader.ReadCount();
            var traces = ImmutableArray.CreateBuilder<DitchTraceOrder>();
            for (var at = 0; at < count; at++)
            {
                traces.Add(BuildDitches.TraceOf(
                    StrokeState.Read(reader), reader.ReadInt32(), ReadProfile(reader),
                    new Ratio(reader.ReadInt64(), reader.ReadInt64()), ReadPins(reader), ReadFaces(reader)));
            }

            return traces.ToImmutable();
        }

        private static DitchProfile ReadProfile(ICanonicalReader reader) =>
            new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean());

        private static ImmutableArray<PinnedBed> ReadPins(ICanonicalReader reader)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var pins = ImmutableArray.CreateBuilder<PinnedBed>();
            for (var at = 0; at < count; at++)
            {
                pins.Add(new(reader.ReadInt32(), new Elevation(reader.ReadInt32())));
            }

            return pins.ToImmutable();
        }

        private static ImmutableArray<FaceIndex> ReadFaces(ICanonicalReader reader)
        {
            var count = reader.ReadCount();
            var faces = ImmutableArray.CreateBuilder<FaceIndex>();
            for (var at = 0; at < count; at++)
            {
                faces.Add(new(reader.ReadInt32()));
            }

            return faces.ToImmutable();
        }
    }
}
