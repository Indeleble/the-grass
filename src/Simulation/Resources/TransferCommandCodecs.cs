using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;
using static TheGrass.Simulation.Resources.ResourceCommandFields;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The codecs of the commands that move amounts between sites (ADR-0003 D11, ADR-0029 D3). Variants and flows go by
/// text id. Every type is at version 1, the only one <see cref="CommandCodecs"/> lets through, so the version is not
/// looked at.
/// </summary>
public static class TransferCommandCodecs
{
    public static void AddTo(CommandCodecs codecs, LotVariantCodec variants, StockFlowCodec flows)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new PickUpCodec(variants));
        codecs.Add(new DeliverCodec(variants));
        codecs.Add(new EnterTransitCodec(variants, flows));
        codecs.Add(new RemoveStorageCodec());
    }

    private sealed class PickUpCodec(LotVariantCodec variants) : ICommandCodec<PickUpResourceCommand>
    {
        public void Write(in PickUpResourceCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.From.Value);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
            writer.Write((byte)command.Source);
            writer.Write(command.Group.Value);
            writer.Write(command.KeepsHold);
        }

        public PickUpResourceCommand Read(ICanonicalReader reader, int version)
        {
            var from = new SiteId(reader.ReadInt64());
            var variant = variants.Read(reader);
            var quantity = ReadQuantity(reader);
            var source = ReadKind<TransferSource>(reader);
            var group = new CommitGroupId(reader.ReadInt64());
            return new PickUpResourceCommand(from, variant, quantity, source, group, reader.ReadBoolean());
        }
    }

    // The destination is written whole, whatever its kind, so that it reads back as it was.
    private sealed class DeliverCodec(LotVariantCodec variants) : ICommandCodec<DeliverResourceCommand>
    {
        public void Write(in DeliverResourceCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.From.Value);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
            writer.Write((byte)command.To.Kind);
            writer.Write(command.To.Site.Value);
            writer.Write(command.To.Cell.Value);
        }

        public DeliverResourceCommand Read(ICanonicalReader reader, int version)
        {
            var from = new SiteId(reader.ReadInt64());
            var variant = variants.Read(reader);
            var quantity = ReadQuantity(reader);
            var kind = ReadKind<TransferDestinationKind>(reader);
            var site = new SiteId(reader.ReadInt64());
            var to = new TransferDestination(kind, site, ReadCell(reader));
            return new DeliverResourceCommand(from, variant, quantity, to);
        }
    }

    private sealed class EnterTransitCodec(LotVariantCodec variants, StockFlowCodec flows)
        : ICommandCodec<EnterTransitResourceCommand>
    {
        public void Write(in EnterTransitResourceCommand command, ICanonicalWriter writer)
        {
            flows.Write(command.Flow, writer);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
            WriteSums(command.Sums, writer);
            writer.Write(command.Group.Value);
        }

        public EnterTransitResourceCommand Read(ICanonicalReader reader, int version)
        {
            var flow = flows.Read(reader);
            var variant = variants.Read(reader);
            var quantity = ReadQuantity(reader);
            var sums = ReadSums(reader);
            return new EnterTransitResourceCommand(flow, variant, quantity, sums, new CommitGroupId(reader.ReadInt64()));
        }
    }

    private sealed class RemoveStorageCodec : ICommandCodec<RemoveStorageCommand>
    {
        public void Write(in RemoveStorageCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Storage.Value);
            writer.WriteCount(command.Cells.Length);
            foreach (var cell in command.Cells)
            {
                writer.Write(cell.Value);
            }
        }

        public RemoveStorageCommand Read(ICanonicalReader reader, int version)
        {
            var storage = new SiteId(reader.ReadInt64());
            var cells = ImmutableArray.CreateBuilder<CellIndex>(reader.ReadCount());
            for (var at = 0; at < cells.Capacity; at++)
            {
                cells.Add(ReadCell(reader));
            }

            return new RemoveStorageCommand(storage, cells.MoveToImmutable());
        }
    }
}
