#pragma warning disable CA1822 // Stubs for the red step.
using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

public sealed partial class Ditches : IDitchReader
{
    public Ditches(IContentTable<DitchType> types, ITerrainReader terrain)
    {
    }

    public int Count => 0;

    public ReadOnlySpan<DitchId> Ids => [];

    public Ditch DitchOf(DitchId id) => throw new NotImplementedException();

    public IReadOnlyList<ResolvedFace> FacesOf(DitchId id) => throw new NotImplementedException();

    internal DitchId Add(
        Stroke stroke, int typeId, Ratio slope, IReadOnlyList<PinnedBed> pins, ChannelChain chain) => new(1);
}
