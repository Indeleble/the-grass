using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// The codecs of the needs commands (ADR-0003 D11, ADR-0029 D3). <c>needs.set_workday</c> is at version 1, the only
/// one <see cref="CommandCodecs"/> lets through, so the version is not looked at.
/// </summary>
public static class NeedsCommandCodecs
{
    public static void AddTo(CommandCodecs codecs) => codecs.Add(new SetWorkdayCodec());

    // Any three integers make a command: its shape is checked when it is sent, not when it is read.
    private sealed class SetWorkdayCodec : ICommandCodec<SetWorkdayCommand>
    {
        public void Write(in SetWorkdayCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.BuildingId);
            writer.Write(command.StartSecond);
            writer.Write(command.EndSecond);
        }

        public SetWorkdayCommand Read(ICanonicalReader reader, int version)
        {
            var building = reader.ReadInt32();
            var start = reader.ReadInt32();
            return new SetWorkdayCommand(building, start, reader.ReadInt32());
        }
    }
}
