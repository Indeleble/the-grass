using System;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>The texture the render reads the water from (render 024): one texel per cell, x east and y south; red is
/// the level of the surface and green that level less the bed of the cell, in metres: the depth of the water, but in a
/// cell with a ditch it is negative while the water is inside the ditch.</summary>
/// <param name="Texture">A texture of the main rendering device, to wrap in a Texture2DRD. Let it go before the
/// water is released: the texture goes with it.</param>
public readonly record struct WaterSurfaceTexture(Rid Texture, int WidthCells, int HeightCells);

/// <summary>
/// Paints the state of the solver into the texture of the water surface (render 024, ADR-0010 D9): a compute pass
/// on the main device that reads the copy of the water that holds the state, the bed and the channel table, and writes
/// nothing else. It paints only when the state changed since the last time, so a pause costs nothing. On the render
/// thread only.
/// </summary>
internal sealed class GpuWaterSurface : IDisposable
{
    private const string ShaderName = "TheGrass.WaterGpu.water_surface.glsl";

    // The rg32f of water_surface.glsl. 16 bits cannot hold a level of hundreds of metres to the millimetre, and the
    // storage of R32G32 is mandatory in Vulkan and Direct3D 12.
    private const RenderingDevice.DataFormat Format = RenderingDevice.DataFormat.R32G32Sfloat;

    // Sampled by the material of the water; copied from by the harness only.
    private const RenderingDevice.TextureUsageBits Usage = RenderingDevice.TextureUsageBits.StorageBit
        | RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.CanCopyFromBit;

    // The local size of water_surface.glsl on each side.
    private const uint ThreadsPerSide = 8;

    // The bindings of the water and the bed in GpuWaterBuffers.StateBindings.
    private const int WaterBinding = 0;
    private const int BedBinding = 6;

    // Those of the headers and the records in GpuWaterChannels.Bindings.
    private const int HeadersBinding = 0;
    private const int TableBinding = 1;

    private readonly RenderingDevice _device;
    private readonly GpuWaterBuffers _buffers;
    private readonly GpuWaterChannels _channels;
    private readonly GridShape _shape;
    private readonly Rid _shader;
    private readonly Rid _pipeline;
    private readonly Rid _texture;
    private readonly Rid[] _sets = new Rid[2];
    private int _channelGeneration;
    private readonly byte[] _grid;
    private bool _changed = true;

    /// <exception cref="InvalidOperationException">The shader does not compile, or the texture cannot be created.
    /// </exception>
    public GpuWaterSurface(
        RenderingDevice device, GpuWaterBuffers buffers, GpuWaterChannels channels, GridShape shape)
    {
        _device = device;
        _buffers = buffers;
        _channels = channels;
        _shape = shape;
        _shader = GpuCompute.CompileShader(device, ShaderName);
        _pipeline = device.ComputePipelineCreate(_shader);
        _texture = device.TextureCreate(TextureFormat(shape), new RDTextureView());
        if (!_texture.IsValid)
        {
            device.FreeRid(_shader);
            throw new InvalidOperationException("The rendering device could not create the surface of the water.");
        }

        BindSets();
        _grid = GridConstant(shape);
    }

    public WaterSurfaceTexture Texture => new(_texture, _shape.WidthCells, _shape.HeightCells);

    /// <summary>For the harness: the dispatches made so far.</summary>
    public int Dispatches { get; private set; }

    /// <summary>Whether the device can store and sample the format of the surface.</summary>
    public static bool IsSupported(RenderingDevice device) => device.TextureIsFormatSupportedForUsage(Format, Usage);

    /// <summary>The state changed: the next refresh paints it.</summary>
    public void MarkChanged() => _changed = true;

    /// <summary>Paints the state if it changed since the last refresh; no read comes back to the processor.</summary>
    /// <returns>Whether it painted.</returns>
    public bool Refresh()
    {
        if (!_changed)
        {
            return false;
        }

        Dispatch();
        _changed = false;
        Dispatches++;

        return true;
    }

    // Freeing the texture frees its sets; freeing the shader frees its pipeline.
    public void Dispose()
    {
        _device.FreeRid(_texture);
        _device.FreeRid(_shader);
    }

    private static RDTextureFormat TextureFormat(GridShape shape) => new()
    {
        Format = Format,
        TextureType = RenderingDevice.TextureType.Type2D,
        Width = (uint)shape.WidthCells,
        Height = (uint)shape.HeightCells,
        UsageBits = Usage,
    };

    // The channel buffers are others when they grow. The sets of those freed went with them: nothing to free here.
    private void BindSets()
    {
        for (var copy = 0; copy < _sets.Length; copy++)
        {
            _sets[copy] = Set(copy);
        }

        _channelGeneration = _channels.Generation;
    }

    private Rid Set(int copy)
    {
        var state = _buffers.StateBindings(copy);
        var channels = _channels.Bindings(copy);
        var uniforms = new Godot.Collections.Array<RDUniform>
        {
            Uniform(RenderingDevice.UniformType.StorageBuffer, 0, state[WaterBinding]),
            Uniform(RenderingDevice.UniformType.StorageBuffer, 1, state[BedBinding]),
            Uniform(RenderingDevice.UniformType.Image, 2, _texture),
            Uniform(RenderingDevice.UniformType.StorageBuffer, 3, channels[HeadersBinding]),
            Uniform(RenderingDevice.UniformType.StorageBuffer, 4, channels[TableBinding]),
        };

        return _device.UniformSetCreate(uniforms, _shader, 0);
    }

    private static RDUniform Uniform(RenderingDevice.UniformType type, int binding, Rid id)
    {
        var uniform = new RDUniform { UniformType = type, Binding = binding };
        uniform.AddId(id);

        return uniform;
    }

    private static byte[] GridConstant(GridShape shape)
    {
        uint[] words =
        [
            (uint)shape.WidthCells, (uint)shape.HeightCells,
            (uint)Math.Round(1 / WaterKernelCoefficients.UnitDepthMetres),
            (uint)WaterKernelCoefficients.UnitsPerElevationUnit, GpuCompute.CellSideCm, (uint)shape.ChunkSideCells,
            (uint)shape.ChunksX, 0u,
        ];
        var bytes = new byte[Buffer.ByteLength(words)];
        Buffer.BlockCopy(words, 0, bytes, 0, bytes.Length);

        return bytes;
    }

    private void Dispatch()
    {
        if (_channelGeneration != _channels.Generation)
        {
            BindSets();
        }

        var list = _device.ComputeListBegin();
        _device.ComputeListBindComputePipeline(list, _pipeline);
        _device.ComputeListBindUniformSet(list, _sets[_buffers.Current], 0);
        _device.ComputeListSetPushConstant(list, _grid, (uint)_grid.Length);
        _device.ComputeListDispatch(list, Groups(_shape.WidthCells), Groups(_shape.HeightCells), 1);
        _device.ComputeListEnd();
    }

    private static uint Groups(int cells) => ((uint)cells + ThreadsPerSide - 1) / ThreadsPerSide;
}
