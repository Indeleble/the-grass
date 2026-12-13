using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.apply_segment</c> (ADR-0003 D11).</summary>
public static class ApplySegmentCodec
{
    public static void AddTo(CommandCodecs codecs, IReadOnlyList<string> substrateIds) =>
        codecs.Add(new Codec(substrateIds));

    private sealed class Codec(IReadOnlyList<string> substrateIds) : ICommandCodec<ApplySegmentCommand>
    {
        public void Write(in ApplySegmentCommand command, ICanonicalWriter writer) =>
            throw new NotImplementedException(string.Join(',', substrateIds));

        public ApplySegmentCommand Read(ICanonicalReader reader, int version) =>
            throw new NotImplementedException();
    }
}
