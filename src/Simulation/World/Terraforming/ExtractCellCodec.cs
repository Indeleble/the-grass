using System;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.extract_cell</c> (ADR-0003 D11).</summary>
public static class ExtractCellCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<ExtractCellCommand>
    {
        public void Write(in ExtractCellCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Cell.Value);
            writer.Write(command.DepthUnits);
        }

        public ExtractCellCommand Read(ICanonicalReader reader, int version)
        {
            var cell = reader.ReadInt32();
            var depth = reader.ReadInt32();
            return cell >= 0 && depth > 0
                ? new ExtractCellCommand(new CellIndex(cell), depth)
                : throw new InvalidDataException($"Extraction of cell {cell} to a depth of {depth}.");
        }
    }
}
