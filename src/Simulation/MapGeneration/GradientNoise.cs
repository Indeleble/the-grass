using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The noise of the relief at a cell, both parts in about [-1, 1] (ADR-0009 D4).</summary>
internal readonly record struct NoiseSample(double Coarse, double Fine);

/// <summary>
/// The relief noise, a pure function of the cell. Injected by constructor so that a test can put another field
/// in its place (ADR-0009 D11).
/// </summary>
internal interface IReliefNoise
{
    NoiseSample Sample(int cellX, int cellY);
}

/// <summary>
/// Gradient noise with one roll per lattice node: a coarse sum of octaves and a fine one apart. The lattices
/// are drawn up front, so a sample only reads them and any order of cells gives the same values.
/// </summary>
internal sealed class GradientNoise : IReliefNoise
{
    // The shape of the noise measured in spike SP-1b. It is not in data/ yet (ADR-0009 D14 puts it there).
    // [PREGUNTA: aplicada la recomendada — constantes hasta que se pueda tocar data/ y su enlace]
    private const double CoarsestSpacingM = 512;
    private const int Octaves = 5;
    private const double FineSpacingM = 8;
    private const double CoarseSpread = 1.5;

    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // Brings the dot product of a unit gradient and an offset in the unit square to about [-1, 1].
    private const double Sqrt2 = 1.4142135623730951;
    private const double Diagonal = 0.7071067811865476;

    // The eight unit gradients, as constants: no trigonometry at run time.
    private static readonly (double X, double Y)[] Gradients =
    [
        (1, 0), (Diagonal, Diagonal), (0, 1), (-Diagonal, Diagonal),
        (-1, 0), (-Diagonal, -Diagonal), (0, -1), (Diagonal, -Diagonal),
    ];

    private readonly Lattice[] _coarse = new Lattice[Octaves];
    private readonly Lattice _fine;
    private readonly double _coarseScale;

    public GradientNoise(Rolls rolls, int mapSizeM)
    {
        var (spacing, amplitude, total) = (CoarsestSpacingM, 1.0, 0.0);
        for (var octave = 0; octave < Octaves; octave++)
        {
            _coarse[octave] = new Lattice(rolls, (ulong)octave, spacing, mapSizeM);
            total += amplitude;
            (spacing, amplitude) = (spacing / 2, amplitude / 2);
        }

        _fine = new Lattice(rolls, Octaves, FineSpacingM, mapSizeM);
        _coarseScale = CoarseSpread / total;
    }

    public NoiseSample Sample(int cellX, int cellY)
    {
        var (x, y) = ((cellX + 0.5) * CellM, (cellY + 0.5) * CellM);
        var (sum, amplitude) = (0.0, 1.0);
        foreach (var lattice in _coarse)
        {
            sum += amplitude * lattice.At(x, y);
            amplitude /= 2;
        }

        return new NoiseSample(Math.Clamp(sum * _coarseScale, -1, 1), Math.Clamp(_fine.At(x, y), -1, 1));
    }

    private sealed class Lattice
    {
        private readonly double _spacing;
        private readonly int _across;
        private readonly byte[] _gradients;

        public Lattice(Rolls rolls, ulong octave, double spacing, int mapSizeM)
        {
            _spacing = spacing;
            _across = (int)(mapSizeM / spacing) + 3;
            _gradients = new byte[_across * _across];
            for (var node = 0; node < _gradients.Length; node++)
            {
                _gradients[node] = (byte)rolls.Below((ulong)Gradients.Length, octave, (ulong)node);
            }
        }

        public double At(double x, double y)
        {
            var (fx, fy) = (x / _spacing, y / _spacing);
            var (ix, iy) = ((int)fx, (int)fy);
            var (rx, ry) = (fx - ix, fy - iy);
            var node = (iy * _across) + ix;

            var (u, v) = (Fade(rx), Fade(ry));
            var low = Lerp(Dot(node, rx, ry), Dot(node + 1, rx - 1, ry), u);
            var high = Lerp(Dot(node + _across, rx, ry - 1), Dot(node + _across + 1, rx - 1, ry - 1), u);
            return Lerp(low, high, v) * Sqrt2;
        }

        private static double Lerp(double a, double b, double t) => a + ((b - a) * t);

        private double Dot(int node, double x, double y)
        {
            var (gx, gy) = Gradients[_gradients[node]];
            return (gx * x) + (gy * y);
        }

        private static double Fade(double t) => t * t * t * (10 + (t * ((6 * t) - 15)));
    }
}
