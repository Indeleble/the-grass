using System;

namespace TheGrass.WaterGpu;

/// <summary>
/// Runs work on the render thread of Godot and waits for it (ADR-0001, salvedad M1; hydrology 029e): the only way
/// the GPU water touches the RenderingDevice from another thread.
/// </summary>
public sealed class GpuRenderThread
{
    /// <summary>For the harness only: called on the thread that runs each work, before it.</summary>
    internal Action? Observer { get; set; }

    public T Run<T>(Func<T> work) => throw new NotImplementedException();

    public void Run(Action work) => throw new NotImplementedException();

    public void Close() => throw new NotImplementedException();
}
