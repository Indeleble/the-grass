using System;

namespace TheGrass.Simulation.Entities;

public sealed class KeyedTable : RowTable
{
    public ReadOnlySpan<int> Keys => throw new NotImplementedException();

    public int Insert(int key) => throw new NotImplementedException();

    public int KeyAt(int row) => throw new NotImplementedException();

    public bool TryGetRow(int key, out int row) => throw new NotImplementedException();

    internal void Attach(IInsertableColumn column) => throw new NotImplementedException();

    private protected override void RemoveKeys(ReadOnlySpan<bool> removed) =>
        throw new NotImplementedException();
}
