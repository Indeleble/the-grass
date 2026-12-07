// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6b ¿cumplen D3, D6, D7, D8, D11 y D12 de ADR-0014 los criterios 3 a 6 y el reparto 2+1+1? / Fecha: 2026-12-06
// Immutable copy of a field window of the route grid (ADR-0014 D11): slowness, walls, road and the walking height.
// The height is copied too: the step cost needs the slope (the 7 B/cell of D3 do not hold it; it comes from the terrain grid).
namespace Rutas;

public sealed class WindowCopy
{
    public readonly int X0, Y0, FW, FH, GW, MaxS; readonly long[] K; readonly int[] Tob;
    readonly ushort[] slow; readonly byte[] wall, road; readonly int[] h;
    public long Bytes => (long)FW * FH * 8;

    public WindowCopy(Nav g, int dest, int radiusCells)
    {
        int dx = dest % g.W, dy = dest / g.W; GW = g.W; MaxS = g.MaxS; K = g.K; Tob = g.TobInv;
        X0 = Math.Max(0, dx - radiusCells); Y0 = Math.Max(0, dy - radiusCells);
        FW = Math.Min(g.W, dx + radiusCells + 1) - X0; FH = Math.Min(g.W, dy + radiusCells + 1) - Y0;
        int n = FW * FH; slow = new ushort[n]; wall = new byte[n]; road = new byte[n]; h = new int[n];
        for (int y = 0; y < FH; y++)
        {
            int src = (Y0 + y) * g.W + X0, dst = y * FW;
            Array.Copy(g.Slow, src, slow, dst, FW); Array.Copy(g.Wall, src, wall, dst, FW);
            Array.Copy(g.Road, src, road, dst, FW); Array.Copy(g.H, src, h, dst, FW);
        }
    }

    public bool Contains(int cell) { int x = cell % GW - X0, y = cell / GW - Y0; return (uint)x < (uint)FW && (uint)y < (uint)FH; }

    /// <summary>Same as Nav.Step on window-local coordinates; neighbours outside the window do not exist.</summary>
    public int Step(int x, int y, int d)
    {
        int nx = x + Nav.DX[d], ny = y + Nav.DY[d];
        if ((uint)nx >= (uint)FW || (uint)ny >= (uint)FH) return 0;
        int c = y * FW + x, n = ny * FW + nx; int s = slow[n]; if (s == 0) return 0;
        int sp;
        if ((d & 1) == 0)
        {
            switch (d)
            {
                case 0: if ((wall[c] & 1) != 0) return 0; break;
                case 4: if ((wall[n] & 1) != 0) return 0; break;
                case 2: if ((wall[c] & 2) != 0) return 0; break;
                default: if ((wall[n] & 2) != 0) return 0; break;
            }
            sp = (h[n] - h[c]) / 20;
        }
        else
        {
            int a = Math.Min(y, ny) * FW + Math.Min(x, nx);
            if ((wall[a] & 3) != 0 || (wall[a + FW] & 1) != 0 || (wall[a + 1] & 2) != 0) return 0;
            sp = (h[n] - h[c]) * 100 / 2828;
        }
        if (sp > MaxS || sp < -MaxS)
        {
            if (road[c] == 0 || road[n] == 0) return 0;
            sp = Math.Clamp(sp, -1000, 1000);
        }
        return (int)((K[d & 1] * s * Tob[sp + 1000]) >> 20);
    }
}
