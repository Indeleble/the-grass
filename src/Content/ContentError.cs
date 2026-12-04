using System;

namespace TheGrass.Content;

/// <summary>One problem found in a content file.</summary>
public sealed record ContentError(string File, int? Line, string Key, string Reason)
{
    public override string ToString() => throw new NotImplementedException();
}
