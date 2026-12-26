using System;
using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;

namespace TheGrass.Simulation.Roads;

/// <summary>The codecs of the commands that edit the network (ADR-0003 D11).</summary>
public static class EditRoadCodecs
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new MoveNode());
        codecs.Add(new SplitSection());
        codecs.Add(new DeleteSegment());
        codecs.Add(new DeleteSegments());
        codecs.Add(new DismantleRoad());
    }

    // The identifiers of the roads start at 1: a stream that says otherwise is corrupt.
    private static long ReadId(ICanonicalReader reader)
    {
        var id = reader.ReadInt64();

        return id > 0 ? id : throw new InvalidDataException($"No roads entity has the id {id}.");
    }

    private static void Write(ICanonicalWriter writer, Mm2 point)
    {
        writer.Write(point.X);
        writer.Write(point.Z);
    }

    private static Mm2 ReadPoint(ICanonicalReader reader) => new(reader.ReadInt32(), reader.ReadInt32());

    private sealed class MoveNode : ICommandCodec<MoveNodeCommand>
    {
        public void Write(in MoveNodeCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Node.Value);
            EditRoadCodecs.Write(writer, command.To);
            writer.Write(command.Fingerprint.IsValid);
            writer.Write(unchecked((long)command.Fingerprint.Value));
        }

        public MoveNodeCommand Read(ICanonicalReader reader, int version)
        {
            var node = new RoadNodeId(ReadId(reader));
            var to = ReadPoint(reader);
            var isValid = reader.ReadBoolean();
            var value = unchecked((ulong)reader.ReadInt64());

            return new(node, to, isValid ? new PlanFingerprint(value) : default);
        }
    }

    private sealed class SplitSection : ICommandCodec<SplitSectionCommand>
    {
        public void Write(in SplitSectionCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Section.Value);
            EditRoadCodecs.Write(writer, command.At);
        }

        public SplitSectionCommand Read(ICanonicalReader reader, int version) =>
            new(new RoadSectionId(ReadId(reader)), ReadPoint(reader));
    }

    private sealed class DeleteSegment : ICommandCodec<DeleteSegmentCommand>
    {
        public void Write(in DeleteSegmentCommand command, ICanonicalWriter writer) =>
            writer.Write(command.Section.Value);

        public DeleteSegmentCommand Read(ICanonicalReader reader, int version) => new(new RoadSectionId(ReadId(reader)));
    }

    private sealed class DeleteSegments : ICommandCodec<DeleteSegmentsCommand>
    {
        public void Write(in DeleteSegmentsCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Sections.Length);
            foreach (var section in command.Sections)
            {
                writer.Write(section.Value);
            }
        }

        public DeleteSegmentsCommand Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var sections = ImmutableArray.CreateBuilder<RoadSectionId>();
            for (var at = 0; at < count; at++)
            {
                sections.Add(new(ReadId(reader)));
            }

            return new(sections.ToImmutable());
        }
    }

    private sealed class DismantleRoad : ICommandCodec<DismantleRoadCommand>
    {
        public void Write(in DismantleRoadCommand command, ICanonicalWriter writer) => writer.Write(command.Road.Value);

        public DismantleRoadCommand Read(ICanonicalReader reader, int version) => new(new RoadId(ReadId(reader)));
    }
}
