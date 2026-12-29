using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What is drawn instead of the replica where something has been dug with a shape.</summary>
public interface IDrawnGround
{
    /// <returns>The same heights when nothing of the chunk is drawn another way; otherwise they hold until the next
    /// call.</returns>
    ReadOnlySpan<int> HeightsOf(int chunk, ReadOnlySpan<int> heights);

    void Recolour(int chunk, Span<PaintColour> colours);

    /// <summary>Puts other spans in place of the two layers of grass where the chunk is drawn another way; they hold
    /// until the next call.</summary>
    void Regrass(int chunk, ref ReadOnlySpan<byte> green, ref ReadOnlySpan<byte> dry);
}

/// <summary>The sizes of what has been dug, from data/game/terrain_view/.</summary>
public readonly record struct ValleyDugSettings(
    DugFieldSettings Field, int FillRadiusCells, int FillChunksPerFrameMax, int TilesPerFrameMax);

/// <summary>What has been dug as the valley draws it.</summary>
#pragma warning disable CA1822 // signatures only, for the red step
public sealed class ValleyDug : IDrawnGround
{
    public ValleyDug(
        ValleyDugSettings settings, TerrainHeightLayout layout, UndugSources sources, IDugFieldTarget target)
    {
    }

    public void Take(StepPublication publication)
    {
    }

    public void Take(ImmutableArray<PublishedExcavation> excavations)
    {
    }

    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
    }

    /// <returns>The chunks of ground and grass to draw again.</returns>
    public IReadOnlyList<int> Frame() => [];

    public ReadOnlySpan<int> HeightsOf(int chunk, ReadOnlySpan<int> heights) => heights;

    public void Recolour(int chunk, Span<PaintColour> colours)
    {
    }

    public void Regrass(int chunk, ref ReadOnlySpan<byte> green, ref ReadOnlySpan<byte> dry)
    {
    }
}
