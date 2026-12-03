// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) canales de cara y obras hidráulicas en el solver / Fecha: 2026-12-03
// Chains of cells for a straight trace (ADR-0016 E2): 4-connected (the corner is entered through the cell whose centre is nearer to
// the segment; tie: lower index) or 8-connected (option D: the diagonal step is emitted instead of the two faces).
namespace Canales;

public static class Trazado
{
    /// <summary>Cells from (x0,y0) to (x1,y1) (x1 ≥ x0, y1 ≥ y0), following the segment between the cell centres.</summary>
    public static List<(int x, int y)> Chain(int x0, int y0, int x1, int y1, bool diagonal, int nx)
    {
        var c = new List<(int, int)> { (x0, y0) };
        double dx = x1 - x0, dy = y1 - y0, len = Math.Sqrt(dx * dx + dy * dy);
        double Dist(int x, int y) => Math.Abs((x - x0) * dy - (y - y0) * dx) / len;
        int cx = x0, cy = y0;
        while (cx != x1 || cy != y1)
        {
            var cand = new List<(int x, int y)>();
            if (cx < x1) cand.Add((cx + 1, cy));
            if (cy < y1) cand.Add((cx, cy + 1));
            if (diagonal && cx < x1 && cy < y1) cand.Add((cx + 1, cy + 1));
            (int x, int y) best = cand[0]; double bd = Dist(best.x, best.y);
            foreach (var p in cand.Skip(1))
            {
                double d = Dist(p.x, p.y);
                // the diagonal wins a tie (it is the step that stays on the segment); otherwise the lower index
                bool diagP = p.x != cx && p.y != cy, diagB = best.x != cx && best.y != cy;
                if (d < bd - 1e-9 || (Math.Abs(d - bd) <= 1e-9 && (diagP && !diagB || (diagP == diagB && p.y * nx + p.x < best.y * nx + best.x)))) { best = p; bd = d; }
            }
            c.Add(best); cx = best.x; cy = best.y;
        }
        return c;
    }

    /// <summary>Link from a to b in a chain: (owner cell, link d) with the owner being the cell that stores it (ADR-0008: E and S).</summary>
    public static (int owner, int d) LinkOf((int x, int y) a, (int x, int y) b, int nx)
    {
        int ddx = b.x - a.x, ddy = b.y - a.y;
        if (ddy == 0) return ddx > 0 ? (a.y * nx + a.x, 0) : (b.y * nx + b.x, 0);
        if (ddx == 0) return ddy > 0 ? (a.y * nx + a.x, 1) : (b.y * nx + b.x, 1);
        if (ddx == ddy) return ddx > 0 ? (a.y * nx + a.x, 2) : (b.y * nx + b.x, 2);
        return ddy > 0 ? (a.y * nx + a.x, 3) : (b.y * nx + b.x, 3);
    }
}
