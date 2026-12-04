// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) canales de cara y obras hidráulicas en el solver / Fecha: 2026-12-03
// Parameters (loaded from canales.params.json), logger, seeded RNG and FNV hash. Shared by the console twin and the Godot bench.
using System.Globalization;
using System.Text.Json;

namespace Canales;

public sealed class AguaP
{
    public float g { get; set; } public float manning_n { get; set; } public float alfa_cfl { get; set; }
    public float dt_min_s { get; set; } public float dt_max_s { get; set; } public float profundidad_min_flujo_m { get; set; }
    public float margen_cfl_relativo { get; set; } public float margen_cfl_m { get; set; } public float paso_mundo_s { get; set; }
    public float unidad_agua_l { get; set; } public int retardo_r { get; set; }
    public double UnitM3 => unidad_agua_l / 1000.0;

    /// <summary>Substeps of one world step from the lagged deepest flow depth (ADR-0001 §4), with the shortest gradient length lmin.</summary>
    public int Substeps(float lmin, float hmax, float alphaScale = 1f)
    {
        float h = MathF.Max(hmax * (1f + margen_cfl_relativo) + margen_cfl_m, 0.02f);
        float a = alphaScale == 1f ? alfa_cfl : alfa_cfl * alphaScale; // S-7f Rα
        float dt = Math.Clamp(a * lmin / MathF.Sqrt(g * h), dt_min_s, dt_max_s);
        return Math.Max(1, (int)MathF.Ceiling(paso_mundo_s / dt));
    }

    /// <summary>S-7f CV: substeps so that the lagged max wave speed c (with the relative margin) keeps Courant ≤ α on length l.</summary>
    public int SubstepsSpeed(float l, float c)
    {
        if (c <= 0f) return 1;
        float dt = Math.Clamp(alfa_cfl * l / (c * (1f + margen_cfl_relativo)), dt_min_s, dt_max_s);
        return Math.Max(1, (int)MathF.Ceiling(paso_mundo_s / dt));
    }
}

public sealed class LineaP { public float h_rio_m { get; set; } public float largo_m { get; set; } public float margen_m { get; set; } public float pendiente_acequia { get; set; } public float pendiente_campo { get; set; } public float profundidad_zanja_m { get; set; } public float[] anchos_m { get; set; } = []; public float[] caudales_m3s { get; set; } = []; public float horas { get; set; } public float[] controles_m { get; set; } = []; public float banda_control_m { get; set; } public float celda_ref_m { get; set; } public float celda_m { get; set; } }
public sealed class ConductoP { public int lado_embalse_celdas { get; set; } public int largo_aguas_abajo_celdas { get; set; } public float altura_muro_m { get; set; } public float lamina_inicial_m { get; set; } public float ancho_m { get; set; } public float altura_conducto_m { get; set; } public float[] ranuras_frac { get; set; } = []; public float cota_aguas_abajo_m { get; set; } public float pendiente_aguas_abajo { get; set; } public float profundidad_zanja_m { get; set; } public float horas { get; set; } public float[] cd { get; set; } = []; public float perdida_k { get; set; } }
public sealed class CompuertaP { public float largo_m { get; set; } public float ancho_m { get; set; } public float y_acequia_m { get; set; } public float x_compuerta_m { get; set; } public float x_control_m { get; set; } public float ancho_canal_m { get; set; } public float caudal_m3s { get; set; } public float[] aperturas { get; set; } = []; public int pasos_por_fase { get; set; } }
public sealed class FuentesP { public int celdas { get; set; } public int pasos { get; set; } public ulong semilla { get; set; } public int agua_inicial_max { get; set; } public int lluvia_max { get; set; } public int pedidos_colonos_por_paso { get; set; } public int pedido_colono_max { get; set; } public int pedidos_riego_por_paso { get; set; } public int pedido_riego_max { get; set; } public int shadufs { get; set; } public int pedido_shaduf_max { get; set; } public int[] entradas_coste { get; set; } = []; }
public sealed class PozosP { public int dias { get; set; } public ulong semilla { get; set; } public long v_max { get; set; } public double v_inicial_frac { get; set; } public long recarga_max_dia { get; set; } public double k_descarga { get; set; } public int pozos { get; set; } public long pedido_max_dia { get; set; } public double seco_frac { get; set; } public double histeresis_frac { get; set; } }
public sealed class CosteP { public int lado_celdas { get; set; } public int[] acequias { get; set; } = []; public int celdas_por_acequia { get; set; } public float lamina_m { get; set; } public float dt_s { get; set; } public int calentamiento { get; set; } public int subpasos { get; set; } public int pasadas { get; set; } public ulong semilla { get; set; } }

public sealed class Cfg
{
    public AguaP agua { get; set; } = new(); public LineaP linea { get; set; } = new(); public ConductoP conducto { get; set; } = new();
    public CompuertaP compuerta { get; set; } = new(); public FuentesP fuentes { get; set; } = new(); public PozosP pozos { get; set; } = new(); public CosteP coste { get; set; } = new(); public GateP gate { get; set; } = new();
    public static Cfg Load(string path) => JsonSerializer.Deserialize<Cfg>(File.ReadAllText(path)) ?? throw new InvalidOperationException(path);
}

/// <summary>Writes every line to the console and to resultados/&lt;name&gt;.txt.</summary>
public sealed class Log : IDisposable
{
    private readonly StreamWriter? _w; private readonly Action<string>? _sink;
    public Log(string? path, Action<string>? sink = null) { _sink = sink; if (!string.IsNullOrEmpty(path)) _w = new StreamWriter(path, false); }
    public void Line(string s) { if (_sink != null) _sink(s); else Console.WriteLine(s); _w?.WriteLine(s); _w?.Flush(); }
    public static string F(double v, string f = "0.###") => v.ToString(f, CultureInfo.InvariantCulture);
    public void Dispose() => _w?.Dispose();
}

/// <summary>SplitMix64: seeded, injected, no global Random (CLAUDE.md).</summary>
public sealed class Rng
{
    private ulong _s; public Rng(ulong seed) { _s = seed; }
    public ulong Next() { ulong z = (_s += 0x9E3779B97F4A7C15UL); z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return z ^ (z >> 31); }
    public int Int(int n) => (int)(Next() % (ulong)n);
    public double Unit() => (Next() >> 11) * (1.0 / (1UL << 53));
}

public static class Fnv
{
    public const ulong Seed = 14695981039346656037UL;
    public static ulong Add<T>(ulong h, ReadOnlySpan<T> a) where T : struct
    {
        foreach (byte b in System.Runtime.InteropServices.MemoryMarshal.AsBytes(a)) { h ^= b; h *= 1099511628211UL; }
        return h;
    }
    public static ulong Add<T>(ulong h, T[] a) where T : struct => Add(h, (ReadOnlySpan<T>)a);
}
