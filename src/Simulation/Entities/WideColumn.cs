using System;

namespace TheGrass.Simulation.Entities;

public sealed class WideColumn<T>
    where T : struct
{
    internal WideColumn()
    {
    }

    public string OwnerSystemId => throw new NotImplementedException();

    public int Width => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public Span<T> Rows => throw new NotImplementedException();

    public ReadOnlyWideColumn<T> ReadOnlyView => throw new NotImplementedException();

    public Span<T> RowAt(int row) => throw new NotImplementedException();
}

public sealed class ReadOnlyWideColumn<T>
    where T : struct
{
    internal ReadOnlyWideColumn()
    {
    }

    public string OwnerSystemId => throw new NotImplementedException();

    public int Width => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public ReadOnlySpan<T> Rows => throw new NotImplementedException();

    public ReadOnlySpan<T> RowAt(int row) => throw new NotImplementedException();
}
