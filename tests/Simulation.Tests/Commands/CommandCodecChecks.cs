using System;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

/// <summary>What every codec of a real command type has to hold: round trip, fixed bytes and corrupt data.</summary>
internal static class CommandCodecChecks
{
    public static TCommand RoundTrip<TCommand>(CommandCodecs codecs, TCommand command)
        where TCommand : struct
    {
        var reader = new CanonicalReader(Bytes(codecs, command));
        var read = Assert.IsType<TCommand>(codecs.Read(reader));
        Assert.Throws<InvalidDataException>(() => reader.ReadByte());
        return read;
    }

    public static byte[] Bytes<TCommand>(CommandCodecs codecs, TCommand command)
        where TCommand : struct
    {
        var writer = new CanonicalWriter();
        codecs.Write(command, writer);
        return writer.WrittenBytes.ToArray();
    }

    /// <summary>The text id and the version as <see cref="CommandCodecs"/> writes them, then the fields given in hex.</summary>
    public static byte[] Framed(string textId, int version, string fieldsHex)
    {
        var writer = new CanonicalWriter();
        writer.Write(textId);
        writer.Write(version);
        writer.Write(Convert.FromHexString(fieldsHex));
        return writer.WrittenBytes.ToArray();
    }

    /// <summary>The text id and the version, then whatever <paramref name="writeFields"/> writes.</summary>
    public static byte[] Framed(string textId, int version, Action<ICanonicalWriter> writeFields)
    {
        var writer = new CanonicalWriter();
        writer.Write(textId);
        writer.Write(version);
        writeFields(writer);
        return writer.WrittenBytes.ToArray();
    }

    public static InvalidDataException AssertInvalid(CommandCodecs codecs, byte[] bytes) =>
        Assert.Throws<InvalidDataException>(() => codecs.Read(new CanonicalReader(bytes)));

    public static void AssertEveryCutIsInvalid(CommandCodecs codecs, byte[] bytes)
    {
        for (var length = 0; length < bytes.Length; length++)
        {
            AssertInvalid(codecs, bytes[..length]);
        }
    }

    /// <summary>
    /// Whatever byte is spoilt, the reading either gives a command or throws <see cref="InvalidDataException"/>:
    /// any other exception would break loading (TD-314).
    /// </summary>
    public static void AssertNoSpoiltByteThrowsOtherThanInvalidData(CommandCodecs codecs, byte[] bytes)
    {
        foreach (var spoil in new Func<byte, byte>[] { b => (byte)(b ^ 0xFF), _ => 0x80, _ => 0x00 })
        {
            for (var at = 0; at < bytes.Length; at++)
            {
                var spoilt = (byte[])bytes.Clone();
                spoilt[at] = spoil(spoilt[at]);
                var error = Record.Exception(() => codecs.Read(new CanonicalReader(spoilt)));
                Assert.True(
                    error is null or InvalidDataException,
                    $"Byte {at} spoilt as {spoilt[at]:X2} threw {error?.GetType().Name}: {error?.Message}");
            }
        }
    }
}
