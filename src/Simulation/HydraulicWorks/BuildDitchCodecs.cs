using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>The codec of <c>ditches.build</c> (ADR-0003 D11).</summary>
public static class BuildDitchCodecs
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<BuildDitchCommand>
    {
        public void Write(in BuildDitchCommand command, ICanonicalWriter writer)
        {
        }

        public BuildDitchCommand Read(ICanonicalReader reader, int version) =>
            new(new Stroke([new(default), new(new(1, 0))], [default(Primitive)]), 0, default, [], []);
    }
}
