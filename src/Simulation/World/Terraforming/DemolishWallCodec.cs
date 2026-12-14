using System;
using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.demolish_wall</c> (ADR-0003 D11).</summary>
public static class DemolishWallCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<DemolishWallCommand>
    {
        public void Write(in DemolishWallCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Wall.Value);
            writer.WriteCount(command.Cells.Length);
            foreach (var cell in command.Cells)
            {
                writer.Write(cell.Value);
            }
        }

        public DemolishWallCommand Read(ICanonicalReader reader, int version)
        {
            var wall = reader.ReadInt64();
            if (wall <= 0)
            {
                throw new InvalidDataException($"Wall {wall}.");
            }

            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var cells = ImmutableArray.CreateBuilder<CellIndex>();
            for (var at = 0; at < count; at++)
            {
                var cell = reader.ReadInt32();
                cells.Add(cell >= 0
                    ? new CellIndex(cell)
                    : throw new InvalidDataException($"Cell {cell} is not on any map."));
            }

            return new DemolishWallCommand(new WallId(wall), cells.ToImmutable());
        }
    }
}
