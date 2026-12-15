using System;
using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary>The codec of <c>roads.build</c> (ADR-0003 D11).</summary>
public static class BuildRoadCodecs
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    // Each section with its points, its primitives and how it is built, and then the fingerprint; all in the
    // order of the command.
    private sealed class Codec : ICommandCodec<BuildRoadCommand>
    {
        public void Write(in BuildRoadCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Sections.Length);
            foreach (var section in command.Sections)
            {
                WriteSection(writer, section);
            }

            writer.Write(command.Fingerprint.IsValid);
            writer.Write(unchecked((long)command.Fingerprint.Value));
        }

        public BuildRoadCommand Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var sections = ImmutableArray.CreateBuilder<BuildRoadSection>();
            for (var at = 0; at < count; at++)
            {
                sections.Add(ReadSection(reader));
            }

            var isValid = reader.ReadBoolean();
            var value = unchecked((ulong)reader.ReadInt64());

            return new(sections.ToImmutable(), isValid ? new PlanFingerprint(value) : default);
        }

        private static void WriteSection(ICanonicalWriter writer, in BuildRoadSection section)
        {
            writer.WriteCount(section.Points.Length);
            foreach (var point in section.Points)
            {
                writer.Write(point.Position.X);
                writer.Write(point.Position.Z);
                writer.Write((byte)point.Anchor.Kind);
                writer.Write(point.Anchor.EntityId);
                WriteOptional(writer, point.HeightTenthMm);
            }

            writer.WriteCount(section.Primitives.Length);
            foreach (var primitive in section.Primitives)
            {
                writer.Write(primitive.SagittaMm);
            }

            writer.Write(section.WidthMm);
            writer.Write(section.TypeId);
            writer.Write((byte)section.PlanMode);
            writer.Write((byte)section.ProfileMode);
            WriteOptional(writer, section.SlopeLimitPpm);
        }

        private static BuildRoadSection ReadSection(ICanonicalReader reader)
        {
            var pointCount = reader.ReadCount();
            var points = ImmutableArray.CreateBuilder<StrokePoint>();
            for (var at = 0; at < pointCount; at++)
            {
                var position = new Mm2(reader.ReadInt32(), reader.ReadInt32());
                points.Add(new(position, ReadAnchor(reader), ReadOptional(reader)));
            }

            var primitiveCount = reader.ReadCount();
            var primitives = ImmutableArray.CreateBuilder<Primitive>();
            for (var at = 0; at < primitiveCount; at++)
            {
                primitives.Add(new(reader.ReadInt32()));
            }

            return new(
                points.ToImmutable(), primitives.ToImmutable(), reader.ReadInt32(), reader.ReadInt32(),
                (RoadPlanMode)reader.ReadByte(), (RoadProfileMode)reader.ReadByte(), ReadOptional(reader));
        }

        private static Anchor ReadAnchor(ICanonicalReader reader)
        {
            var kind = (AnchorKind)reader.ReadByte();
            var id = reader.ReadInt64();
            try
            {
                return new(kind, id);
            }
            catch (ArgumentOutOfRangeException error)
            {
                throw new InvalidDataException($"No anchor is of kind {(int)kind} with id {id}.", error);
            }
        }

        private static void WriteOptional(ICanonicalWriter writer, int? value)
        {
            writer.Write(value.HasValue);
            writer.Write(value.GetValueOrDefault());
        }

        private static int? ReadOptional(ICanonicalReader reader)
        {
            var hasValue = reader.ReadBoolean();
            var value = reader.ReadInt32();

            return hasValue ? value : null;
        }
    }
}

/// <summary>The codec of <c>roads.cancel</c> (ADR-0003 D11).</summary>
public static class CancelRoadCodecs
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<CancelRoadCommand>
    {
        public void Write(in CancelRoadCommand command, ICanonicalWriter writer) => writer.Write(command.Road.Value);

        public CancelRoadCommand Read(ICanonicalReader reader, int version)
        {
            var road = reader.ReadInt64();
            return road > 0 ? new(new RoadId(road)) : throw new InvalidDataException($"Road {road}.");
        }
    }
}
