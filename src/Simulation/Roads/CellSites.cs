using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Roads;

/// <summary>What is held about one cell.</summary>
internal interface ICellSite
{
    int Cell { get; }
}

/// <summary>At most one site per cell, found by its cell.</summary>
// CA1822 is switched off for the empty signatures only: they hold no state yet.
#pragma warning disable CA1822
internal sealed class CellSites<TSite>
    where TSite : struct, ICellSite
{
    public int Count => 0;

    public bool TryGet(int cell, out TSite site)
    {
        site = default;
        return false;
    }

    public void Set(TSite site)
    {
    }

    public void Sweep<TState>(TState state, Func<TState, TSite, TSite> next, Predicate<TSite> remains)
    {
    }

    public TSite[] InCellOrder() => [];

    public void ReplaceAll(IReadOnlyList<TSite> sites)
    {
    }
}
