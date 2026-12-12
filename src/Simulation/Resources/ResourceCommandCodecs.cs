using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using static TheGrass.Simulation.Resources.ResourceCommandFields;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The codecs of the commands of entries and exits (ADR-0003 D11, ADR-0029 D3). Variants, flows and return forms go
/// by text id. Every type is at version 1, the only one <see cref="CommandCodecs"/> lets through, so the version is
/// not looked at.
/// </summary>
public static class ResourceCommandCodecs
{
    public static void AddTo(
        CommandCodecs codecs, LotVariantCodec variants, StockFlowCodec flows, IContentTable<ReturnForm> returnForms)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new EnterCodec(variants, flows));
        codecs.Add(new EnterLooseCodec(variants, flows));
        codecs.Add(new LeaveCodec(variants, flows, returnForms));
    }

    private sealed class EnterCodec(LotVariantCodec variants, StockFlowCodec flows)
        : ICommandCodec<EnterResourceCommand>
    {
        public void Write(in EnterResourceCommand command, ICanonicalWriter writer)
        {
            flows.Write(command.Flow, writer);
            writer.Write(command.Site.Value);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
            WriteSums(command.Sums, writer);
        }

        public EnterResourceCommand Read(ICanonicalReader reader, int version)
        {
            var flow = flows.Read(reader);
            var site = new SiteId(reader.ReadInt64());
            var variant = variants.Read(reader);
            return new EnterResourceCommand(flow, site, variant, ReadQuantity(reader), ReadSums(reader));
        }
    }

    private sealed class EnterLooseCodec(LotVariantCodec variants, StockFlowCodec flows)
        : ICommandCodec<EnterLooseResourceCommand>
    {
        public void Write(in EnterLooseResourceCommand command, ICanonicalWriter writer)
        {
            flows.Write(command.Flow, writer);
            writer.Write(command.Cell.Value);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
            WriteSums(command.Sums, writer);
        }

        public EnterLooseResourceCommand Read(ICanonicalReader reader, int version)
        {
            var flow = flows.Read(reader);
            var cell = ReadCell(reader);
            var variant = variants.Read(reader);
            return new EnterLooseResourceCommand(flow, cell, variant, ReadQuantity(reader), ReadSums(reader));
        }
    }

    // The form and the reservation are optional: a flag, and the value only when there is one.
    private sealed class LeaveCodec(LotVariantCodec variants, StockFlowCodec flows, IContentTable<ReturnForm> forms)
        : ICommandCodec<LeaveResourceCommand>
    {
        public void Write(in LeaveResourceCommand command, ICanonicalWriter writer)
        {
            flows.Write(command.Flow, writer);
            writer.Write(command.Site.Value);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
            WriteForm(command.ReturnForm, writer);
            writer.Write(command.Reservation.HasValue);
            if (command.Reservation is { } group)
            {
                writer.Write(group.Value);
            }
        }

        public LeaveResourceCommand Read(ICanonicalReader reader, int version)
        {
            var flow = flows.Read(reader);
            var site = new SiteId(reader.ReadInt64());
            var variant = variants.Read(reader);
            var quantity = ReadQuantity(reader);
            var form = ReadForm(reader);
            CommitGroupId? reservation = reader.ReadBoolean() ? new CommitGroupId(reader.ReadInt64()) : null;
            return new LeaveResourceCommand(flow, site, variant, quantity, form, reservation);
        }

        private void WriteForm(int? form, ICanonicalWriter writer)
        {
            writer.Write(form.HasValue);
            if (form is { } id)
            {
                writer.Write(forms.Contains(id) ? forms.TextIdOf(id) : throw Unnamed($"the return form {id}"));
            }
        }

        private int? ReadForm(ICanonicalReader reader)
        {
            if (!reader.ReadBoolean())
            {
                return null;
            }

            var textId = reader.ReadString();
            try
            {
                return forms.IdOf(textId);
            }
            catch (KeyNotFoundException error)
            {
                throw Corrupt($"this game has no return form '{textId}'", error);
            }
        }
    }
}
