// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
using Base.Valle;

namespace Base;

/// <summary>Common face of the water methods so one scenario runner measures all of them.</summary>
public interface IWater
{
    string Name { get; }
    int Threads { get; set; }
    /// <summary>In-bank initial state: channel cells at the normal depth of <paramref name="q"/>.</summary>
    void InitChannel(float q);
    /// <summary>One world step (paso_mundo_s) with a constant inflow at the channel head.</summary>
    void Advance(float worldDt, float inflowM3s);
    /// <summary>Discharge (m³/s) through control face k during the last world step.</summary>
    double QAt(int k);
    /// <summary>Depth (m) on the 2 m raster of the domain (fine cell x, y).</summary>
    float DepthAt(int x, int y);
    double TotalVolumeM3();
    /// <summary>Adds rain (m of water) cell by cell (fine cell x, y).</summary>
    void Rain(Func<int, int, float> depthM);
    /// <summary>Exact balance in units (0 for an exact method); NaN-free sentinel long.MinValue if the method is float.</summary>
    long Imbalance();
    ulong Hash();
    string Info();
}

public static class Water2
{
    /// <summary>Normal depth in a wide rectangular channel (Manning), capped at the bank: only an initial state, the warm-up does the rest.</summary>
    public static float NormalDepth(ValleParams v, AguaP a, float q)
    {
        double h = Math.Pow(q * a.manning_n / (v.ancho_cauce_m * Math.Sqrt(v.pendiente_cauce)), 0.6);
        return (float)Math.Min(h, v.profundidad_cauce_m);
    }

    public static List<int> InletCells(Grid t)
    {
        var l = new List<int>();
        for (int y = 0; y < t.Ny; y++) if (t.IsChannel(0, y)) l.Add(y * t.Nx);
        return l;
    }

    /// <summary>Control columns: the face east of column c is at x = (c+1)·cell, so c = round(x/cell) − 1.</summary>
    public static int[] ControlColumns(float cell, float[] facesX) => facesX.Select(x => (int)MathF.Round(x / cell) - 1).ToArray();

    public static uint Mix(uint h) { h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16; return h; }

    /// <summary>Runoff patches of the second spike: a seeded hash decides which patches of patchM produce runoff.</summary>
    public static Func<int, int, bool> RunoffMask(float cell, float fraction, float patchM, uint seed) => (x, y) =>
    {
        uint px = (uint)((x + 0.5f) * cell / patchM), py = (uint)((y + 0.5f) * cell / patchM);
        uint h = Mix(seed ^ Mix(px * 0x9E3779B1u + py * 0x85EBCA77u));
        return (h & 0xFFFFFF) / (float)0x1000000 < fraction;
    };

    // spike-agua-optimizacion-tormenta (S9): block hyetogram. A cell that gets `total` units over `steps` world steps receives
    // floor(total·(k+1)/steps) − floor(total·k/steps) in step k: whole units, and exactly `total` in the end.
    public static int HyetoUnits(int total, int steps, int k) => k < 0 || k >= steps ? 0 : (int)((long)total * (k + 1) / steps - (long)total * k / steps);
    /// <summary>Steps of a storm of `hours` (0 = all the rain in one step).</summary>
    public static int StormSteps(double hours, float worldDt) => Math.Max(1, (int)Math.Round(hours * 3600 / worldDt));

    public static ulong Fnv(ulong h, ReadOnlySpan<byte> b) { foreach (byte x in b) { h ^= x; h *= 1099511628211UL; } return h; }
    public static ulong Fnv<T>(ulong h, T[] a) where T : struct => Fnv(h, System.Runtime.InteropServices.MemoryMarshal.AsBytes<T>(a));
    public const ulong FnvSeed = 14695981039346656037UL;
}
