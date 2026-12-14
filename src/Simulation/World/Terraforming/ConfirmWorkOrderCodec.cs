using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.confirm</c> (ADR-0003 D11).</summary>
public static class ConfirmWorkOrderCodec
{
    public static void AddTo(CommandCodecs codecs) => codecs.Add(new Codec());

    // Each cell of the area as its index and its level, and from version 2 each wall as its facing, its material,
    // from version 3 the height it asks for if any, and its cells; all in the order of the command.
    private sealed class Codec : ICommandCodec<ConfirmWorkOrderCommand>
    {
        private const int FirstVersionWithWalls = 2;
        private const int FirstVersionWithHeights = 3;

        public void Write(in ConfirmWorkOrderCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Area.Length);
            foreach (var (cell, target) in command.Area)
            {
                writer.Write(cell.Value);
                writer.Write(target.Units);
            }

            writer.WriteCount(command.Walls.Length);
            foreach (var (cells, facing, material, height) in command.Walls)
            {
                writer.Write((byte)facing);
                writer.Write(material);
                WriteHeight(writer, height);
                writer.WriteCount(cells.Length);
                foreach (var cell in cells)
                {
                    writer.Write(cell.Value);
                }
            }
        }

        public ConfirmWorkOrderCommand Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var area = ImmutableArray.CreateBuilder<TargetCell>();
            for (var at = 0; at < count; at++)
            {
                var cell = ReadCell(reader);
                area.Add(new TargetCell(cell, new Elevation(reader.ReadInt32())));
            }

            return new ConfirmWorkOrderCommand(
                area.ToImmutable(), version < FirstVersionWithWalls ? [] : ReadWalls(reader, version));
        }

        // A flag before the height: none is not the same as a height of zero, which the shape check rejects.
        private static void WriteHeight(ICanonicalWriter writer, int? height)
        {
            writer.Write((byte)(height is null ? 0 : 1));
            if (height is { } units)
            {
                writer.Write(units);
            }
        }

        private static ImmutableArray<WallLine> ReadWalls(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();
            var walls = ImmutableArray.CreateBuilder<WallLine>();
            for (var at = 0; at < count; at++)
            {
                var facing = (StepDirection)reader.ReadByte();
                var material = reader.ReadByte();
                var height = version >= FirstVersionWithHeights && reader.ReadByte() != 0
                    ? reader.ReadInt32()
                    : (int?)null;
                var length = reader.ReadCount();
                var cells = ImmutableArray.CreateBuilder<CellIndex>();
                for (var cell = 0; cell < length; cell++)
                {
                    cells.Add(ReadCell(reader));
                }

                walls.Add(new WallLine(cells.ToImmutable(), facing, material, height));
            }

            return walls.ToImmutable();
        }

        private static CellIndex ReadCell(ICanonicalReader reader)
        {
            var cell = reader.ReadInt32();
            return cell >= 0
                ? new CellIndex(cell)
                : throw new InvalidDataException($"Cell {cell} is not on any map.");
        }
    }
}
