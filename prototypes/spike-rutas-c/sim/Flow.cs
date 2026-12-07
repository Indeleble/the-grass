// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-02
// Option D: flow field (cost and direction per cell) around a shared destination, in a window of radius R.
namespace Rutas;

public sealed class Field
{
    public int X0, Y0, FW, FH, Dest; public bool To; public int[] Gc = []; public byte[] Dir = []; public long Settled;
    public long Bytes => Gc.Length * 5L;

    /// <summary>to = true: cost from every cell TO dest (reverse relaxation). to = false: cost FROM dest to every cell.</summary>
    public static Field Build(Nav g, int dest, int radiusCells, bool to, Heap q)
    {
        int W = g.W; int dx = dest % W, dy = dest / W;
        var f = new Field { Dest = dest, To = to };
        f.X0 = Math.Max(0, dx - radiusCells); f.Y0 = Math.Max(0, dy - radiusCells);
        f.FW = Math.Min(W, dx + radiusCells + 1) - f.X0; f.FH = Math.Min(W, dy + radiusCells + 1) - f.Y0;
        f.Gc = new int[f.FW * f.FH]; f.Dir = new byte[f.FW * f.FH]; Array.Fill(f.Gc, int.MaxValue);
        q.Clear(); int li0 = (dy - f.Y0) * f.FW + (dx - f.X0); f.Gc[li0] = 0; f.Dir[li0] = 255; q.Push((uint)li0);
        while (q.Count > 0)
        {
            ulong key = q.Pop(); int li = (int)(key & 0xFFFFFF); int gc = f.Gc[li];
            if ((long)(key >> 24) != gc) continue;
            f.Settled++;
            int lx = li % f.FW, ly = li / f.FW, x = lx + f.X0, y = ly + f.Y0, c = y * W + x;
            for (int d = 0; d < 8; d++)
            {
                int nlx = lx + Nav.DX[d], nly = ly + Nav.DY[d];
                if ((uint)nlx >= (uint)f.FW || (uint)nly >= (uint)f.FH) continue;
                int cost; byte dir;
                if (to) { int back = (d + 4) & 7; cost = g.Step(c + g.Off[d], x + Nav.DX[d], y + Nav.DY[d], back); dir = (byte)back; }
                else { cost = g.Step(c, x, y, d); dir = (byte)d; }
                if (cost == 0) continue;
                int ni = nly * f.FW + nlx; int ng = gc + cost;
                if (ng < f.Gc[ni]) { f.Gc[ni] = ng; f.Dir[ni] = dir; q.Push(((ulong)ng << 24) | (uint)ni); }
            }
        }
        return f;
    }

    /// <summary>Cost between cell c and the destination, or -1 if c is outside the window or unreachable inside it.</summary>
    public int Cost(Nav g, int c)
    {
        int lx = c % g.W - X0, ly = c / g.W - Y0;
        if ((uint)lx >= (uint)FW || (uint)ly >= (uint)FH) return -1;
        int v = Gc[ly * FW + lx]; return v == int.MaxValue ? -1 : v;
    }

    /// <summary>SP-6b (D11): builds the field from an immutable copy of its window, never from the live grid.</summary>
    public static Field? BuildFromCopy(WindowCopy w, int dest, bool to, Heap q, Func<bool>? stop = null)
    {
        var f = new Field { Dest = dest, To = to, X0 = w.X0, Y0 = w.Y0, FW = w.FW, FH = w.FH };
        f.Gc = new int[f.FW * f.FH]; f.Dir = new byte[f.FW * f.FH]; Array.Fill(f.Gc, int.MaxValue);
        int dx = dest % w.GW, dy = dest / w.GW;
        q.Clear(); int li0 = (dy - f.Y0) * f.FW + (dx - f.X0); f.Gc[li0] = 0; f.Dir[li0] = 255; q.Push((uint)li0);
        while (q.Count > 0)
        {
            ulong key = q.Pop(); int li = (int)(key & 0xFFFFFF); int gc = f.Gc[li];
            if ((long)(key >> 24) != gc) continue;
            f.Settled++;
            if (stop != null && (f.Settled & 4095) == 0 && stop()) return null;   // discarded: the field went back to pending
            int lx = li % f.FW, ly = li / f.FW;
            for (int d = 0; d < 8; d++)
            {
                int nlx = lx + Nav.DX[d], nly = ly + Nav.DY[d];
                if ((uint)nlx >= (uint)f.FW || (uint)nly >= (uint)f.FH) continue;
                int cost; byte dir;
                if (to) { int back = (d + 4) & 7; cost = w.Step(nlx, nly, back); dir = (byte)back; }
                else { cost = w.Step(lx, ly, d); dir = (byte)d; }
                if (cost == 0) continue;
                int ni = nly * f.FW + nlx; int ng = gc + cost;
                if (ng < f.Gc[ni]) { f.Gc[ni] = ng; f.Dir[ni] = dir; q.Push(((ulong)ng << 24) | (uint)ni); }
            }
        }
        return f;
    }

    public bool SameAs(Field o) => X0 == o.X0 && Y0 == o.Y0 && FW == o.FW && FH == o.FH && Gc.AsSpan().SequenceEqual(o.Gc) && Dir.AsSpan().SequenceEqual(o.Dir);

    /// <summary>Writes the cells of the route (origin first) into path.</summary>
    public void Extract(Nav g, int c, List<int> path)
    {
        path.Clear(); int W = g.W;
        if (To) { while (c != Dest) { path.Add(c); c += g.Off[Dir[(c / W - Y0) * FW + (c % W - X0)]]; } path.Add(Dest); }
        else { while (c != Dest) { path.Add(c); c -= g.Off[Dir[(c / W - Y0) * FW + (c % W - X0)]]; } path.Add(Dest); path.Reverse(); }
    }
}
