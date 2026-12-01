// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using System.Runtime.InteropServices;

namespace Base;

/// <summary>Determinism hash: FNV-1a 64 over the raw bytes of an array. Equal state gives an equal hash on the same machine/runtime.</summary>
public static class Hash
{
    public static string Of(float[] a) => Of(MemoryMarshal.AsBytes<float>(a));
    public static string Of(double[] a) => Of(MemoryMarshal.AsBytes<double>(a));
    public static string Of(int[] a) => Of(MemoryMarshal.AsBytes<int>(a));
    public static string Of(uint[] a) => Of(MemoryMarshal.AsBytes<uint>(a));

    public static string Of(ReadOnlySpan<byte> bytes)
    {
        ulong h = 14695981039346656037UL;
        foreach (byte b in bytes) { h ^= b; h *= 1099511628211UL; }
        return h.ToString("x16");
    }

    /// <summary>Combines several hashes (e.g. one per array) into one.</summary>
    public static string Combine(params string[] parts) => Of(System.Text.Encoding.ASCII.GetBytes(string.Join('|', parts)));
}
