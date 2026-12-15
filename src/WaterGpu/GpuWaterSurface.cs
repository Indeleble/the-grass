using System;
using Godot;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>The texture the render reads the water from (render 024): one texel per cell, x east and y south.
/// </summary>
/// <param name="Texture">A texture of the main rendering device, to wrap in a Texture2DRD. Let it go before the
/// water is released: the texture goes with it.</param>
public readonly record struct WaterSurfaceTexture(Rid Texture, int WidthCells, int HeightCells);

/// <summary>Paints the state of the solver into the texture of the water surface.</summary>
internal sealed class GpuWaterSurface : IDisposable
{
    public GpuWaterSurface(RenderingDevice device, GpuWaterBuffers buffers, GridShape shape) =>
        throw new NotImplementedException();

    public WaterSurfaceTexture Texture => throw new NotImplementedException();

    /// <summary>For the harness: the dispatches made so far.</summary>
    public int Dispatches => throw new NotImplementedException();

    public static bool IsSupported(RenderingDevice device) => throw new NotImplementedException();

    public void MarkChanged() => throw new NotImplementedException();

    public bool Refresh() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
