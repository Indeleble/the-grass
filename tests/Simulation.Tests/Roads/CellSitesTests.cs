using System.Linq;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The store the mud and the wear share (calidad-de-codigo 047, CA-H047-1).
public class CellSitesTests
{
    private readonly CellSites<Site> _sites = new();

    [Fact]
    public void Set_OnANewCell_AddsItsSite()
    {
        _sites.Set(new(7, 1));

        Assert.Equal(1, _sites.Count);
        Assert.True(_sites.TryGet(7, out var site));
        Assert.Equal(new Site(7, 1), site);
    }

    [Fact]
    public void Set_OnACellAlreadyHeld_ReplacesItsSite()
    {
        _sites.Set(new(7, 1));
        _sites.Set(new(7, 2));

        Assert.Equal(1, _sites.Count);
        Assert.True(_sites.TryGet(7, out var site));
        Assert.Equal(2, site.Value);
    }

    [Fact]
    public void TryGet_OnACellNotHeld_FindsNothing()
    {
        _sites.Set(new(7, 1));

        Assert.False(_sites.TryGet(8, out _));
    }

    [Fact]
    public void Sweep_RemovingFromTheMiddle_KeepsTheOthersFindable()
    {
        Fill(new(30, 5), new(10, 1), new(20, 5), new(40, 7));

        // Each site loses one; the one of cell 10 has nothing left.
        _sites.Sweep(1, static (lost, site) => site with { Value = site.Value - lost }, static site => site.Value > 0);
        _sites.Set(new(40, 9));

        Assert.Equal(3, _sites.Count);
        Assert.False(_sites.TryGet(10, out _));
        Assert.Equal([new Site(20, 4), new Site(30, 4), new Site(40, 9)], _sites.InCellOrder());
    }

    [Fact]
    public void InCellOrder_DoesNotDependOnTheOrderOfArrival()
    {
        Fill(new(30, 3), new(10, 1), new(20, 2));

        Assert.Equal([10, 20, 30], _sites.InCellOrder().Select(site => site.Cell));
    }

    [Fact]
    public void ReplaceAll_LeavesOnlyTheGivenSites()
    {
        Fill(new(30, 3), new(10, 1));

        _sites.ReplaceAll([new(10, 8), new(50, 5)]);

        Assert.Equal([new Site(10, 8), new Site(50, 5)], _sites.InCellOrder());
        Assert.False(_sites.TryGet(30, out _));
        Assert.True(_sites.TryGet(50, out var site));
        Assert.Equal(5, site.Value);
    }

    private void Fill(params Site[] sites)
    {
        foreach (var site in sites)
        {
            _sites.Set(site);
        }
    }

    private readonly record struct Site(int Cell, int Value) : ICellSite;
}
