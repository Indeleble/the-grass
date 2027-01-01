using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// A grid with ditches saved before the intake mark. A load compares the hash of the state with the one in the file, so
// a row without the mark has to keep its bytes. WorldLoader still turns away every section of another version
// (ADR-0012 D10), so this goes straight to the grid.
public class TerrainOldSaveTests
{
    private const int Side = 16;
    private const int Cells = Side * Side;
    private const int Surface = 100_000;
    private const int DitchFace = 10;
    private const int ConduitFace = 12;

    private static readonly string[] Substrates = ["substrate.earth"];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Import_DitchesFromBeforeTheIntakeMark_KeepsTheHashTheyWereSavedWith(int version)
    {
        var grid = new TerrainGrid(Flat());
        var saved = new CanonicalWriter();
        WriteOldExport(saved, version);

        var context = new SubstrateContext();
        grid.ImportState(new CanonicalReader(saved.WrittenBytes.ToArray()), version, context);
        grid.RebuildDerived(context);

        Assert.Equal((false, false), MarksOf(grid, DitchFace));
        Assert.Equal((true, false), MarksOf(grid, ConduitFace));
        Assert.Equal(HashOf(new OldGrid(grid.SystemId)), HashOf(grid));
    }

    private static ulong HashOf(IHashableState state) => new StateHasher([state]).Compute().Total;

    private static (bool IsConduit, bool IsIntake) MarksOf(TerrainGrid grid, int face)
    {
        Assert.True(grid.TryGetChannel(new FaceIndex(face), out var row));

        return (row.IsConduit, row.IsIntake);
    }

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static InitialTerrain Flat() => new()
    {
        Shape = new GridShape(Side, Side, Side),
        SubstrateIds = Substrates,
        Surface = Filled(Surface),
        ReferenceSurface = Filled(Surface),
        TopLayerSubstrate = Filled((byte)0),
        BottomSubstrate = Filled((byte)0),
        BottomTop = Filled(97_000),
        Occupancy = Filled((byte)0),
        FillStrata = [],
    };

    // No edited chunks, and from version 2 on no versions of chunks.
    private static void WriteOldExport(CanonicalWriter writer, int version)
    {
        writer.WriteCount(0);
        WriteOldSparseLayers(writer);
        if (version > 1)
        {
            writer.WriteCount(0);
        }
    }

    // The substrates, no fills, no rises and two channels.
    private static void WriteOldSparseLayers(CanonicalWriter writer)
    {
        ContentIdList.Write(writer, Substrates);
        writer.WriteCount(0);
        writer.WriteCount(0);
        writer.WriteCount(2);
        WriteOldChannel(writer, DitchFace, isConduit: false);
        WriteOldChannel(writer, ConduitFace, isConduit: true);
    }

    // Face, width, bed, length, opening and the conduit flag.
    private static void WriteOldChannel(CanonicalWriter writer, int face, bool isConduit)
    {
        writer.Write(face);
        writer.Write(30);
        writer.Write(400);
        writer.Write(2000);
        writer.Write(1000);
        writer.Write(isConduit);
    }

    // What versions 1 and 2 put in the hash.
    private static byte[] OldState()
    {
        var writer = new CanonicalWriter();
        foreach (var elevation in Filled(Surface))
        {
            writer.Write(elevation);
        }

        WriteOldSparseLayers(writer);

        return writer.WrittenBytes.ToArray();
    }

    private sealed class OldGrid(string systemId) : IHashableState
    {
        public string SystemId => systemId;

        public void WriteState(ICanonicalWriter writer) => writer.Write(OldState().AsSpan());
    }

    private sealed class SubstrateContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("The grid does not read the header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            savedTextIds.Select(id => Array.IndexOf(Substrates, id)).ToArray();
    }
}
