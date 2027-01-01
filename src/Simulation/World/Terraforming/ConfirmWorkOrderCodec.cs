using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.confirm</c> (ADR-0003 D11).</summary>
public static class ConfirmWorkOrderCodec
{
    public static void AddTo(CommandCodecs codecs) => codecs.Add(new Codec());

    // Each cell of the area as its index and its level, and from version 2 each wall as its facing, its material,
    // from version 3 the height it asks for if any, from version 4 its flat crown if any, from version 7 the length of
    // its line if any, from version 8 the line drawn if any, and its cells; all in the order of the command. From
    // version 5, the other orders of the batch, each as the first. From version 6, the fingerprint at the end. From
    // version 9, the excavation shapes of each order after its walls.
    private sealed class Codec : ICommandCodec<ConfirmWorkOrderCommand>
    {
        private const int FirstVersionWithWalls = 2;
        private const int FirstVersionWithHeights = 3;
        private const int FirstVersionWithFlatCrowns = 4;
        private const int FirstVersionWithBatches = 5;
        private const int FirstVersionWithFingerprint = 6;
        private const int FirstVersionWithLengths = 7;
        private const int FirstVersionWithLines = 8;
        private const int FirstVersionWithShapes = 9;

        public void Write(in ConfirmWorkOrderCommand command, ICanonicalWriter writer)
        {
            WritePart(writer, new WorkOrderPart(command.Area, command.Walls) { Shapes = command.Shapes });
            writer.WriteCount(command.Batch.Length);
            foreach (var part in command.Batch)
            {
                WritePart(writer, part);
            }

            writer.Write(command.Fingerprint.IsValid);
            writer.Write(unchecked((long)command.Fingerprint.Value));
        }

        public ConfirmWorkOrderCommand Read(ICanonicalReader reader, int version)
        {
            var first = ReadPart(reader, version);
            var batch = ImmutableArray.CreateBuilder<WorkOrderPart>();
            if (version >= FirstVersionWithBatches)
            {
                var count = reader.ReadCount();
                for (var at = 0; at < count; at++)
                {
                    batch.Add(ReadPart(reader, version));
                }
            }

            return new ConfirmWorkOrderCommand(
                first.Area, first.Walls, batch.ToImmutable(), ReadFingerprint(reader, version))
            {
                Shapes = first.Shapes,
            };
        }

        private static PlanFingerprint ReadFingerprint(ICanonicalReader reader, int version)
        {
            if (version < FirstVersionWithFingerprint)
            {
                return default;
            }

            var isValid = reader.ReadBoolean();
            var value = unchecked((ulong)reader.ReadInt64());
            return isValid ? new PlanFingerprint(value) : default;
        }

        private static void WritePart(ICanonicalWriter writer, in WorkOrderPart part)
        {
            var (area, walls) = part;
            writer.WriteCount(area.Length);
            foreach (var (cell, target) in area)
            {
                writer.Write(cell.Value);
                writer.Write(target.Units);
            }

            writer.WriteCount(walls.Length);
            foreach (var wall in walls)
            {
                var (cells, facing, material, height, flatCrown, lengthMm) = wall;
                writer.Write((byte)facing);
                writer.Write(material);
                WriteOptional(writer, height);
                WriteOptional(writer, flatCrown?.Units);
                WriteOptional(writer, lengthMm);
                WallStretch.WriteOptional(writer, wall.Line);
                writer.WriteCount(cells.Length);
                foreach (var cell in cells)
                {
                    writer.Write(cell.Value);
                }
            }

            ExcavationShape.WriteAll(writer, part.Shapes);
        }

        private static WorkOrderPart ReadPart(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var area = ImmutableArray.CreateBuilder<TargetCell>();
            for (var at = 0; at < count; at++)
            {
                var cell = ReadCell(reader);
                area.Add(new TargetCell(cell, new Elevation(reader.ReadInt32())));
            }

            var walls = version < FirstVersionWithWalls ? [] : ReadWalls(reader, version);
            return new WorkOrderPart(area.ToImmutable(), walls)
            {
                Shapes = version < FirstVersionWithShapes ? [] : ExcavationShape.ReadAll(reader),
            };
        }

        // A flag before the value: none is not the same as zero, which is a level and a rejected height.
        private static void WriteOptional(ICanonicalWriter writer, int? value)
        {
            writer.Write((byte)(value is null ? 0 : 1));
            if (value is { } present)
            {
                writer.Write(present);
            }
        }

        private static int? ReadOptional(ICanonicalReader reader) =>
            reader.ReadByte() != 0 ? reader.ReadInt32() : null;

        private static ImmutableArray<WallLine> ReadWalls(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();
            var walls = ImmutableArray.CreateBuilder<WallLine>();
            for (var at = 0; at < count; at++)
            {
                var facing = (StepDirection)reader.ReadByte();
                var material = reader.ReadByte();
                var height = version >= FirstVersionWithHeights ? ReadOptional(reader) : null;
                var flatCrown = version >= FirstVersionWithFlatCrowns ? ReadOptional(reader) : null;
                var lengthMm = version >= FirstVersionWithLengths ? ReadOptional(reader) : null;
                var line = version >= FirstVersionWithLines ? WallStretch.ReadOptional(reader) : null;
                var length = reader.ReadCount();
                var cells = ImmutableArray.CreateBuilder<CellIndex>();
                for (var cell = 0; cell < length; cell++)
                {
                    cells.Add(ReadCell(reader));
                }

                walls.Add(new WallLine(
                    cells.ToImmutable(),
                    facing,
                    material,
                    height,
                    flatCrown is { } units ? new Elevation(units) : null,
                    lengthMm)
                {
                    Line = line,
                });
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
