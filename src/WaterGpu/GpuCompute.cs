using System;
using System.IO;
using Godot;
using TheGrass.Simulation.Geometry;

namespace TheGrass.WaterGpu;

/// <summary>What every compute shader of the water does on the device: compile, bind and dispatch.</summary>
internal static class GpuCompute
{
    // The local_size_x of every shader of the water.
    public const uint ThreadsPerGroup = 64;

    // The side of a cell for water_ditch.glsl, one for every shader that includes it. A unit conversion, not a design
    // value.
    public const int CellSideCm = GridResolve.CellSizeMm / 10;

    // The one text that shaders share: the driver compiles from source and knows no #include.
    private const string DitchInclude = "#include \"water_ditch.glsl\"";
    private const string DitchName = "TheGrass.WaterGpu.water_ditch.glsl";

    /// <summary>Compiles a shader embedded in the assembly (the adapter has no res:// path).</summary>
    /// <exception cref="InvalidOperationException">The shader is missing or does not compile on this device.
    /// </exception>
    public static Rid CompileShader(RenderingDevice device, string name)
    {
        var text = Text(name);
        if (text.Contains(DitchInclude, StringComparison.Ordinal))
        {
            text = text.Replace(DitchInclude, Text(DitchName), StringComparison.Ordinal);
        }

        var source = new RDShaderSource
        {
            Language = RenderingDevice.ShaderLanguage.Glsl,
            SourceCompute = text,
        };
        var spirV = device.ShaderCompileSpirVFromSource(source);
        if (!string.IsNullOrEmpty(spirV.CompileErrorCompute))
        {
            throw new InvalidOperationException($"{name} does not compile: {spirV.CompileErrorCompute}");
        }

        return device.ShaderCreateFromSpirV(spirV);
    }

    private static string Text(string name)
    {
        using var stream = typeof(GpuCompute).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The assembly has no {name}.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    /// <summary>A set of storage buffers, bound in the order given.</summary>
    public static Rid UniformSet(RenderingDevice device, Rid shader, uint set, params Rid[] buffers)
    {
        var uniforms = new Godot.Collections.Array<RDUniform>();
        for (var binding = 0; binding < buffers.Length; binding++)
        {
            var uniform = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = binding };
            uniform.AddId(buffers[binding]);
            uniforms.Add(uniform);
        }

        return device.UniformSetCreate(uniforms, shader, set);
    }

    /// <summary>A storage buffer with these words; an empty array still gets one word, as a buffer cannot be
    /// empty.</summary>
    /// <exception cref="InvalidOperationException">The device could not create it.</exception>
    public static Rid StorageBuffer(RenderingDevice device, Array words)
    {
        var bytes = new byte[Math.Max(Buffer.ByteLength(words), sizeof(uint))];
        Buffer.BlockCopy(words, 0, bytes, 0, Buffer.ByteLength(words));
        var buffer = device.StorageBufferCreate((uint)bytes.Length, bytes);

        return buffer.IsValid
            ? buffer
            : throw new InvalidOperationException("The rendering device could not create a buffer of the water.");
    }

    /// <summary>Sets the four words of the push constant and dispatches one thread per item.</summary>
    public static void Dispatch(RenderingDevice device, long list, uint threads, uint[] pushConstant)
    {
        if (threads == 0)
        {
            return;
        }

        var constants = new byte[pushConstant.Length * sizeof(uint)];
        Buffer.BlockCopy(pushConstant, 0, constants, 0, constants.Length);
        device.ComputeListSetPushConstant(list, constants, (uint)constants.Length);
        device.ComputeListDispatch(list, (threads + ThreadsPerGroup - 1) / ThreadsPerGroup, 1, 1);
    }
}
