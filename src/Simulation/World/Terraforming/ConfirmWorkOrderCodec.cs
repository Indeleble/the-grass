using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.confirm</c> (ADR-0003 D11).</summary>
public static class ConfirmWorkOrderCodec
{
    public static void AddTo(CommandCodecs codecs) => codecs.Add(new Codec());

    // Each cell of the area as its index and its level, in the order of the command.
    private sealed class Codec : ICommandCodec<ConfirmWorkOrderCommand>
    {
        public void Write(in ConfirmWorkOrderCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Area.Length);
            foreach (var (cell, target) in command.Area)
            {
                writer.Write(cell.Value);
                writer.Write(target.Units);
            }
        }

        public ConfirmWorkOrderCommand Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var area = ImmutableArray.CreateBuilder<TargetCell>();
            for (var at = 0; at < count; at++)
            {
                var cell = reader.ReadInt32();
                if (cell < 0)
                {
                    throw new InvalidDataException($"Cell {cell} is not on any map.");
                }

                area.Add(new TargetCell(new CellIndex(cell), new Elevation(reader.ReadInt32())));
            }

            return new ConfirmWorkOrderCommand(area.ToImmutable());
        }
    }
}
