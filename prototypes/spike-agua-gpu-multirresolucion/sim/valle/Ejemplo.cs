// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using Base.Valle;

namespace Base;

/// <summary>Example experiment: generates the valley, checks determinism (two generations, same hash), checks the bed is monotone, times it.</summary>
public static class Ejemplo
{
    public static void Valle(Args a, Registro log)
    {
        var p = Json.Load<ValleParams>(Json.Path_(a, "valle", "valle.params.json"));
        float size = (float)a.Dbl("size-m", 2000), cell = (float)a.Dbl("cell", 2);
        uint seed = a.UInt("seed", 1);
        int threads = a.Int("threads", 0);

        Terrain t = null!;
        var m = Banco.Medir("generate", () => t = new Terrain(size, cell, seed, p, threads), a.Int("warmup", 2), a.Int("reps", 5));
        log.Line(m.ToString());
        string h1 = Hash.Of(t.Z), h2 = Hash.Of(new Terrain(size, cell, seed, p, 1).Z);
        log.Line($"cells={(long)t.Nx * t.Ny} hash={h1} hash_1thread={h2} deterministic={h1 == h2}");
        log.Line($"bed_monotone={BedIsMonotone(t)}");
    }

    private static bool BedIsMonotone(Terrain t)
    {
        float prev = float.MaxValue;
        for (int x = 0; x < t.Nx; x++)
        {
            int y = Math.Clamp((int)(t.CentreY[x] / t.Cell), 0, t.Ny - 1);
            float z = t.Z[(long)y * t.Nx + x];
            if (t.IsChannel(x, y) && z > prev + 1e-4f) return false;
            if (t.IsChannel(x, y)) prev = z;
        }
        return true;
    }
}
