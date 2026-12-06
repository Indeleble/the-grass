namespace Base;
public static class Dbg
{
    public static void Scarp(Gen.World w, Registro log)
    {
        double t20 = Gen.DetMath.TanDeg(20); int shown = 0; var hist = new Dictionary<string, int>();
        for (int k = 0; k < w.N && shown < 2000; k++)
        {
            if (w.Form[k] != (byte)Gen.F.Escarpe || (w.Flags[k] & (byte)Gen.Fl.Corregida) != 0) continue;
            for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue; int i = k % w.W + di, j = k / w.W + dj; if ((uint)i >= (uint)w.W || (uint)j >= (uint)w.W) continue;
                    int n = j * w.W + i; if (w.Form[n] != (byte)Gen.F.Escarpe || w.Level[n] != w.Level[k] || (w.Flags[n] & (byte)Gen.Fl.Corregida) != 0) continue;
                    double d = (di != 0 && dj != 0 ? 2.828427 : 2) * 1e4;
                    if (Math.Abs(w.H[n] - w.H[k]) > d * t20)
                    {
                        var pr = Gen.Checks.ProjCell(w, k); var pn = Gen.Checks.ProjCell(w, n);
                        string key = $"lv{w.Level[k]} side={(pr.S >= 0 ? 1 : -1) * w.Ax.OuterSign} dtApex={(int)(Math.Abs(pr.T - w.TApex) / 100) * 100} dT={(int)Math.Abs(pr.T - pn.T)} edge={(k % w.W < 3 || k / w.W < 3 || k % w.W > w.W - 4 || k / w.W > w.W - 4)}";
                        hist[key] = hist.GetValueOrDefault(key) + 1; shown++;
                    }
                }
        }
        foreach (var kv in hist.OrderByDescending(k => k.Value).Take(15)) log.Line($"{kv.Key}: {kv.Value}");
    }
}
