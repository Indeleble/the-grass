using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The form of the valley and the column of strata (rule 6; CA-06a to CA-06e).</summary>
public sealed class StrataAssignmentTests
{
    private const string Seed = "valle-1";

    // "espesor_capa_m" of terraforming, which data/ does not hold yet.
    private const double LayerM = 1;

    private const int LayerUnits = 10_000;

    private static readonly IContentTable<Substrate> Catalogue =
        (IContentTable<Substrate>)DataFolderTests.LoadBaseGame().Tables["substrates"];

    private static readonly string[] Ids = ["clay", "gravel", "rock", "sand", "silt"];

    private static readonly Lazy<Laid> Map = new(() => Lay(Seed));

    [Fact]
    public void EveryColumn_UsesTheSubstratesOfTheProject()
    {
        var column = Map.Value.Column;

        Assert.Equal(Ids, column.SubstrateIds);
        Assert.Equal(Map.Value.Finished.After.Heights.Length, column.TopLayer.Length);
        Assert.Equal(column.TopLayer.Length, column.Bottom.Length);
        Assert.All(column.TopLayer, substrate => Assert.InRange(substrate, 0, Ids.Length - 1));
        Assert.All(column.Bottom, substrate => Assert.InRange(substrate, 0, Ids.Length - 1));
    }

    [Fact]
    public void Layer_AndBottom_FollowTheFormOfTheValley()
    {
        var map = Map.Value;
        var relief = map.Finished.After;
        var marked = Marked(relief);
        var wrong = new List<string>();
        for (var cell = 0; cell < relief.Heights.Length; cell++)
        {
            var form = relief.Forms[cell];
            if (!marked[cell] && form == ValleyForm.Floodplain)
            {
                continue;
            }

            var expected = marked[cell] ? ("rock", "rock") : Table(form);
            if (Pair(map.Column, cell) != expected)
            {
                wrong.Add($"cell {cell} ({form}): {Pair(map.Column, cell)}");
            }
        }

        Assert.Empty(wrong.Take(5));
        Assert.Contains(true, marked);
    }

