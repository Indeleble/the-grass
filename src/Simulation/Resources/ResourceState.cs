using System;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Resources;

public sealed class ResourceState(IContentTable<ResourceDefinition> resources) : ISavableState
{
    private readonly IContentTable<ResourceDefinition> _resources = resources;

    public string SystemId => "resources";

    public int StateVersion => 1;

    public ResourceSites Sites => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
