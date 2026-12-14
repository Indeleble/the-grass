using System;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codec of <c>terraforming.cancel</c> (ADR-0003 D11).</summary>
public static class CancelWorkOrderCodec
{
    public static void AddTo(CommandCodecs codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);
        codecs.Add(new Codec());
    }

    private sealed class Codec : ICommandCodec<CancelWorkOrderCommand>
    {
        public void Write(in CancelWorkOrderCommand command, ICanonicalWriter writer) =>
            writer.Write(command.Order.Value);

        public CancelWorkOrderCommand Read(ICanonicalReader reader, int version)
        {
            var order = reader.ReadInt64();
            return order > 0
                ? new CancelWorkOrderCommand(new WorkOrderId(order))
                : throw new InvalidDataException($"Work order {order}.");
        }
    }
}
