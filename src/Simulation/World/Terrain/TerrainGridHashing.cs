using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terrain;

// What enters the hash: the surface, the substrate IDs and the sparse rows by key. Neither the base of the
// columns nor anything derived does (ADR-0008 D11).
public sealed partial class TerrainGrid : IHashableState
{
    public string SystemId => "world.terrain";

    /// <summary>The substrate IDs the load integers of this run point into.</summary>
    public IReadOnlyList<string> SubstrateIds => _substrateIds;

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        WriteSurface(writer, _surface);
        ContentIdList.Write(writer, _substrateIds);
        WriteFills(writer);
        WriteRises(writer);
        WriteChannels(writer);
    }

    // In one go where the memory already is the canonical form: there are millions of cells.
    private static void WriteSurface(ICanonicalWriter writer, ReadOnlySpan<int> surface)
    {
        if (BitConverter.IsLittleEndian)
        {
            writer.Write(MemoryMarshal.AsBytes(surface));

            return;
        }

        foreach (var elevation in surface)
        {
            writer.Write(elevation);
        }
    }

    // A substrate is written as its position in the list, never as its load integer (D3).
    private void WriteFills(ICanonicalWriter writer)
    {
        var ordered = _substrateIds.Order(StringComparer.Ordinal).ToList();
        var ordinals = _substrateIds.Select(id => (byte)ordered.IndexOf(id)).ToArray();
        var rows = _fillStrata.All;

        writer.WriteCount(rows.Length);
        foreach (var row in rows)
        {
            writer.Write(row.Cell.Value);
            writer.Write(ordinals[row.Substrate]);
            writer.Write(row.Thickness);
            writer.Write(row.HasSoil);
        }
    }

    private void WriteRises(ICanonicalWriter writer)
    {
        var rows = _obstacleRises.All;

        writer.WriteCount(rows.Length);
        foreach (var row in rows)
        {
            writer.Write(row.Cell.Value);
            writer.Write(row.Rise);
        }
    }

    private void WriteChannels(ICanonicalWriter writer)
    {
        var rows = _channels.All;

        writer.WriteCount(rows.Length);
        foreach (var row in rows)
        {
            writer.Write(row.Face.Value);
            writer.Write((int)row.WidthCm);
            writer.Write(row.BedUnits);
            writer.Write((int)row.LengthMm);
            writer.Write((int)row.OpeningPermille);
            writer.Write(row.IsConduit);
        }
    }
}
