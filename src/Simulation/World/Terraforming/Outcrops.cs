using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// The live volume of the outcrops (rule 7). Which cells are outcrop and the base of each never change; the volume
/// falls only with the rock cut above the base, and the outcrop is gone when none is left, though its cells keep
/// their base as the depth reference.
/// </summary>
public sealed class LiveOutcrops : ISavableState
{
    private const int CurrentVersion = 1;

    private readonly Dictionary<CellIndex, (string Id, Elevation Base)> _cells = [];
    private readonly Dictionary<string, Volume> _volumes = [];
    private readonly List<string> _ids = [];

    public LiveOutcrops(IEnumerable<InitialOutcrop> initial)
    {
        ArgumentNullException.ThrowIfNull(initial);

        foreach (var outcrop in initial)
        {
            _ids.Add(outcrop.Id);
            _volumes[outcrop.Id] = outcrop.InitialVolume;
            foreach (var cell in outcrop.Cells)
            {
                _cells[cell.Cell] = (outcrop.Id, new Elevation(cell.Base));
            }
        }
    }

    /// <summary>The outcrops that still have rock, in the order of generation.</summary>
    public IReadOnlyList<string> Ids => [.. _ids.Where(_volumes.ContainsKey)];

    /// <summary>The rock left above the base, or null when the outcrop is gone.</summary>
    public Volume? VolumeOf(string id) => _volumes.TryGetValue(id, out var volume) ? volume : null;

    /// <summary>Whether generation made the cell an outcrop, even if it is gone by now.</summary>
    public bool IsOutcropCell(CellIndex cell) => _cells.ContainsKey(cell);

    /// <summary>The base of the outcrop in the cell: the fixed depth reference there.</summary>
    public Elevation? BaseOf(CellIndex cell) => _cells.TryGetValue(cell, out var found) ? found.Base : null;

    /// <summary>Takes from the outcrop the rock a cut removes between two levels, above the base only.</summary>
    public void Cut(CellIndex cell, Elevation top, Elevation bottom, Volume perElevationUnit)
    {
        if (!_cells.TryGetValue(cell, out var found) || !_volumes.TryGetValue(found.Id, out var left))
        {
            return;
        }

        var unitsAboveBase = Math.Max(0, top.Units - Math.Max(bottom.Units, found.Base.Units));
        var removed = Math.Min(left.CubicCentimetres, checked(unitsAboveBase * perElevationUnit.CubicCentimetres));
        var remaining = new Volume(left.CubicCentimetres - removed);
        if (remaining.CubicCentimetres == 0)
        {
            _volumes.Remove(found.Id);
        }
        else
        {
            _volumes[found.Id] = remaining;
        }
    }

    public string SystemId => "world.terraforming.outcrops";

    public int StateVersion => CurrentVersion;

    // Only what a cut can change: cells and bases come again from generation.
    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, CopyVolumes());
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(CopyVolumes());

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, CurrentVersion);
        var saved = Read(reader);

        // Last, so that a load that fails changes nothing.
        foreach (var (id, volume) in saved)
        {
            if (volume is { } left)
            {
                _volumes[id] = left;
            }
            else
            {
                _volumes.Remove(id);
            }
        }
    }

    public void RebuildDerived(ILoadContext context)
    {
    }

    // In the order of generation; null for an outcrop that is gone.
    private (string Id, Volume? Left)[] CopyVolumes() => [.. _ids.Select(id => (id, VolumeOf(id)))];

    private static void Write(ICanonicalWriter writer, (string Id, Volume? Left)[] outcrops)
    {
        writer.WriteCount(outcrops.Length);
        foreach (var (id, left) in outcrops)
        {
            writer.Write(id);
            writer.Write(left is not null);
            if (left is { } volume)
            {
                writer.Write(volume.CubicCentimetres);
            }
        }
    }

    private (string Id, Volume? Left)[] Read(ICanonicalReader reader)
    {
        var saved = new (string Id, Volume? Left)[reader.ReadCount()];
        Require(saved.Length == _ids.Count, $"it has {saved.Length} outcrops and generation made {_ids.Count}");
        for (var i = 0; i < saved.Length; i++)
        {
            var id = reader.ReadString();
            Require(id == _ids[i], $"it names '{id}' where generation has '{_ids[i]}'");
            Volume? left = reader.ReadBoolean() ? new Volume(reader.ReadInt64()) : null;
            Require(left is not { CubicCentimetres: < 0 }, $"'{id}' has a negative volume");
            saved[i] = (id, left);
        }

        return saved;
    }

    private static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw new InvalidDataException($"The saved outcrops cannot be loaded: {problem}.");
        }
    }

    private sealed class Snapshot((string Id, Volume? Left)[] outcrops) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, outcrops);
    }
}
