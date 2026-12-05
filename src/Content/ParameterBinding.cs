using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One file of loose parameters: its keys are at the root, without a list of entries.</summary>
public sealed class ParameterBinding
{
    public static ParameterBinding Of<T>(
        string name, string dataPath, SchemaMigrations migrations, Func<SourceEntry, ICollection<ContentError>, T> build)
        where T : IContentRecord =>
        throw new NotImplementedException();
}
