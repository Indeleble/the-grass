// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
using Base.Valle;

namespace Base;

/// <summary>
/// Height grid the water methods run on. From the valley generator, or aggregated from a finer grid (mean bed): the base generator
/// widens the channel to 1.5 cells, so a coarse grid is built by aggregation to keep the same valley (the channel is averaged away,
/// which is exactly the loss of a coarse cell).
/// </summary>
public sealed class Grid
{
    public readonly int Nx, Ny;
    public readonly float Cell;
    public readonly float[] Z;
    public readonly byte[] Channel;
    public readonly ValleParams P;

    public Grid(int nx, int ny, float cell, float[] z, byte[] channel, ValleParams p) { Nx = nx; Ny = ny; Cell = cell; Z = z; Channel = channel; P = p; }

    public bool IsChannel(int x, int y) => Channel[y * Nx + x] == 1;

    public static Grid From(Terrain t)
    {
        var ch = new byte[(long)t.Nx * t.Ny];
        Parallel.For(0, t.Ny, y => { for (int x = 0; x < t.Nx; x++) if (t.IsChannel(x, y)) ch[y * t.Nx + x] = 1; });
        return new Grid(t.Nx, t.Ny, t.Cell, t.Z, ch, t.P);
    }

    public Grid Aggregate(int f)
    {
        int nx = Nx / f, ny = Ny / f; var z = new float[nx * ny]; var ch = new byte[nx * ny];
        Parallel.For(0, ny, y =>
        {
            for (int x = 0; x < nx; x++)
            {
                double s = 0; byte c = 0;
                for (int j = 0; j < f; j++) for (int i = 0; i < f; i++) { int k = (y * f + j) * Nx + x * f + i; s += Z[k]; c |= Channel[k]; }
                z[y * nx + x] = (float)(s / (f * f)); ch[y * nx + x] = c;
            }
        });
        return new Grid(nx, ny, Cell * f, z, ch, P);
    }

    /// <summary>Copy with its own heights (scenarios that dig depressions or edit the terrain).</summary>
    public Grid Clone() => new(Nx, Ny, Cell, (float[])Z.Clone(), (byte[])Channel.Clone(), P);
}
