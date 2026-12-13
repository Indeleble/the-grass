using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.apply_segment</c> (ADR-0003 D11).</summary>
public static class ApplySegmentCodec
{
    public static void AddTo(CommandCodecs codecs, IReadOnlyList<string> substrateIds) =>
        codecs.Add(new Codec(substrateIds));

    // The substrate goes by its text id, never by its load-time number (ADR-0008 D3).
    private sealed class Codec(IReadOnlyList<string> substrateIds) : ICommandCodec<ApplySegmentCommand>
    {
        public void Write(in ApplySegmentCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Segment.Value);
            writer.Write(substrateIds[command.Substrate]);
            writer.Write(command.HasSoil);
        }

        public ApplySegmentCommand Read(ICanonicalReader reader, int version)
        {
            var segment = reader.ReadInt64();
            if (segment <= 0)
            {
                throw new InvalidDataException($"Segment {segment} does not exist.");
            }

            var substrate = reader.ReadString();
            var number = Enumerable.Range(0, substrateIds.Count)
                .Where(at => substrateIds[at] == substrate)
                .Select(at => (byte?)at)
                .FirstOrDefault()
                ?? throw new InvalidDataException($"Substrate '{substrate}' is not known.");

            return new ApplySegmentCommand(new SegmentId(segment), number, reader.ReadBoolean());
        }
    }
}
