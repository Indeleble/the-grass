// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7b (ADR-0020, TR-agua-015) formato de los canales en el búfer: marca por trozo y registros empaquetados / Fecha: 2026-12-03
// Shared by the console twin and the Godot bench:
//  - Quantize: rounds the channel geometry to the packed record units (width cm, bed and trench bottom in 0.1 mm below the face /
//    cell elevation as ADR-0008 D4, lengths cm) so that every layout (S-7 floats, packed, dense) sees the same floats;
//  - Packed: 16 B record per channel cell (uvec4) + per-tile flag (dilated by 2 cells: reach of the E2/S2 conduit links) and the
//    per-tile mask layout (TF). Cells with diagonal / conduit links or a roof are "extended": they point to the S-7 row.
namespace Canales;

public static class Packing
{
    public const uint Inlet = 1u << 27, Sink = 1u << 28, Ext = 1u << 29, RowMask = (1u << 29) - 1;
    public const int Tile = 16, TileWords = 12; // TF tile record: base, mask[8], prefix[2], flag
    public const float Cm = 0.01f, Tenth = 1e-4f; // unit conversions of the record (cm, 0.1 mm)

    /// <summary>Rounds the orthogonal channel faces and the trenches to the record units (idempotent). Extended cells keep floats.</summary>
    public static void Quantize(Geo g)
    {
        for (int i = 0; i < g.N; i++)
            for (int d = 0; d < 2; d++)
            {
                if (g.W[d][i] <= 0f || !g.HasNb(i, d)) continue;
                int j = g.Nb(i, d); float top = MathF.Max(g.Z[i], g.Z[j]);
                int dq = (int)MathF.Round((top - g.B[d][i]) / Tenth);
                if (dq < 0 || dq > 0xFFFF) continue; // stays float: the record marks it extended
                g.W[d][i] = (float)(int)MathF.Round(g.W[d][i] / Cm) * Cm;
                g.B[d][i] = top - (float)dq * Tenth;
                g.L[d][i] = (float)(int)MathF.Round(g.L[d][i] / Cm) * Cm;
            }
        g.Derive();
        for (int i = 0; i < g.N; i++)
        {
            if (g.Wc[i] <= 0f || IsExtended(g, i)) continue;
            g.Wc[i] = (float)(int)MathF.Round(g.Wc[i] / Cm) * Cm;
            g.Zc[i] = g.Z[i] - (float)(int)MathF.Round((g.Z[i] - g.Zc[i]) / Tenth) * Tenth;
            g.Lc[i] = (float)(int)MathF.Round(g.Lc[i] / Cm) * Cm;
        }
    }

    public static bool HasRecord(Geo g, int i)
    {
        bool own = false; for (int d = 0; d < Geo.NL; d++) own |= g.W[d][i] > 0;
        return own || g.Wc[i] > 0 || g.Inlet[i] || g.Sink[i] || g.Nd[i] > 0 || g.GateFace[0][i] || g.GateFace[1][i];
    }

    public static bool IsExtended(Geo g, int i)
    {
        if (g.Nd[i] > 0 || !float.IsPositiveInfinity(g.Zr[i]) || g.Ws[i] > 0) return true;
        for (int d = 2; d < Geo.NL; d++) if (g.W[d][i] > 0) return true;
        for (int d = 0; d < 2; d++)
        {
            if (g.GateFace[d][i]) return true; // S-7e: a gate face keeps its extended record whatever its opening (stable set)
            if (g.W[d][i] <= 0) continue;
            if (!float.IsPositiveInfinity(g.H[d][i]) || g.K[d][i] != 0f || g.Free[d][i]) return true;
            if (!Fits(g, i, d)) return true;
        }
        if (g.Wc[i] > 0 && ((g.Z[i] - g.Zc[i]) / Tenth > 0xFFFF || g.Lc[i] / Cm > 511)) return true;
        return false;
    }

    private static bool Fits(Geo g, int i, int d)
    {
        int j = g.Nb(i, d); float top = MathF.Max(g.Z[i], g.Z[j]);
        float dq = (top - g.B[d][i]) / Tenth;
        return dq >= 0 && dq <= 0xFFFF && g.W[d][i] / Cm <= 0xFFFF && g.L[d][i] / Cm <= 511;
    }

    private static uint Word(float w, float depth) => (uint)(int)MathF.Round(w / Cm) | ((uint)(int)MathF.Round(depth / Tenth) << 16);

