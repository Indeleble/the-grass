using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;
using static TheGrass.Simulation.Resources.ResourceCommandFields;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codecs of the commands of stockpiles (ADR-0003 D11).</summary>
public static class StockpileCodecs
{
    public static void AddTo(CommandCodecs codecs, LotVariantCodec variants)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new PlaceCodec());
        codecs.Add(new ReceiveCodec(variants));
        codecs.Add(new OneStockpileCodec<PrepareStockpileCommand>(
            command => command.Stockpile, id => new PrepareStockpileCommand(id)));
        codecs.Add(new OneStockpileCodec<EmptyStockpileCommand>(
            command => command.Stockpile, id => new EmptyStockpileCommand(id)));
        codecs.Add(new OneStockpileCodec<RetireStockpileCommand>(
            command => command.Stockpile, id => new RetireStockpileCommand(id)));
    }

    private static StockpileId ReadStockpile(ICanonicalReader reader)
    {
        var id = reader.ReadInt64();
        Require(id > 0, $"there is no stockpile {id}");
        return new StockpileId(id);
    }

    private sealed class PlaceCodec : ICommandCodec<PlaceStockpileCommand>
    {
        public void Write(in PlaceStockpileCommand command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Cells.Length);
            foreach (var cell in command.Cells)
            {
                writer.Write(cell.Value);
            }
        }

        public PlaceStockpileCommand Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();

            // Without a capacity: a corrupt count must not reserve memory.
            var cells = ImmutableArray.CreateBuilder<CellIndex>();
            for (var at = 0; at < count; at++)
            {
                cells.Add(ReadCell(reader));
            }

            return new PlaceStockpileCommand(cells.ToImmutable());
        }
    }

    private sealed class ReceiveCodec(LotVariantCodec variants) : ICommandCodec<StockpileReceiveCommand>
    {
        public void Write(in StockpileReceiveCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.From.Value);
            writer.Write(command.To.Value);
            variants.Write(command.Variant, writer);
            writer.Write(command.Quantity);
        }

        public StockpileReceiveCommand Read(ICanonicalReader reader, int version)
        {
            var source = new SiteId(reader.ReadInt64());
            var target = ReadStockpile(reader);
            var variant = variants.Read(reader);
            return new StockpileReceiveCommand(source, target, variant, ReadQuantity(reader));
        }
    }

    // The commands that only name a stockpile.
    private sealed class OneStockpileCodec<TCommand>(
        Func<TCommand, StockpileId> named, Func<StockpileId, TCommand> create) : ICommandCodec<TCommand>
        where TCommand : struct, ICommand<Stockpiles>
    {
        public void Write(in TCommand command, ICanonicalWriter writer) => writer.Write(named(command).Value);

        public TCommand Read(ICanonicalReader reader, int version) => create(ReadStockpile(reader));
    }
}
