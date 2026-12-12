using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using static TheGrass.Simulation.Resources.ResourceCommandFields;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The codecs of the commands of reservations and commitments (ADR-0003 D11, ADR-0029 D3). Variants go by text id.
/// Every type is at version 1, the only one <see cref="CommandCodecs"/> lets through, so the version is not looked at.
/// </summary>
public static class ReservationCommandCodecs
{
    public static void AddTo(CommandCodecs codecs, LotVariantCodec variants)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new ReserveCodec(variants));
        codecs.Add(new CancelReservationCodec(variants));
        codecs.Add(new ReleaseCommitmentCodec(variants));
        codecs.Add(new SetStorageAvailabilityCodec());
    }

    // Site, variant and quantity, which the three commands on an amount start with.
    private static void WriteAmount(
        LotVariantCodec variants, SiteId site, LotVariant variant, long quantity, ICanonicalWriter writer)
    {
        writer.Write(site.Value);
        variants.Write(variant, writer);
        writer.Write(quantity);
    }

    private static (SiteId Site, LotVariant Variant, long Quantity) ReadAmount(
        LotVariantCodec variants, ICanonicalReader reader)
    {
        var site = new SiteId(reader.ReadInt64());
        var variant = variants.Read(reader);
        return (site, variant, ReadQuantity(reader));
    }

    private sealed class ReserveCodec(LotVariantCodec variants) : ICommandCodec<ReserveCommand>
    {
        public void Write(in ReserveCommand command, ICanonicalWriter writer)
        {
            WriteAmount(variants, command.Site, command.Variant, command.Quantity, writer);
            writer.Write((byte)command.Mode);
            writer.Write(command.Group.Value);
        }

        public ReserveCommand Read(ICanonicalReader reader, int version)
        {
            var (site, variant, quantity) = ReadAmount(variants, reader);
            var mode = ReadKind<ReservationMode>(reader);
            return new ReserveCommand(site, variant, quantity, mode, new CommitGroupId(reader.ReadInt64()));
        }
    }

    private sealed class CancelReservationCodec(LotVariantCodec variants) : ICommandCodec<CancelReservationCommand>
    {
        public void Write(in CancelReservationCommand command, ICanonicalWriter writer)
        {
            WriteAmount(variants, command.Site, command.Variant, command.Quantity, writer);
            writer.Write(command.Group.Value);
        }

        public CancelReservationCommand Read(ICanonicalReader reader, int version)
        {
            var (site, variant, quantity) = ReadAmount(variants, reader);
            return new CancelReservationCommand(site, variant, quantity, new CommitGroupId(reader.ReadInt64()));
        }
    }

    private sealed class ReleaseCommitmentCodec(LotVariantCodec variants) : ICommandCodec<ReleaseCommitmentCommand>
    {
        public void Write(in ReleaseCommitmentCommand command, ICanonicalWriter writer)
        {
            WriteAmount(variants, command.Site, command.Variant, command.Quantity, writer);
            writer.Write(command.Group.Value);
        }

        public ReleaseCommitmentCommand Read(ICanonicalReader reader, int version)
        {
            var (site, variant, quantity) = ReadAmount(variants, reader);
            return new ReleaseCommitmentCommand(site, variant, quantity, new CommitGroupId(reader.ReadInt64()));
        }
    }

    private sealed class SetStorageAvailabilityCodec : ICommandCodec<SetStorageAvailabilityCommand>
    {
        public void Write(in SetStorageAvailabilityCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Site.Value);
            writer.Write(command.IsAvailable);
        }

        public SetStorageAvailabilityCommand Read(ICanonicalReader reader, int version)
        {
            var site = new SiteId(reader.ReadInt64());
            return new SetStorageAvailabilityCommand(site, reader.ReadBoolean());
        }
    }
}
