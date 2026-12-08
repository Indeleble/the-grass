using System;

namespace TheGrass.Simulation.Commands;

public sealed class ModCommandScope : IDisposable
{
    public static ModCommandScope Open(CommandQueue queue, CommandTypeRegistry types, string modId) =>
        throw new NotImplementedException();

    public void Commit() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
