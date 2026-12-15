using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The valley in the terrain grid (generation rule 9; ADR-0008 D3 and D10).</summary>
public sealed class TerrainHandOffTests
{
    internal static readonly Lazy<ValleyContent> Valley = new(Generate);

    private static readonly Lazy<TerrainGrid> Grid = new(() => new TerrainGrid(TerrainHandOff.Of(Valley.Value)));

    [Trait("Category", "Slow")]
    [Fact]
    public void Grid_HoldsTheHeightsAndColumnsOfTheValley()
    {
        var (valley, grid) = (Valley.Value, Grid.Value);
        var wrong = new List<int>();

        Assert.Equal(valley.Column.SubstrateIds, grid.SubstrateIds);
        Assert.Equal(valley.Relief.Heights.Length, grid.Shape.CellCount);
        for (var cell = 0; cell < valley.Relief.Heights.Length; cell++)
        {
            var column = grid.Column(new CellIndex(cell));
            var layer = valley.Column.Reference[cell] - valley.Column.BottomTop[cell];
            if (grid.Surface(new CellIndex(cell)).Units != valley.Relief.Heights[cell]
                || column.TopLayerSubstrate != valley.Column.TopLayer[cell]
                || column.BottomSubstrate != valley.Column.Bottom[cell]
                || column.TopLayerThickness != layer
                || column.BottomTop.Units != valley.Column.BottomTop[cell])
            {
                wrong.Add(cell);
            }
        }

        Assert.Empty(wrong.Take(5));
    }

    [Fact]
    public void Outcrops_AreStrataOfThePileRestingOnTheirBase()
    {
        var (valley, grid) = (Valley.Value, Grid.Value);
        var cells = valley.Skeleton.Outcrops.SelectMany(outcrop => outcrop.Cells).ToList();
        var rock = valley.Column.SubstrateIds.ToList().IndexOf("rock");

        Assert.NotEmpty(cells);
        Assert.All(cells, outcrop =>
        {
            var column = grid.Column(new CellIndex(outcrop.Cell));
            Assert.Equal(1, column.FillCount);
            var stratum = column.FillFromTop(0);
            Assert.Equal(rock, stratum.Substrate);
            Assert.False(stratum.HasSoil);
            Assert.Equal(valley.Relief.Heights[outcrop.Cell] - outcrop.Base, stratum.Thickness);
        });
        Assert.Equal(
            cells.Count,
            Enumerable.Range(0, grid.Shape.CellCount).Count(cell => grid.Column(new CellIndex(cell)).FillCount > 0));
    }

    [Fact]
    public void HandOff_CarriesTheOutcropsInTheOrderOfGeneration()
    {
        var (valley, handOff) = (Valley.Value, TerrainHandOff.Of(Valley.Value));
        var made = valley.Skeleton.Outcrops;

        Assert.NotEmpty(made);
        Assert.Equal(made.Count, handOff.Outcrops.Count);
        Assert.Equal(handOff.Outcrops.Count, handOff.Outcrops.Select(o => o.Id).Distinct().Count());
        for (var i = 0; i < made.Count; i++)
        {
            Assert.Equal(made[i].Volume, handOff.Outcrops[i].InitialVolume);
            Assert.Equal(
                made[i].Cells.Select(c => (c.Cell, c.Base)),
                handOff.Outcrops[i].Cells.Select(c => (c.Cell.Value, c.Base)));
        }
    }

    [Fact]
    public void HandOff_CarriesTheStaticWaterMap()
    {
        var (valley, handOff) = (Valley.Value, TerrainHandOff.Of(Valley.Value));
        var (made, water) = (valley.Water, handOff.StaticWater);

        Assert.NotEmpty(made.Channel);
        Assert.Equal(made.Channel, water.Channel.Select(c => c.Value));
        Assert.Equal(made.Wadis, water.Wadis.Select(c => c.Value));
        Assert.Equal(made.Meanders, water.Meanders.Select(c => c.Value));
        Assert.Equal(made.Pond, water.Pond.Select(c => c.Value));
        Assert.Equal(made.Entries, water.Entries.Select(c => c.Value));
        Assert.Equal(made.Exits, water.Exits.Select(c => c.Value));
    }

    [Fact]
    public void HandOff_MadeTwiceFromTheSameValley_GivesTheSameData()
    {
        var first = TerrainHandOff.Of(Valley.Value);
        var second = TerrainHandOff.Of(Generate());

        Assert.Equal(first.Outcrops, second.Outcrops, new OutcropComparer());
        Assert.Equal(first.StaticWater.Channel, second.StaticWater.Channel);
        Assert.Equal(first.StaticWater.Wadis, second.StaticWater.Wadis);
        Assert.Equal(first.StaticWater.Meanders, second.StaticWater.Meanders);
        Assert.Equal(first.StaticWater.Pond, second.StaticWater.Pond);
        Assert.Equal(first.StaticWater.Entries, second.StaticWater.Entries);
        Assert.Equal(first.StaticWater.Exits, second.StaticWater.Exits);
    }

    private sealed class OutcropComparer : IEqualityComparer<InitialOutcrop>
    {
        public bool Equals(InitialOutcrop? x, InitialOutcrop? y) =>
            x!.Id == y!.Id && x.InitialVolume == y.InitialVolume && x.Cells.SequenceEqual(y.Cells);

        public int GetHashCode(InitialOutcrop obj) => obj.Id.GetHashCode(StringComparison.Ordinal);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void SavedAndLoadedOverTheValleyMadeAgain_HasTheSameHash()
    {
        var grid = Grid.Value;
        var saved = new CanonicalWriter();
        grid.ExportState(saved);

        var loaded = new TerrainGrid(TerrainHandOff.Of(Generate()));
        var context = new SaveContext(loaded.SubstrateIds);
        loaded.ImportState(new CanonicalReader(saved.WrittenBytes.ToArray()), grid.StateVersion, context);
        loaded.RebuildDerived(context);

        Assert.Equal(new StateHasher([grid]).Compute().Total, new StateHasher([loaded]).Compute().Total);
    }

    private sealed class SaveContext(IReadOnlyList<string> substrates) : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("The grid does not read the header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            [.. savedTextIds.Select(id => substrates.ToList().IndexOf(id))];
    }

    private static ValleyContent Generate()
    {
        var data = MapTestData.Base;
        var generator = MapGenerator.Create(
            RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds),
            MapTestData.BankFlatWidthM,
            new StrataParameters(["clay", "gravel", "rock", "sand", "silt"], 1),
            StarterVegetationTests.LoadCatalogue());
        return generator.Generate(
            new MapGenerationRequest("valle-1", data.River.MapSizeM, data), null, CancellationToken.None).Content!;
    }
}
