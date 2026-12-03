// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// The whole closed list of measurements M1-M8 and M11, identical in the console, the editor run and the export.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using TheGrass.ModApi;

namespace SpikeModHost;

public static class Bateria
{
    public static void Ejecutar(Parametros p, string dirMods, string dirDatos, bool incluirBucle, Informe inf)
    {
        inf.Anotar("runtime", System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
        inf.Anotar("ctx.anfitrion", Cargador.Ctx(typeof(Bateria).Assembly));
        inf.Anotar("ctx.modapi_anfitrion", Cargador.Ctx(typeof(IMod).Assembly));
        inf.Anotar("ctx.default_tiene_modapi", AssemblyLoadContext.Default.Assemblies.Any(a => a.GetName().Name == "TheGrass.ModApi"));
        inf.Anotar("anfitrion.shareddep", SharedDep.Info.Version());

        var manifiestos = Directory.GetDirectories(dirMods).OrderBy(d => d, StringComparer.Ordinal)
            .ToDictionary(d => Path.GetFileName(d), Manifiesto.Leer);
        string Dir(string id) => Path.Combine(dirMods, id);

        // M1 and M3: every load context, first the isolated ones (LoadFrom pollutes the default context).
        foreach (var modo in new[] { Modo.AlcColeccionable, Modo.AlcNulo, Modo.LoadFile, Modo.LoadFrom })
            foreach (var id in new[] { "ok", "dep2" })
            {
                var c = Cargador.Cargar(Dir(id), manifiestos[id], modo);
                var clave = id == "ok" ? $"M1.{modo}.ok" : $"M3.{modo}.dep2";
                inf.Anotar(clave, $"carga={(c.Instancia is null ? "no" : "si")}; {c.Diagnostico}; {UnPaso(c)}");
            }

        inf.Anotar("M2.AlcColeccionable.descarga", Descarga(Dir("ok"), manifiestos["ok"], p));
        Fase4YComandos(Dir, manifiestos, p, inf);
        Tiempos(Dir, manifiestos, p, inf, out var medianaLentoMs);
        if (incluirBucle) Corte(Dir, manifiestos, p, inf);
        Determinismo(Dir, manifiestos, p, inf, medianaLentoMs);
        Datos.Ejecutar(dirDatos, dirMods, inf);
    }

    static string UnPaso(ModCargado c)
    {
        if (c.Instancia is null) return "paso=-";
        try
        {
            var a = new Anfitrion();
            a.Registrar(c.Id, c.Instancia);
            var ll = a.Fase4(1);
            return $"paso: cola=[{string.Join(",", a.Cola.Select(x => x.Comando.Type))}] fallo={ll[0].Fallo ?? "-"}";
        }
        catch (Exception e) { return "paso_error=" + Informe.Breve(e); }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference CargarUsarYDescargar(string dir, Manifiesto m, int pasos)
    {
        var c = Cargador.Cargar(dir, m, Modo.AlcColeccionable);
        var a = new Anfitrion();
        a.Registrar(c.Id, c.Instancia!);
        for (var d = 1; d <= pasos; d++) a.Fase4(d);
        var debil = new WeakReference(c.Contexto);
        c.Contexto!.Unload();
        return debil;
    }

    static string Descarga(string dir, Manifiesto m, Parametros p)
    {
        try
        {
            var debil = CargarUsarYDescargar(dir, m, p.Pasos);
            var pasadas = 0;
            while (debil.IsAlive && pasadas < p.GcMaxPasadas)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                pasadas++;
            }
            return $"descargado={(debil.IsAlive ? "no" : "si")}; pasadas_gc={pasadas}";
        }
        catch (Exception e) { return "error=" + Informe.Breve(e); }
    }

    static Anfitrion Con(Func<string, string> dir, Dictionary<string, Manifiesto> ms, params string[] ids)
    {
        var a = new Anfitrion();
        foreach (var id in ids)
        {
            var c = Cargador.Cargar(dir(id), ms[id], Modo.AlcColeccionable);
            a.Registrar(id, c.Instancia ?? throw new InvalidOperationException($"{id}: {c.Diagnostico}"));
        }
        return a;
    }

    static void Fase4YComandos(Func<string, string> dir, Dictionary<string, Manifiesto> ms, Parametros p, Informe inf)
    {
        var a = Con(dir, ms, "ok");
        for (var d = 1; d <= p.Pasos; d++) a.Fase4(d);
        inf.Anotar("M4.cola", string.Join(" | ", a.Cola.Select(x =>
            $"{x.Emisor}:{x.Comando.Type}({string.Join(",", x.Comando.Args.Select(kv => $"{kv.Key}={kv.Value}"))})")));

        var b = Con(dir, ms, "falla", "ok");
        var fallos = new List<string>();
        for (var d = 1; d <= p.Pasos; d++) fallos.AddRange(b.Fase4(d).Where(l => l.Fallo is not null).Select(l => l.Fallo!));
        inf.Anotar("M5.cola_emisores", string.Join(",", b.Cola.Select(x => x.Emisor)));
        inf.Anotar("M5.avisos", string.Join(" | ", b.Avisos));
        inf.Anotar("M5.anfitrion_sigue", "si");
    }

    static void Tiempos(Func<string, string> dir, Dictionary<string, Manifiesto> ms, Parametros p, Informe inf, out double medianaLentoMs)
    {
        medianaLentoMs = 0;
        foreach (var id in new[] { "ok", "lento" })
        {
            var a = Con(dir, ms, id);
            for (var i = 0; i < p.Calentamiento; i++) a.Fase4(i);
            var us = Enumerable.Range(0, p.LlamadasTiempo).Select(i => a.Fase4(i)[0].Microsegundos).Order().ToArray();
            var mediana = us[us.Length / 2];
            if (id == "lento") medianaLentoMs = mediana / 1000;
            inf.Anotar($"M6.{id}.us", $"mediana={mediana:F1}; max={us[^1]:F1}; n={us.Length}");
        }
    }

    // M7: T2 (thread + Join + Abort) on a never-ending mod, T3 (operation budget) on the slow one.
    static void Corte(Func<string, string> dir, Dictionary<string, Manifiesto> ms, Parametros p, Informe inf)
    {
        var a = Con(dir, ms, "bucle");
        var hilo = new Thread(() => a.Fase4(1)) { IsBackground = true };
        hilo.Start();
        var aTiempo = hilo.Join(p.JoinMs);
        string abort;
        try
        {
#pragma warning disable SYSLIB0006
            hilo.Abort();
#pragma warning restore SYSLIB0006
            abort = "sin excepción";
        }
        catch (Exception e) { abort = e.GetType().Name; }
        hilo.Interrupt();
        Thread.Sleep(p.JoinMs);
        inf.Anotar("M7.T2.bucle", $"join_a_tiempo={(aTiempo ? "si" : "no")}; abort={abort}; vivo_tras_abort_e_interrupt={(hilo.IsAlive ? "si" : "no")}");

        var b = Con(dir, ms, "lento");
        b.PresupuestoOperaciones = p.PresupuestoOperaciones;
        var ll = b.Fase4(1);
        inf.Anotar("M7.T3.lento", $"fallo={ll[0].Fallo ?? "-"}; cola={b.Cola.Count}; us={ll[0].Microsegundos:F0}");
    }

    // M8: same work near the limit, several passes; deterministic means the same count every pass.
    static void Determinismo(Func<string, string> dir, Dictionary<string, Manifiesto> ms, Parametros p, Informe inf, double medianaMs)
    {
        var porReloj = new List<int>();
        var porOps = new List<int>();
        for (var pasada = 0; pasada < p.Pasadas; pasada++)
        {
            var a = Con(dir, ms, "lento");
            a.PresupuestoMs = medianaMs;
            porReloj.Add(Enumerable.Range(0, p.LlamadasTiempo).Count(i => a.Fase4(i)[0].Fallo is not null));
            var b = Con(dir, ms, "lento");
            b.PresupuestoOperaciones = p.PresupuestoOperaciones;
            porOps.Add(Enumerable.Range(0, p.LlamadasTiempo).Count(i => b.Fase4(i)[0].Fallo is not null));
        }
        inf.Anotar("M8.T1.reloj.cortadas_por_pasada", $"[{string.Join(",", porReloj)}] de {p.LlamadasTiempo}; limite_ms={medianaMs:F3}");
        inf.Anotar("M8.T3.operaciones.cortadas_por_pasada", $"[{string.Join(",", porOps)}] de {p.LlamadasTiempo}; limite_ops={p.PresupuestoOperaciones}");
    }
}
