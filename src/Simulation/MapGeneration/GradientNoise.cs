using System;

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

/// <summary>Gradient noise with one roll per lattice node.</summary>
internal sealed class GradientNoise : IReliefNoise
{
    public GradientNoise(Rolls rolls, int mapSizeM) => throw new NotImplementedException();

    public NoiseSample Sample(int cellX, int cellY) => throw new NotImplementedException();
}
