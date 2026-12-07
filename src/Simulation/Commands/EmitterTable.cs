using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Commands;

public sealed class EmitterTable
{
    public EmitterTable(IEnumerable<string> systemIds, IEnumerable<string> modIds) =>
        throw new NotImplementedException();

    public EmitterId OfSystem(string textId) => throw new NotImplementedException();

    public EmitterId OfMod(string textId) => throw new NotImplementedException();
}
