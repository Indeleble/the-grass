using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Session;

/// <summary>Step 3 of ADR-0029 D3: command types, emitters, queue, handlers and codecs.</summary>
internal static class SessionCommands
{
    public static void RequireCodecs(CommandTypeRegistry types, CommandCodecs codecs) =>
        throw new NotImplementedException();
}
