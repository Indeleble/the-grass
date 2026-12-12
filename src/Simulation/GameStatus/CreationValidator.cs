using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Session;

public sealed class CreationValidator(int offeredMapSizeM)
{
    public static ReasonCode BlankSeed => throw new NotImplementedException();

    public static ReasonCode MapSizeNotOffered => throw new NotImplementedException();

    public ReasonCode Validate(CreationRequest request) =>
        throw new NotImplementedException($"{offeredMapSizeM}");
}
