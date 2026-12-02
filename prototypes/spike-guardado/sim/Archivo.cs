// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Minimal save file: header table + sections cut in 4 MB blocks, each compressed on its own (BCL only) with an xxHash64 of the raw block.
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using Gen;

namespace Base;

public enum Codec : byte { C0 = 0, C1 = 1, C2 = 2, C3 = 3, C4 = 4 }

public static class Compresion
{
    public const int Bloque = 4 << 20; // technical: lets blocks run on several threads and be read by parts
    public static readonly string[] Nombre = ["ninguna", "deflate-rapida", "deflate-optima", "brotli-q1", "brotli-q5"];

    public static byte[] Comprimir(ReadOnlySpan<byte> src, Codec c)
    {
        switch (c)
        {
            case Codec.C0: return src.ToArray();
            case Codec.C1:
            case Codec.C2:
                {
                    var ms = new MemoryStream(src.Length / 2 + 64);
                    using (var d = new DeflateStream(ms, c == Codec.C1 ? CompressionLevel.Fastest : CompressionLevel.Optimal, leaveOpen: true)) d.Write(src);
                    return ms.ToArray();
                }
            default:
                {
                    // Slack over GetMaxCompressedLength: on noisy 4 MB blocks q5 still asked for more room on .NET 8.
                    var dst = new byte[BrotliEncoder.GetMaxCompressedLength(src.Length) + src.Length / 4 + 65536];
                    // One-shot API: the streaming encoder can report DestinationTooSmall on poorly compressible input (G1 run of 2026-12-01).
                    if (!BrotliEncoder.TryCompress(src, dst, out int written, c == Codec.C3 ? 1 : 5, 22))
                        throw new InvalidOperationException("brotli TryCompress failed");
                    return dst.AsSpan(0, written).ToArray();
                }
        }
    }

    public static void Descomprimir(byte[] comp, int off, int len, Span<byte> dst, Codec c)
    {
        switch (c)
        {
            case Codec.C0: comp.AsSpan(off, len).CopyTo(dst); return;
            case Codec.C1:
            case Codec.C2:
                {
                    using var d = new DeflateStream(new MemoryStream(comp, off, len), CompressionMode.Decompress);
                    int got = 0; while (got < dst.Length) { int n = d.Read(dst[got..]); if (n == 0) throw new InvalidDataException("short deflate"); got += n; }
                    return;
                }
            default:
                if (!BrotliDecoder.TryDecompress(comp.AsSpan(off, len), dst, out int w) || w != dst.Length) throw new InvalidDataException("brotli");
                return;
        }
    }

    // Filter F (own analysis): int32 horizontal delta + split in 4 byte planes. Lossless, applied per block.
    public static byte[] Filtrar(ReadOnlySpan<byte> src)
    {
        int n4 = src.Length / 4; var words = MemoryMarshal.Cast<byte, int>(src[..(n4 * 4)]); var dst = new byte[src.Length];
        int prev = 0;
        for (int i = 0; i < n4; i++) { int d = words[i] - prev; prev = words[i]; dst[i] = (byte)d; dst[n4 + i] = (byte)(d >> 8); dst[2 * n4 + i] = (byte)(d >> 16); dst[3 * n4 + i] = (byte)(d >> 24); }
        src[(n4 * 4)..].CopyTo(dst.AsSpan(n4 * 4));
        return dst;
    }

    public static void Desfiltrar(Span<byte> buf)
    {
        int n4 = buf.Length / 4; var tmp = new int[n4]; int prev = 0;
        for (int i = 0; i < n4; i++) { int d = buf[i] | buf[n4 + i] << 8 | buf[2 * n4 + i] << 16 | buf[3 * n4 + i] << 24; prev += d; tmp[i] = prev; }
        MemoryMarshal.AsBytes(tmp.AsSpan()).CopyTo(buf);
    }
}

public sealed record ResultadoGuardar(long BytesDisco, long BytesCrudos, double MsComprimir, double MsEscribir);

public static class Archivo
{
    static readonly byte[] Magic = "TGSV"u8.ToArray();
    sealed class Blq { public int Sec, Off, Len; public byte[] Comp = []; public ulong Hash; }

