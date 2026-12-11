using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using Xunit;
using static TheGrass.Simulation.Tests.Resources.ResourceFixtures;

namespace TheGrass.Simulation.Tests.Resources;

public class ResourceStateRoundTripTests
{
    private readonly ContentTable<ResourceDefinition> _catalogue = Catalogue();

    [Fact]
    public void ExportThenImport_GivesTheSameBytes_AndKeepsTheNextId()
    {
        var original = Populated(_catalogue);

        var loaded = new ResourceState(_catalogue);
        Import(loaded, Export(original), _catalogue);

        Assert.Equal(Hashed(original), Hashed(loaded));
        Assert.Equal(original.Sites.Create(SiteKind.Storage), loaded.Sites.Create(SiteKind.Storage));
    }

    [Fact]
    public void ImportThenExport_WithMoreContentThanWhenSaved_GivesTheSameBytes()
    {
        // The extra resource sorts first, so every load integer moves.
        var wider = Catalogue("ash");
        var original = Populated(_catalogue);

        var loaded = new ResourceState(wider);
        Import(loaded, Export(original), wider);

        Assert.Equal(Hashed(original), Hashed(loaded));
    }

    [Fact]
    public void WriteState_SameOperationsTwice_GivesTheSameBytes() =>
        Assert.Equal(Hashed(Populated(_catalogue)), Hashed(Populated(_catalogue)));

    [Fact]
    public void CaptureForSave_IsNotAffectedByLaterChanges()
    {
        var state = Populated(_catalogue);
        var expected = Hashed(state);

        var snapshot = state.CaptureForSave(null!);
        state.Sites.Deposit(state.Sites.Ids[0], Lot.Create(_catalogue, "stone", 1));

        var writer = new CanonicalWriter();
        snapshot.WriteState(writer);
        Assert.Equal(expected, writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void ImportState_TruncatedData_ThrowsAndChangesNothing()
    {
        var state = Populated(_catalogue);
        var expected = Hashed(state);
        var bytes = Export(state);

        Assert.Throws<InvalidDataException>(() => Import(state, bytes[..^1], _catalogue));

        Assert.Equal(expected, Hashed(state));
    }

    [Fact]
    public void ImportState_FutureVersion_Throws()
    {
        var state = new ResourceState(_catalogue);
        var reader = new CanonicalReader(Export(state));

        Assert.Throws<InvalidDataException>(
            () => state.ImportState(reader, state.StateVersion + 1, new CatalogueLoadContext(_catalogue)));
    }

    private static ResourceState Populated(IContentTable<ResourceDefinition> catalogue)
    {
        var state = new ResourceState(catalogue);
        var storage = state.Sites.Create(SiteKind.Storage);
        var pile = state.Sites.CreateOfKind(SiteKind.Pile);
        state.Sites.Create(SiteKind.Transit);

        state.Sites.Deposit(storage, Lot.Create(catalogue, "wood", 7));
        state.Sites.Deposit(
            storage,
            Lot.Create(
                catalogue,
                "earth",
                3,
                [("substrate", "silt"), ("soil", "with")],
                [("organic_pct", 4_000), ("ph", 6_500)]));
        state.Sites.Deposit(pile, Lot.Create(catalogue, "stone", 2));
        return state;
    }

    private static byte[] Hashed(ResourceState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static byte[] Export(ResourceState state)
    {
        var writer = new CanonicalWriter();
        ((TheGrass.Simulation.Saving.ISavableState)state).ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static void Import(ResourceState state, byte[] bytes, IContentTable<ResourceDefinition> catalogue)
    {
        var context = new CatalogueLoadContext(catalogue);
        state.ImportState(new CanonicalReader(bytes), state.StateVersion, context);
        state.RebuildDerived(context);
    }
}
