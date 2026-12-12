using System.IO;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>A copy of a data folder that a test may break.</summary>
internal static class DataCopy
{
    internal static void Of(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }
}
