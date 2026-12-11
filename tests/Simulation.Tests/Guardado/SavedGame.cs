using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Tests.Guardado;

/// <summary>The file of a save of a <see cref="FakeWorld"/>, whole, as a host would write it.</summary>
internal static class SavedGame
{
    public static SaveFileContent Content(FakeWorld world)
    {
        var state = world.Save();
        return SaveFiles.Content() with
        {
            Header = SaveFiles.Content().Header with { Step = state.Step },
            StateSections = state.Sections,
            Hash = world.World.ComputeHash(),
        };
    }

    public static byte[] Of(FakeWorld world) => SaveFiles.Written(Content(world));

    /// <summary>A save of the same state whose section of <paramref name="systemId"/> is changed.</summary>
    public static byte[] WithSection(FakeWorld world, string systemId, Func<byte[], byte[]> change)
    {
        var content = Content(world);
        return SaveFiles.Written(content with
        {
            StateSections = content.StateSections
                .Select(section => section.SystemId == systemId
                    ? section with { State = change(section.State.ToArray()) }
                    : section)
                .ToList(),
        });
    }

    public static MemoryStream Stream(byte[] bytes) => new(bytes);
}
