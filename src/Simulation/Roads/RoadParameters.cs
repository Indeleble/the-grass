using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Roads;

public sealed record RoadType : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

public sealed record RoadJunctionParameters : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

public sealed record RoadMovementParameters : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}