    /// <summary>Compress every block (in parallel, <paramref name="hilos"/>) and write the file with a flush to disk.</summary>
    public static ResultadoGuardar Guardar(IReadOnlyList<Seccion> secs, Codec codec, Func<string, bool> filtro, int hilos, string ruta)
    {
        var t = Stopwatch.StartNew();
        var blqs = new List<Blq>();
        for (int s = 0; s < secs.Count; s++)
            for (int off = 0; off < secs[s].Len || (off == 0 && secs[s].Len == 0); off += Compresion.Bloque)
            { blqs.Add(new Blq { Sec = s, Off = off, Len = Math.Min(Compresion.Bloque, secs[s].Len - off) }); if (secs[s].Len == 0) break; }
        Parallel.ForEach(blqs, new ParallelOptions { MaxDegreeOfParallelism = hilos }, b =>
        {
            var raw = secs[b.Sec].Datos.AsSpan(b.Off, b.Len);
            b.Hash = XxHash64.Of(raw, 0);
            b.Comp = filtro(secs[b.Sec].Nombre) ? Compresion.Comprimir(Compresion.Filtrar(raw), codec) : Compresion.Comprimir(raw, codec);
        });
        double msC = t.Elapsed.TotalMilliseconds; t.Restart();
        var head = new CanonWriter();
        head.I32(1); head.I32(secs.Count);
        for (int s = 0; s < secs.Count; s++)
        {
            head.Txt(secs[s].Nombre); head.I64(secs[s].Len); head.U8((byte)codec); head.U8(filtro(secs[s].Nombre) ? (byte)1 : (byte)0);
            var mine = blqs.Where(b => b.Sec == s).ToList(); head.I32(mine.Count);
            foreach (var b in mine) { head.I32(b.Len); head.I32(b.Comp.Length); head.I64((long)b.Hash); }
        }
        long total;
        using (var fs = new FileStream(ruta, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
        {
            fs.Write(Magic); fs.Write(BitConverter.GetBytes(head.Len)); fs.Write(head.Span);
            foreach (var b in blqs) fs.Write(b.Comp);
            fs.Flush(true); total = fs.Length;
        }
        return new ResultadoGuardar(total, secs.Sum(x => (long)x.Len), msC, t.Elapsed.TotalMilliseconds);
    }

    /// <summary>Read the whole file, decompress the blocks in parallel and check each block hash.</summary>
    public static Dictionary<string, (byte[] b, int len)> Leer(string ruta, int hilos, Dictionary<string, double> fases)
    {
        var t = Stopwatch.StartNew();
        var all = File.ReadAllBytes(ruta);
        fases["leer_archivo"] = t.Elapsed.TotalMilliseconds; t.Restart();
        if (!all.AsSpan(0, 4).SequenceEqual(Magic)) throw new InvalidDataException("magic");
        int hl = BitConverter.ToInt32(all, 4); var r = new CanonReader(all, 8, hl);
        if (r.I32() != 1) throw new InvalidDataException("version");
        int ns = r.I32(); var res = new Dictionary<string, (byte[] b, int len)>();
        var jobs = new List<(byte[] dst, int dOff, int len, int cOff, int cLen, Codec c, bool f, ulong h)>();
        int pos = 8 + hl;
        for (int s = 0; s < ns; s++)
        {
            string name = r.Txt(); long len = r.I64(); var c = (Codec)r.U8(); bool f = r.U8() == 1; int nb = r.I32();
            var dst = new byte[len]; res[name] = (dst, (int)len); int dOff = 0;
            for (int i = 0; i < nb; i++) { int bl = r.I32(), cl = r.I32(); ulong h = (ulong)r.I64(); jobs.Add((dst, dOff, bl, pos, cl, c, f, h)); dOff += bl; pos += cl; }
        }
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = hilos }, j =>
        {
            var span = j.dst.AsSpan(j.dOff, j.len);
            Compresion.Descomprimir(all, j.cOff, j.cLen, span, j.c);
            if (j.f) Compresion.Desfiltrar(span);
            if (XxHash64.Of(span, 0) != j.h) throw new InvalidDataException("block hash");
        });
        fases["descomprimir"] = t.Elapsed.TotalMilliseconds;
        return res;
    }
}
