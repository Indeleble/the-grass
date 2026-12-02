// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Gradient noise in pure C# (TR-mapa-003): one H per lattice node (ADR-0005), quintic fade, only + − ×.
// Lattices are precomputed per octave; evaluation is a pure function of (x, y), so any chunk order gives the same value.
namespace Gen;

public sealed class Noise
{
    // 8 unit gradients as literal constants (no trig at run time).
    static readonly double[] GX = { 1, 0.7071067811865476, 0, -0.7071067811865476, -1, -0.7071067811865476, 0, 0.7071067811865476 };
    static readonly double[] GY = { 0, 0.7071067811865476, 1, 0.7071067811865476, 0, -0.7071067811865476, -1, -0.7071067811865476 };

    readonly Octave[] _coarse;
    readonly Octave _fine;
    readonly double _norm;

    sealed class Octave
    {
        public double Spacing, Inv; public int Nx; public byte[] G = [];
        public double Eval(double x, double y)
        {
            double fx = x * Inv, fy = y * Inv;
            int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy);
            double rx = fx - ix, ry = fy - iy;
            int i00 = iy * Nx + ix;
            double n00 = Dot(G[i00], rx, ry), n10 = Dot(G[i00 + 1], rx - 1, ry);
            double n01 = Dot(G[i00 + Nx], rx, ry - 1), n11 = Dot(G[i00 + Nx + 1], rx - 1, ry - 1);
            double u = DetMath.SmootherStep(rx), v = DetMath.SmootherStep(ry);
            double a = n00 + (n10 - n00) * u, b = n01 + (n11 - n01) * u;
            return (a + (b - a) * v) * 1.4142135623730951;
        }
        static double Dot(byte g, double x, double y) => GX[g] * x + GY[g] * y;
    }

    public Noise(KeyedRandom rnd, double mapSize, double scale, int octaves, ulong variant)
    {
        _coarse = new Octave[octaves];
        double amp = 1, sum = 0, sp = scale;
        for (int o = 0; o < octaves; o++) { _coarse[o] = Build(rnd, mapSize, sp, (ulong)o, variant); sum += amp; amp *= 0.5; sp *= 0.5; }
        _norm = 1 / sum;
        _fine = Build(rnd, mapSize, 8, 100, variant);
    }

    static Octave Build(KeyedRandom rnd, double mapSize, double spacing, ulong octave, ulong variant)
    {
        ulong pur = KeyedRandom.Purpose("generacion.ruido");
        int nx = (int)(mapSize / spacing) + 3;
        var o = new Octave { Spacing = spacing, Inv = 1 / spacing, Nx = nx, G = new byte[nx * nx] };
        Parallel.For(0, nx, j => { for (int i = 0; i < nx; i++) o.G[j * nx + i] = (byte)(rnd.Bits(pur, octave, (ulong)(j * nx + i), variant) & 7); });
        return o;
    }

    /// <summary>Coarse fBm in about [−1, 1], clamped.</summary>
    public double Coarse(double x, double y)
    {
        double amp = 1, s = 0;
        foreach (var o in _coarse) { s += amp * o.Eval(x, y); amp *= 0.5; }
        s *= _norm * 1.5; // spread to use the range; clamped below
        return s < -1 ? -1 : s > 1 ? 1 : s;
    }

    public double Fine(double x, double y) { double v = _fine.Eval(x, y); return v < -1 ? -1 : v > 1 ? 1 : v; }
}
