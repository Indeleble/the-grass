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

    // The stroke, the type, the profile, the slope, the fixed beds and the faces. Version 1 had no profile and is not
    // read. [PREGUNTA: the recommended option is applied: no game or replay holds it, so it is not migrated.]
    private sealed class Codec : ICommandCodec<BuildDitchCommand>
    {
        public void Write(in BuildDitchCommand command, ICanonicalWriter writer)
        {
            Write(command.Traces[0], writer);
        }

        private static void Write(in DitchTraceOrder command, ICanonicalWriter writer)
        {
            StrokeState.Write(writer, BuildDitches.StrokeOf(command));
            writer.Write(command.TypeId);
            writer.Write(command.Profile.WidthCm);
            writer.Write(command.Profile.DepthUnits);
            writer.Write(command.Profile.OpensAtStart);
            writer.Write(command.Profile.OpensAtEnd);
            writer.Write(command.Slope.Numerator);
            writer.Write(command.Slope.Denominator);
            writer.WriteCount(command.Pins.Length);
            foreach (var pin in command.Pins)
            {
                writer.Write(pin.Face);
                writer.Write(pin.Bed.Units);
            }

            writer.WriteCount(command.Faces.Length);
            foreach (var face in command.Faces)
            {
                writer.Write(face.Value);
            }
        }

        public BuildDitchCommand Read(ICanonicalReader reader, int version)
        {
            if (version != BuildDitchCommand.Declaration.Version)
            {
                throw new InvalidDataException($"Version {version} does not say the width and depth of the ditch.");
            }

            try
            {
                return BuildDitches.CommandOf(BuildDitches.TraceOf(
                    StrokeState.Read(reader), reader.ReadInt32(), ReadProfile(reader),
                    new Ratio(reader.ReadInt64(), reader.ReadInt64()), ReadPins(reader), ReadFaces(reader)));
            }
            catch (Exception error) when (error is ArgumentException or OverflowException)
            {
                throw new InvalidDataException($"It is not a ditch: {error.Message}", error);
            }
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
