using System;

namespace TheGrass.Simulation.Content;

/// <summary>A typed content value that can write itself in canonical form (ADR-0007, Decision 10).</summary>
public interface IContentRecord
{
    void WriteCanonical(ContentHashWriter writer);
}

/// <summary>Canonical writer of the typed content model, the input of the content hash.</summary>
public sealed class ContentHashWriter
{
    public void WriteText(string value) => throw new NotImplementedException();

    public void WriteInteger(long value) => throw new NotImplementedException();

    public void WriteDouble(double value) => throw new NotImplementedException();
}
