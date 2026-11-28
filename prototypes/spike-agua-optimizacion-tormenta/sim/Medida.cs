// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using System.Diagnostics;

namespace Base;

public sealed record Medida(string Nombre, int Repeticiones, double MedianaMs, double MaximoMs, double MinimoMs, long BytesAsignados)
{
    public override string ToString() =>
        $"{Nombre}: median_ms={Registro.F(MedianaMs, "0.000")} max_ms={Registro.F(MaximoMs, "0.000")} min_ms={Registro.F(MinimoMs, "0.000")} reps={Repeticiones} alloc_kb={BytesAsignados / 1024}";
}

/// <summary>Warm-up + repetitions + median/max. The median is the figure to report; the max shows the worst frame.</summary>
public static class Banco
{
    public static Medida Medir(string nombre, Action accion, int calentamiento = 3, int repeticiones = 10)
    {
        for (int i = 0; i < calentamiento; i++) accion();
        var muestras = new List<double>(repeticiones);
        long alloc0 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < repeticiones; i++)
        {
            var t0 = Stopwatch.GetTimestamp();
            accion();
            muestras.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
        }
        long alloc = GC.GetAllocatedBytesForCurrentThread() - alloc0;
        return new Medida(nombre, repeticiones, Mediana(muestras), muestras.Max(), muestras.Min(), alloc / Math.Max(1, repeticiones));
    }

    public static double Mediana(List<double> v)
    {
        if (v.Count == 0) return 0;
        var s = v.OrderBy(x => x).ToList();
        return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) * 0.5;
    }
}
