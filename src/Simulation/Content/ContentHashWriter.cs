using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace TheGrass.Simulation.Content;

/// <summary>A typed content value that can write itself in canonical form (ADR-0007, Decision 10).</summary>
public interface IContentRecord
{
    /// <summary>
    /// Writes every field in a fixed order, a list preceded by its count. Exact fractions are
    /// written as numerator and denominator, already reduced.
    /// </summary>
    void WriteCanonical(ContentHashWriter writer);
}

/// <summary>A table that can take part in the content hash.</summary>
internal interface IHashedContentTable
{
    void WriteCanonical(ContentHashWriter writer);
}

/// <summary>Canonical writer of the typed content model, the input of the content hash.</summary>
/// <remarks>
/// Integers are 64-bit little-endian; a text is its UTF-8 byte length followed by the bytes, so no
/// two different sequences of fields produce the same bytes.
/// </remarks>
public sealed class ContentHashWriter
{
    // Rejects unpaired surrogates, which the default encoder would silently replace.
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly IncrementalHash _hash;

    private ContentHashWriter(IncrementalHash hash) => _hash = hash;

    public void WriteText(string value)
    {
        var bytes = StrictUtf8.GetBytes(value);
        WriteInteger(bytes.Length);
        _hash.AppendData(bytes);
    }

    public void WriteInteger(long value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        _hash.AppendData(bytes);
    }

    public void WriteDouble(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("A content number must be finite.", nameof(value));
        }

        // Negative zero equals zero but has other bits.
        WriteInteger(BitConverter.DoubleToInt64Bits(value == 0 ? 0.0 : value));
    }

    /// <summary>SHA-256, in lower case hexadecimal, of tables given in a stable order.</summary>
    internal static string HashOf(IReadOnlyDictionary<string, object> tables)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var writer = new ContentHashWriter(hash);
        writer.WriteInteger(tables.Count);
        foreach (var (name, table) in tables)
        {
            writer.WriteText(name);
            writer.WriteTable(name, table);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private void WriteTable(string name, object table)
    {
        var hashed = table as IHashedContentTable
            ?? throw new InvalidOperationException($"Content table '{name}' cannot be written to the content hash.");
        hashed.WriteCanonical(this);
    }
}
