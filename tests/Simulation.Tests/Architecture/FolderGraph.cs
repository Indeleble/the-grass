using System.Collections.Generic;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>The files of one folder of an assembly that use types of another.</summary>
internal sealed record FolderUse(string Assembly, string From, string To, IReadOnlyList<string> Files);

/// <summary>Which folder of an assembly uses which, and the circles they make.</summary>
internal static class FolderGraph
{
    public static string FolderOf(string path) => string.Empty;

    public static IReadOnlyList<FolderUse> Uses(string assembly, IReadOnlyList<CodeFile> sources) => [];

    public static IReadOnlyList<string> BindingErrors(string assembly, IReadOnlyList<CodeFile> sources) => [];

    public static IReadOnlyList<IReadOnlyList<string>> Cycles(IEnumerable<(string From, string To)> edges) => [];

    public static IReadOnlyList<FolderUse> Crossings(IReadOnlyList<FolderUse> uses) => [];

    public static IReadOnlyList<string> Compare(IEnumerable<string> baseline, IReadOnlyList<FolderUse> crossings) => [];
}
