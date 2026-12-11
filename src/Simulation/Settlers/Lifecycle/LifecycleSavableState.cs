using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The section of the life cycle in a save (ciclo-de-vida, rule 1 and requirement 19; ADR-0012 D1).
/// </summary>
public sealed class LifecycleSavableState : ISavableState
{
    public LifecycleSavableState(SettlerTable settlers, PregnancyTable pregnancies, SettlerNames names)
    {
    }

    public string SystemId => throw new NotImplementedException();

    public int StateVersion => throw new NotImplementedException();

    /// <summary>The given name behind a reference, also one the loaded data no longer has.</summary>
    public string NameOf(NameRef name) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
