using System;
using System.Buffers.Binary;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Tests.Guardado;

/// <summary>
/// The frame of a header written field by field, without the checks of <see cref="SaveHeaderCodec.Write"/>: how a
/// test gets an intact file with a value that the game would never write.
/// </summary>
internal static class HandWrittenHeader
{
    public static byte[] Frame(SaveHeader header)
    {
        var body = new CanonicalWriter();
        WriteBody(body, header);
        var length = body.WrittenBytes.Length;

        // Mark, version, length, body and hash (ADR-0012 D3).
        var frame = new byte[12 + length + 8];
        "TGSV"u8.CopyTo(frame);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(4), SaveHeaderCodec.FormatVersion);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(8), length);
        body.WrittenBytes.CopyTo(frame.AsSpan(12));
        BinaryPrimitives.WriteUInt64LittleEndian(
            frame.AsSpan(frame.Length - 8), XxHash64.Hash(frame.AsSpan(..^8), seed: 0));
        return frame;
    }

    // The order of the table of ADR-0012 D3.
    private static void WriteBody(CanonicalWriter writer, SaveHeader header)
    {
        writer.Write(header.GameVersion);
        writer.Write(header.SeedText);
        writer.Write(header.GeneratorVersion);
        writer.Write(unchecked((long)header.ValleyHash));
        writer.Write(header.MapSideCells);
        writer.Write(header.ChunkSideCells);
        writer.Write(header.RandomVersion);
        writer.WriteCount(header.RollPurposes.Count);
        foreach (var purpose in header.RollPurposes)
        {
            writer.Write(purpose);
        }

        writer.Write(header.DetMathVersion);
        writer.Write(header.DataHash);
        WriteSchemasAndMods(writer, header);
        writer.Write(header.WorldStepSeconds);
        writer.Write(header.SubstepsPerNaturalDay);
        writer.Write(header.WaterDelaySteps);
        writer.Write(header.Step);
        writer.Write(header.Finished);
        writer.Write(header.River);
        writer.WriteCount(header.AbsentSystems.Count);
        foreach (var system in header.AbsentSystems)
        {
            writer.Write(system);
        }

        writer.Write(false); // Standalone terrain.
    }

    private static void WriteSchemasAndMods(CanonicalWriter writer, SaveHeader header)
    {
        writer.WriteCount(header.SchemaVersions.Count);
        foreach (var schema in header.SchemaVersions)
        {
            writer.Write(schema.Schema);
            writer.Write(schema.Version);
        }

        writer.WriteCount(header.Mods.Count);
        foreach (var mod in header.Mods)
        {
            writer.Write(mod.Id);
            writer.Write(mod.Version);
            writer.Write(mod.Fingerprint.Span);
        }
    }
}