    /// <summary>Record of cell i; row = its S-7 table row (same cell order), used only when extended.</summary>
    public static (uint x, uint y, uint z, uint w) Record(Geo g, int i, int row)
    {
        uint flags = (g.Inlet[i] ? Inlet : 0) | (g.Sink[i] ? Sink : 0);
        if (IsExtended(g, i)) return (0, 0, 0, Ext | (uint)row);
        uint x = g.Wc[i] > 0 ? Word(g.Wc[i], g.Z[i] - g.Zc[i]) : 0;
        uint[] f = new uint[2]; uint lens = 0;
        for (int d = 0; d < 2; d++)
        {
            if (g.W[d][i] <= 0) continue; int j = g.Nb(i, d);
            f[d] = Word(g.W[d][i], MathF.Max(g.Z[i], g.Z[j]) - g.B[d][i]);
            lens |= (uint)(int)MathF.Round(g.L[d][i] / Cm) << (9 * d);
        }
        if (g.Wc[i] > 0) lens |= (uint)(int)MathF.Round(g.Lc[i] / Cm) << 18;
        return (x, f[0], f[1], lens | flags);
    }

    /// <summary>Index layout (P): idx per cell (-1 none) and records in cell order (record = S-7 row).</summary>
    public static (int[] idx, uint[] rec, int n, int ext) ByIndex(Geo g)
    {
        var idx = new int[g.N]; Array.Fill(idx, -1); var rec = new List<uint>(); int n = 0, ext = 0;
        for (int i = 0; i < g.N; i++)
        {
            if (!HasRecord(g, i)) continue;
            var r = Record(g, i, n); if ((r.w & Ext) != 0) ext++;
            idx[i] = n++; rec.AddRange(new[] { r.x, r.y, r.z, r.w });
        }
        return (idx, rec.ToArray(), n, ext);
    }

    /// <summary>Tile flag: a tile is marked when a cell with a record lies within 2 cells of it (dilated).</summary>
    public static uint[] TileFlags(Geo g, out int marked)
    {
        int ntx = (g.Nx + Tile - 1) / Tile, nty = (g.Ny + Tile - 1) / Tile; var f = new uint[ntx * nty];
        for (int i = 0; i < g.N; i++)
        {
            if (!HasRecord(g, i)) continue;
            int x = i % g.Nx, y = i / g.Nx;
            for (int oy = -2; oy <= 2; oy += 2) for (int ox = -2; ox <= 2; ox += 2)
            {
                int xx = Math.Clamp(x + ox, 0, g.Nx - 1), yy = Math.Clamp(y + oy, 0, g.Ny - 1);
                f[(yy / Tile) * ntx + xx / Tile] = 1;
            }
        }
        marked = f.Count(v => v != 0); return f;
    }

    /// <summary>Per-tile layout (TF): 12 words per tile (base or -1, 256-bit mask, prefix counts per mask word, flag); records by
    /// tile then by local index. rowOf maps each record to its S-7 row (for extended cells).</summary>
    public static (uint[] tiles, uint[] rec, int n) ByTile(Geo g, uint[] flags)
    {
        int ntx = (g.Nx + Tile - 1) / Tile, nty = (g.Ny + Tile - 1) / Tile;
        var (idx, _, _, _) = ByIndex(g); // S-7 row of each cell
        var tiles = new uint[ntx * nty * TileWords]; var rec = new List<uint>(); int n = 0;
        for (int t = 0; t < ntx * nty; t++)
        {
            int tx = t % ntx, ty = t / ntx, b = t * TileWords; int count = 0; var mask = new uint[8];
            for (int li = 0; li < Tile * Tile; li++)
            {
                int x = tx * Tile + (li & 15), y = ty * Tile + (li >> 4);
                if (x >= g.Nx || y >= g.Ny) continue; int i = y * g.Nx + x;
                if (idx[i] < 0) continue;
                mask[li >> 5] |= 1u << (li & 31);
                var r = Record(g, i, idx[i]); rec.AddRange(new[] { r.x, r.y, r.z, r.w }); count++;
            }
            tiles[b] = count == 0 ? unchecked((uint)-1) : (uint)n;
            uint pre = 0; uint p0 = 0, p1 = 0;
            for (int w = 0; w < 8; w++)
            {
                tiles[b + 1 + w] = mask[w];
                if (w < 4) p0 |= pre << (8 * w); else p1 |= pre << (8 * (w - 4));
                pre += (uint)System.Numerics.BitOperations.PopCount(mask[w]);
            }
            tiles[b + 9] = p0; tiles[b + 10] = p1; tiles[b + 11] = flags[t];
            n += count;
        }
        return (tiles, rec.ToArray(), n);
    }

    /// <summary>Quantizes a case now and after every ChannelEdit (the gate).</summary>
    public static Caso QuantizeCase(Caso cs)
    {
        Quantize(cs.G);
        var before = cs.BeforeStep;
        if (before != null) cs.BeforeStep = (c, s) => { before(c, s); Quantize(c.G); };
        return cs;
    }
}
