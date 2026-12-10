using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The parameters of the water core that the simulation reads.</summary>
public sealed record WaterCoreParameters(int ChunkSideCells) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>How the parameters of the water core are loaded from data/.</summary>
public static class WaterCoreBinding
{
    public const string Name = "";

    public const string DataPath = "";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}
