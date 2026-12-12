using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The codecs of the life cycle commands (ADR-0003 D11, ADR-0029 D3). Every type is at version 1, the only one
/// <see cref="CommandCodecs"/> lets through, so the version is not looked at. A value its constructor would refuse
/// throws <see cref="InvalidDataException"/>, so that loading never sees another exception (TD-314).
/// </summary>
public static class LifecycleCommandCodecs
{
    public static void AddTo(CommandCodecs codecs)
    {
        codecs.Add(new CreateFounderCodec());
        codecs.Add(new DieCodec());
        codecs.Add(new GiveBirthCodec());
    }

    // A ratio is written in lowest terms with a positive denominator, as Ratio keeps it; any other pair is corrupt,
    // so a value has a single encoding.
    private static void Write(ICanonicalWriter writer, Ratio value)
    {
        writer.Write(value.Numerator);
        writer.Write(value.Denominator);
    }

    private static Ratio ReadRatio(ICanonicalReader reader)
    {
        var numerator = reader.ReadInt64();
        var denominator = reader.ReadInt64();
        Require(denominator > 0, $"the denominator {denominator} is not positive");
        var value = new Ratio(numerator, denominator);
        Require(value.Denominator == denominator, $"{numerator}/{denominator} is not in lowest terms");
        return value;
    }

    private static SettlerId ReadSettler(ICanonicalReader reader)
    {
        var value = reader.ReadInt64();
        Require(value >= 0, $"the settler id {value} is negative");
        return value == 0 ? default : new SettlerId(value);
    }

    private static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw new InvalidDataException($"A life cycle command is corrupt: {problem}.");
        }
    }

    private sealed class CreateFounderCodec : ICommandCodec<CreateFounderCommand>
    {
        public void Write(in CreateFounderCommand command, ICanonicalWriter writer) =>
            LifecycleCommandCodecs.Write(writer, command.AgeYears);

        public CreateFounderCommand Read(ICanonicalReader reader, int version)
        {
            var age = ReadRatio(reader);
            Require(age.Numerator >= 0, $"the age {age.Numerator}/{age.Denominator} is negative");
            return new CreateFounderCommand(age);
        }
    }

    private sealed class DieCodec : ICommandCodec<DieCommand>
    {
        public void Write(in DieCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Settler.Value);
            writer.Write(command.CauseCode);
        }

        public DieCommand Read(ICanonicalReader reader, int version) => new(ReadSettler(reader), reader.ReadInt32());
    }

    private sealed class GiveBirthCodec : ICommandCodec<GiveBirthCommand>
    {
        public void Write(in GiveBirthCommand command, ICanonicalWriter writer)
        {
            writer.Write(command.Father.Value);
            writer.Write(command.Mother.Value);
            LifecycleCommandCodecs.Write(writer, command.BirthCounter);
        }

        public GiveBirthCommand Read(ICanonicalReader reader, int version)
        {
            var father = ReadSettler(reader);
            var mother = ReadSettler(reader);
            return new GiveBirthCommand(father, mother, ReadRatio(reader));
        }
    }
}
