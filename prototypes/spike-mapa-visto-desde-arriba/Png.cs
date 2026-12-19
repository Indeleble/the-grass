using System.IO.Compression;

// Minimal RGB PNG writer plus a tiny 3x5 bitmap font, so the prototype needs no imaging library.
internal static class Png
{
    public static void Write(string path, byte[] rgb, int width, int height)
    {
        using var file = File.Create(path);
        file.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var header = new byte[13];
        Be(header, 0, width);
        Be(header, 4, height);
        header[8] = 8;
        header[9] = 2;
        Chunk(file, "IHDR", header);
        var raw = new byte[(width * 3 + 1) * height];
        for (var y = 0; y < height; y++)
        {
            Buffer.BlockCopy(rgb, y * width * 3, raw, y * (width * 3 + 1) + 1, width * 3);
        }

        using var compressed = new MemoryStream();
        using (var z = new ZLibStream(compressed, CompressionLevel.Fastest, true))
        {
            z.Write(raw);
        }

        Chunk(file, "IDAT", compressed.ToArray());
        Chunk(file, "IEND", []);
    }

    private static void Be(byte[] b, int at, int v)
    {
        b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v;
    }

    private static readonly uint[] Table = Enumerable.Range(0, 256).Select(n =>
    {
        var c = (uint)n;
        for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4];
        Be(len, 0, data.Length);
        s.Write(len);
        var body = new byte[4 + data.Length];
        for (var i = 0; i < 4; i++) body[i] = (byte)type[i];
        data.CopyTo(body, 4);
        s.Write(body);
        var crc = 0xFFFFFFFFu;
        foreach (var b in body) crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        crc ^= 0xFFFFFFFFu;
        Be(len, 0, (int)crc);
        s.Write(len);
    }

    // 3 columns x 5 rows, one string of 15 bits per glyph.
    private static readonly Dictionary<char, string> Font = new()
    {
        ['0'] = "111101101101111", ['1'] = "010110010010111", ['2'] = "111001111100111", ['3'] = "111001111001111",
        ['4'] = "101101111001001", ['5'] = "111100111001111", ['6'] = "111100111101111", ['7'] = "111001001001001",
        ['8'] = "111101111101111", ['9'] = "111101111001111", ['.'] = "000000000000010", [' '] = "000000000000000",
        ['m'] = "000111111101101", ['a'] = "000011111101111", ['x'] = "000101010101101", ['i'] = "010000010010010",
        ['n'] = "000110101101101", ['-'] = "000000111000000", ['='] = "000111000111000",
    };

    public static void Text(byte[] rgb, int width, int x, int y, string text, int scale, (byte, byte, byte) colour)
    {
        foreach (var ch in text)
        {
            if (Font.TryGetValue(ch, out var glyph))
            {
                for (var i = 0; i < 15; i++)
                {
                    if (glyph[i] != '1') continue;
                    for (var dy = 0; dy < scale; dy++)
                        for (var dx = 0; dx < scale; dx++)
                        {
                            var o = ((y + (i / 3) * scale + dy) * width + x + (i % 3) * scale + dx) * 3;
                            rgb[o] = colour.Item1; rgb[o + 1] = colour.Item2; rgb[o + 2] = colour.Item3;
                        }
                }
            }

            x += 4 * scale;
        }
    }
}
