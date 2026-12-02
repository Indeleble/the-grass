// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Option R2 (ADR-0008 D3/D9): regenerate one chunk from the skeleton (local, pure) plus the registro de correcciones,
// without the global phases, and compare with the full generation.
namespace Gen;

public sealed partial class World
{
    public sealed class ChunkData { public int[] H = new int[256]; public byte[] Form = new byte[256], Level = new byte[256], Flags = new byte[256], Capa = new byte[256], Fondo = new byte[256]; public int[] Techo = new int[256]; }

    int RegLookup(int k) { int i = Array.BinarySearch(RegCells, k); return i >= 0 ? RegDelta[i] : 0; }
    bool InReg(int k) => Array.BinarySearch(RegCells, k) >= 0;

    public ChunkData RegenerateChunk(int c)
    {
        int ci = c % CW, cj = c / CW, i0 = ci * Chunk - 1, j0 = cj * Chunk - 1, S = Chunk + 2;
        var h = new int[S * S]; var form = new byte[S * S]; var lvl = new byte[S * S]; var fl = new byte[S * S]; var valid = new bool[S * S];
        double hd = Chunk * Cell / 2 * 1.4142135623730951;
        var candCache = new Dictionary<int, (int[] cand, bool far)>();
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int i = i0 + x, j = j0 + y; if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                int cc = (j / Chunk) * CW + i / Chunk;
                if (!candCache.TryGetValue(cc, out var cf))
                {
                    double cx = (cc % CW + 0.5) * Chunk * Cell, cy = (cc / CW + 0.5) * Chunk * Cell;
                    var cand = Ax.Candidates(cx, cy, hd, out double dmin); bool far = dmin - hd > SFar;
                    cf = (far ? Array.Empty<int>() : cand, far); candCache[cc] = cf;
                }
                var o = ComputeCell(i, j, cf.cand, cf.far, Ch != null ? ChCand[cc] : null);
                int k = j * W + i, l = y * S + x; int hu = o.H; byte f = o.Form, lv = o.Level, fg = o.Flags;
                foreach (var oc in Outcrops)
                {
                    int d = DomeAt(oc, i, j); if (d <= 0) continue;
                    hu += d; if (Pri((byte)F.Aflor) < Pri(f)) { f = (byte)F.Aflor; lv = 0; }
                    if (oc.Start && d > Eps8) fg |= (byte)Fl.Pieza;
                }
                hu += RegLookup(k); if (InReg(k)) fg |= (byte)Fl.Corregida;
                h[l] = hu; form[l] = f; lvl[l] = lv; fl[l] = fg; valid[l] = true;
            }
        var cd = new ChunkData(); int capaU = Units.Q(Pm.espesor_capa_m);
        for (int y = 1; y <= Chunk; y++)
            for (int x = 1; x <= Chunk; x++)
            {
                int l = y * S + x, o = (y - 1) * Chunk + (x - 1);
                byte fg = fl[l];
                if (!IsRockForm(form[l]) && (fg & (byte)Fl.Pieza) == 0)
                {
                    bool steep = false;
                    for (int dy = -1; dy <= 1 && !steep; dy++) for (int dx = -1; dx <= 1 && !steep; dx++)
                        {
                            if (dx == 0 && dy == 0) continue; int m = (y + dy) * S + x + dx; if (!valid[m]) continue;
                            if (Math.Abs(h[m] - h[l]) > (dx != 0 && dy != 0 ? Thr8 : Thr4)) steep = true;
                        }
                    if (steep) fg |= (byte)Fl.Roca;
                }
                var (a, f) = Column(form[l], fg);
                cd.H[o] = h[l]; cd.Form[o] = form[l]; cd.Level[o] = lvl[l]; cd.Flags[o] = fg; cd.Capa[o] = a; cd.Fondo[o] = f;
                int i = i0 + x, j = j0 + y; int dome = 0; foreach (var oc in Outcrops) dome += DomeAt(oc, i, j);
                cd.Techo[o] = dome > 0 ? h[l] - dome : a == Sub.Roca ? h[l] : h[l] - capaU;
            }
        return cd;
    }

    /// <summary>Number of fields that differ between a regenerated chunk and the full generation.</summary>
    public int CompareChunk(int c, ChunkData cd)
    {
        int ci = c % CW, cj = c / CW, diff = 0;
        for (int y = 0; y < Chunk; y++)
            for (int x = 0; x < Chunk; x++)
            {
                int k = (cj * Chunk + y) * W + ci * Chunk + x, o = y * Chunk + x;
                if (H[k] != cd.H[o]) diff++; if (Form[k] != cd.Form[o]) diff++; if (Level[k] != cd.Level[o]) diff++;
                if (Flags[k] != cd.Flags[o]) diff++; if (Capa[k] != cd.Capa[o]) diff++; if (Fondo[k] != cd.Fondo[o]) diff++; if (TechoFondo[k] != cd.Techo[o]) diff++;
            }
        return diff;
    }
}
