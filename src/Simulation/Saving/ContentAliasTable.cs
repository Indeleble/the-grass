using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Saving;

/// <summary>A content id that was renamed: what a save calls <see cref="OldTextId"/> is now <see cref="NewTextId"/>.</summary>
public sealed record ContentAlias(string Table, string OldTextId, string NewTextId);

/// <summary>The renames of content ids that a load may follow (ADR-0012 D11). The aliases are data.</summary>
public sealed class ContentAliasTable
{
    public ContentAliasTable(IEnumerable<ContentAlias> aliases) => throw new NotImplementedException();

    /// <summary>The name that <paramref name="textId"/> was renamed to, or null if it never was.</summary>
    public string? NewNameOf(string table, string textId) => throw new NotImplementedException();
}