    [Fact]
    public void Floodplain_IsSandBesideTheDryBedAndSiltBeyond()
    {
        var map = Map.Value;
        var relief = map.Finished.After;
        var data = map.Finished.Draft.Request.Data;
        var axis = new ValleyProjection(map.Finished.Draft.Skeleton!.Axis.Line);
        var marked = Marked(relief);
        var seen = new HashSet<string>();
        var side = relief.SideCells;

        // A sample of the floodplain: projecting every cell would take minutes.
        for (var cell = 0; cell < relief.Heights.Length; cell += 97)
        {
            if (relief.Forms[cell] != ValleyForm.Floodplain || marked[cell])
            {
                continue;
            }

            var at = new MapPoint(((cell % side) + 0.5) * 2, ((cell / side) + 0.5) * 2);
            var beyondBed = axis.Over(at, 0).Of(at).Distance - (data.Valley.DryBedWidthM / 2);
            var expected = beyondBed <= data.Valley.SandStripWidthM ? "sand" : "silt";

            Assert.Equal((expected, "gravel"), Pair(map.Column, cell));
            seen.Add(expected);
        }

        Assert.Equal(["sand", "silt"], seen.Order(StringComparer.Ordinal));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Wadi_AndMeander_GoOverTheBandsOfLowerPriority()
    {
        var skeleton = Map.Value.Finished.Draft.Skeleton!;
        var wadi = skeleton.Wadis.Streams[0].Line;
        var (segment, between) = wadi.Locate(wadi.Length / 2);
        var onWadi = new MapPoint(
            wadi[segment].X + ((wadi[segment + 1].X - wadi[segment].X) * between),
            wadi[segment].Z + ((wadi[segment + 1].Z - wadi[segment].Z) * between));
        var meander = skeleton.Meanders.Arcs[0].Line;
        var floodplain = new ProfileSample(1000, ValleyForm.Floodplain, 0);
        var dryBed = new ProfileSample(1000, ValleyForm.DryBed, 0);

        Assert.Equal(ValleyForm.Wadi, skeleton.Wadis.Carve(floodplain, onWadi, 0).Form);
        Assert.Equal(ValleyForm.AbandonedMeander, skeleton.Meanders.Carve(dryBed, meander[0], 0).Form);
    }

    [Fact]
    public void EarthCell_HasALayerOfTheSharedThicknessOverAnUnlimitedBottom()
    {
        var column = Map.Value.Column;
        var heights = Map.Value.Finished.After.Heights;
        var earth = Enumerable.Range(0, heights.Length).Where(cell => IsSoil(column, column.TopLayer[cell])).ToList();

        Assert.NotEmpty(earth);
        Assert.All(earth, cell => Assert.Equal(LayerUnits, column.Reference[cell] - column.BottomTop[cell]));
        Assert.All(earth, cell => Assert.Equal(heights[cell], column.Reference[cell]));
    }

    [Fact]
    public void RockCell_IsASingleStratumOfRock()
    {
        var column = Map.Value.Column;
        var rock = Enumerable.Range(0, column.TopLayer.Length)
            .Where(cell => !IsSoil(column, column.TopLayer[cell]))
            .ToList();

        Assert.NotEmpty(rock);
        Assert.All(rock, cell => Assert.False(IsSoil(column, column.Bottom[cell])));
        Assert.All(rock, cell => Assert.Equal(column.TopLayer[cell], column.Bottom[cell]));
        Assert.All(rock, cell => Assert.Equal(column.Reference[cell], column.BottomTop[cell]));
    }

    [Fact]
    public void Outcrop_IsRockUnderItsBase()
    {
        var map = Map.Value;

        Assert.All(
            map.Finished.Draft.Skeleton!.Outcrops.SelectMany(outcrop => outcrop.Cells),
            cell => Assert.Equal(
                (cell.Base, "rock", "rock"),
                (map.Column.Reference[cell.Cell], Pair(map.Column, cell.Cell).Top, Pair(map.Column, cell.Cell).Bottom)));
    }

    [Fact]
    public void CatalogueWithoutASubstrateOfTheTable_IsRejected()
    {
        var parameters = new StrataParameters(["gravel", "rock"], LayerM);

        Assert.Throws<ArgumentException>(() => new StrataAssignment(parameters));
    }

    private static (string, string) Table(ValleyForm form) => form switch
    {
        ValleyForm.Channel or ValleyForm.PondConnection or ValleyForm.DryBed or ValleyForm.Wadi =>
            ("gravel", "gravel"),
        ValleyForm.Terrace or ValleyForm.Scarp => ("silt", "gravel"),
        ValleyForm.AbandonedMeander or ValleyForm.Pond => ("clay", "silt"),
        ValleyForm.Hillside => ("gravel", "rock"),
        _ => ("rock", "rock"),
    };

    private static (string Top, string Bottom) Pair(ColumnBase column, int cell) =>
        (column.SubstrateIds[column.TopLayer[cell]], column.SubstrateIds[column.Bottom[cell]]);

    // Rock or soil by the type of the substrate, never by its name.
    private static bool IsSoil(ColumnBase column, byte substrate) =>
        !Catalogue.Get(Catalogue.IdOf(column.SubstrateIds[substrate])).IsRock;

    private static bool[] Marked(MapRelief relief)
    {
        var marked = new bool[relief.Heights.Length];
        foreach (var row in relief.Corrections.Where(row => row.Kind == CorrectionKind.RockMark))
        {
            marked[row.Cell] = true;
        }

        return marked;
    }

    private static Laid Lay(string seed)
    {
        var finished = FinishedMaps.Of(seed);
        var column = new StrataAssignment(new StrataParameters(Ids, LayerM)).Assign(
            finished.Draft.Request.Data, finished.Draft.Skeleton!, finished.After, CancellationToken.None);
        return new Laid(finished, column);
    }

    private sealed record Laid(FinishedMap Finished, ColumnBase Column);
}
