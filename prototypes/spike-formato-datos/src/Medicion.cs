// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
// Tanda cerrada de medidas M2–M9 de la ficha docs/30-investigacion/spike-formato-datos.md.
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SpikeFormatoDatos;

public sealed class Medicion(string raiz, TextWriter o)
{
    readonly ILector json = new LectorJsonc(), toml = new LectorToml();
    readonly Esquema esqRecursos = Esquema.Cargar(Path.Combine(raiz, "esquemas", "recursos.schema.json"));
    readonly Esquema esqCampamento = Esquema.Cargar(Path.Combine(raiz, "esquemas", "campamento.schema.json"));
    string R(params string[] p) => Path.Combine([raiz, .. p]);

    public void Todo()
    {
        o.WriteLine($"SP-5 medida · {DateTime.Now:yyyy-MM-dd HH:mm} · .NET {Environment.Version} · {Environment.OSVersion}");
        M2(); M3yM4(); M5(); M6(); M7(); M8(); M9();
    }

    public void SoloHash()
    {
        foreach (var (n, h) in Hashes()) o.WriteLine($"{n} {h}");
    }

    void M2()
    {
        o.WriteLine("\n== M2 tamaño del archivo real (sin comentarios ni líneas vacías)");
        foreach (var (f, com) in new[] { (R("datos", "json", "recursos.jsonc"), "//"), (R("datos", "toml", "recursos.toml"), "#") })
        {
            var lineas = File.ReadAllLines(f).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith(com)).ToList();
            var sinComentario = lineas.Select(l => l.Split(" " + com)[0].TrimEnd()).ToList();
            o.WriteLine($"{Path.GetFileName(f)}: {sinComentario.Count} líneas, {sinComentario.Sum(l => l.Length)} caracteres");
        }
    }

    void M3yM4()
    {
        o.WriteLine("\n== M3/M4 casos de error (A = JSONC+esquema, B = JSONC tipado BCL, C = TOML+esquema)");
        var gen = R("casos", "generados");
        Directory.CreateDirectory(gen);
        var casos = JsonNode.Parse(File.ReadAllText(R("casos", "casos.jsonc")), documentOptions: LectorJsonc.Opciones)!.AsArray();
        foreach (var c in casos.Where(c => (string)c!["esperado"]! != "v1"))
        {
            var nombre = (string)c!["caso"]!;
            var esperado = (string)c["esperado"]!;
            var fj = Generar(c, "json", gen, nombre);
            var ft = Generar(c, "toml", gen, nombre);
            o.WriteLine($"\n-- {nombre} (esperado: {(esperado.Length == 0 ? "línea" : esperado)})");
            Informar("A", Cargador.ConEsquema<ArchivoRecursos>(json, fj, esqRecursos, Reglas.Recursos).Errores, esperado);
            Informar("B", Cargador.RecursosTipado(fj).Errores, esperado);
            Informar("C", Cargador.ConEsquema<ArchivoRecursos>(toml, ft, esqRecursos, Reglas.Recursos).Errores, esperado);
        }
    }

    void Informar(string opcion, List<ErrorDatos> errores, string esperado)
    {
        bool localizado = esperado switch
        {
            "" => errores.Any(e => e.Linea is not null),
            "*3" => errores.Count >= 3,
            _ => errores.Any(e => e.Clave.Contains(esperado, StringComparison.Ordinal) || e.Motivo.Contains(esperado.Split('.').Last(), StringComparison.Ordinal) && e.Clave.Contains(esperado.Split('.')[0], StringComparison.Ordinal)),
        };
        o.WriteLine($"  {opcion}: {errores.Count} error(es) · {(localizado ? "LOCALIZADO" : "NO LOCALIZADO")}");
        foreach (var e in errores) o.WriteLine($"     {e}");
    }

    string Generar(JsonNode caso, string formato, string dir, string nombre)
    {
        var origen = formato == "json" ? R("datos", "json", "recursos.jsonc") : R("datos", "toml", "recursos.toml");
        var texto = File.ReadAllText(origen);
        foreach (var par in caso[formato]!.AsArray())
        {
            var (buscar, poner) = ((string)par![0]!, (string)par[1]!);
            if (!texto.Contains(buscar, StringComparison.Ordinal)) throw new InvalidOperationException($"{nombre}/{formato}: no está «{buscar}»");
            texto = texto.Replace(buscar, poner, StringComparison.Ordinal);
        }
        var destino = Path.Combine(dir, nombre + Path.GetExtension(origen));
        File.WriteAllText(destino, texto);
        return destino;
    }

    void M5()
    {
        o.WriteLine("\n== M5 migración v1 -> v2");
        var caso = JsonNode.Parse(File.ReadAllText(R("casos", "casos.jsonc")), documentOptions: LectorJsonc.Opciones)!.AsArray()
            .First(c => (string)c!["esperado"]! == "v1")!;
        var gen = R("casos", "generados");
        foreach (var (n, lector, fmt, base_) in new[] { ("A", json, "json", R("datos", "json", "recursos.jsonc")), ("C", toml, "toml", R("datos", "toml", "recursos.toml")) })
        {
            var v1 = Generar(caso, fmt, gen, "M5-version-1");
            var sin = Cargador.ConEsquema<ArchivoRecursos>(lector, v1, esqRecursos, Reglas.Recursos, migrar: false);
            var con = Cargador.ConEsquema<ArchivoRecursos>(lector, v1, esqRecursos, Reglas.Recursos);
            var v2 = Cargador.ConEsquema<ArchivoRecursos>(lector, base_, esqRecursos, Reglas.Recursos);
            o.WriteLine($"  {n}: sin migrar {sin.Errores.Count} errores (p. ej. {sin.Errores.FirstOrDefault()}) · migrado {con.Errores.Count} errores · hash v1 migrado {H(con.Modelo)} · hash v2 {H(v2.Modelo)} · iguales: {H(con.Modelo) == H(v2.Modelo)}");
        }
    }

    void M6()
    {
        o.WriteLine("\n== M6 capas: base + mod (añadir, sustituir, parchear)");
        foreach (var (n, lector, ext, fmt) in new[] { ("A", json, ".jsonc", "json"), ("C", toml, ".toml", "toml") })
        {
            var base_ = Cargador.ConEsquema<ArchivoRecursos>(lector, R("datos", fmt, "recursos" + ext), esqRecursos, Reglas.Recursos);
            foreach (var mod in new[] { "mod-prueba", "mod-erroneo" })
            {
                var reg = new RegistroRecursos(base_.Arbol!);
                var docMod = lector.Leer(R("mods", fmt, mod + ext));
                var errores = reg.AplicarMod(docMod.Raiz!);
                var compuesto = reg.Componer();
                var docComp = new Documento($"<compuesto tras {mod}>", compuesto, [], []);
                var errEsquema = esqRecursos.Validar(compuesto, docComp).Concat(Reglas.Recursos(compuesto, docComp))
                    .Select(e => $"{e} (origen: {Origen(reg, e.Clave)})");
                o.WriteLine($"  {n} {mod}: {reg.Entradas.Count} recursos");
                foreach (var e in errores.Concat(errEsquema)) o.WriteLine($"     ERROR {e}");
                if (mod == "mod-prueba")
                {
                    foreach (var id in new[] { "lena", "ceniza", "recurso_de_prueba", "madera" })
                        o.WriteLine($"     {id}: masa {reg.Entradas[id].Def["masa_por_unidad_kg"]} · origen {string.Join(" > ", reg.Entradas[id].Origen)}");
                    o.WriteLine($"     hash compuesto {H(compuesto.Deserialize<ArchivoRecursos>(Json.Opciones))}");
                }
            }
        }
    }

    static string Origen(RegistroRecursos reg, string clave)
    {
        var ini = clave.IndexOf('['); var fin = clave.IndexOf(']');
        return ini >= 0 && fin > ini && reg.Entradas.TryGetValue(clave[(ini + 1)..fin], out var e) ? string.Join(" > ", e.Origen) : "?";
    }

    void M7()
    {
        o.WriteLine("\n== M7 convención _mundo (sobre los esquemas; igual para A y C)");
        foreach (var f in new[] { R("esquemas", "recursos.schema.json"), R("esquemas", "campamento.schema.json"), R("esquemas", "pruebas", "campamento-mal.schema.json") })
        {
            var err = ConvencionMundo.Comprobar(Esquema.Cargar(f));
            o.WriteLine($"  {Path.GetFileName(f)}: {err.Count} violaciones");
            foreach (var e in err) o.WriteLine($"     {e}");
        }
        foreach (var (n, lector, ext, fmt) in new[] { ("A", json, ".jsonc", "json"), ("C", toml, ".toml", "toml") })
        {
            var c = Cargador.ConEsquema<ParametrosCampamento>(lector, R("datos", fmt, "campamento" + ext), esqCampamento);
            o.WriteLine($"  {n} campamento: {c.Errores.Count} errores · limite_lena_campamento_m3_mundo = {c.Modelo?.LimiteLenaCampamentoM3Mundo}");
        }
    }

    void M8()
    {
        o.WriteLine("\n== M8 hash del conjunto (recursos + campamento)");
        foreach (var (n, h) in Hashes()) o.WriteLine($"  {n}: {h}");
    }

    IEnumerable<(string, string)> Hashes()
    {
        var cj = Cargador.ConEsquema<ParametrosCampamento>(json, R("datos", "json", "campamento.jsonc"), esqCampamento).Modelo;
        var ct = Cargador.ConEsquema<ParametrosCampamento>(toml, R("datos", "toml", "campamento.toml"), esqCampamento).Modelo;
        yield return ("A", HashDatos.De(Cargador.ConEsquema<ArchivoRecursos>(json, R("datos", "json", "recursos.jsonc"), esqRecursos, Reglas.Recursos).Modelo!, cj));
        yield return ("B", HashDatos.De(Cargador.RecursosTipado(R("datos", "json", "recursos.jsonc")).Modelo!, cj));
        yield return ("C", HashDatos.De(Cargador.ConEsquema<ArchivoRecursos>(toml, R("datos", "toml", "recursos.toml"), esqRecursos, Reglas.Recursos).Modelo!, ct));
    }

    static string H(ArchivoRecursos? m) => m is null ? "—" : HashDatos.De(m, null);

    void M9()
    {
        o.WriteLine("\n== M9 tiempo de carga y validación (Release; 1 calentamiento + 3 pasadas; ms)");
        var real = Cargador.ConEsquema<ArchivoRecursos>(json, R("datos", "json", "recursos.jsonc"), esqRecursos, Reglas.Recursos).Modelo!;
        var dir = R("datos", "sintetico");
        Directory.CreateDirectory(dir);
        var sint = real with
        {
            Esquema = null,
            Recursos = Enumerable.Range(0, 1000).Select(i => real.Recursos[i % real.Recursos.Count] with { Id = $"{real.Recursos[i % real.Recursos.Count].Id}_{i:D4}" }).ToList(),
        };
        var escritura = new JsonSerializerOptions(Json.Opciones) { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        File.WriteAllText(Path.Combine(dir, "recursos-1000.jsonc"), JsonSerializer.Serialize(sint, escritura));
        File.WriteAllText(Path.Combine(dir, "recursos-1000.toml"), EscribirToml(sint));

        var cargas = new (string Nombre, Func<string, object?> Cargar, string Fmt, string Ext)[]
        {
            ("A", f => Cargador.ConEsquema<ArchivoRecursos>(json, f, esqRecursos, Reglas.Recursos).Modelo, "json", ".jsonc"),
            ("B", f => Cargador.RecursosTipado(f).Modelo, "json", ".jsonc"),
            ("C", f => Cargador.ConEsquema<ArchivoRecursos>(toml, f, esqRecursos, Reglas.Recursos).Modelo, "toml", ".toml"),
        };
        foreach (var (escala, ruta) in new[] { ("real (9)", (Func<string, string, string>)((fmt, ext) => R("datos", fmt, "recursos" + ext))), ("sintético (1000)", (fmt, ext) => Path.Combine(dir, "recursos-1000" + ext)) })
            foreach (var c in cargas)
            {
                var f = ruta(c.Fmt, c.Ext);
                if (c.Cargar(f) is null) { o.WriteLine($"  {c.Nombre} {escala}: CARGA FALLIDA"); continue; }
                var ms = new List<double>();
                for (var i = 0; i < 3; i++)
                {
                    var sw = Stopwatch.StartNew();
                    c.Cargar(f);
                    ms.Add(sw.Elapsed.TotalMilliseconds);
                }
                ms.Sort();
                o.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {c.Nombre} {escala}: mediana {ms[1]:F2} · máximo {ms[2]:F2}"));
            }
    }

    static string EscribirToml(ArchivoRecursos a)
    {
        static string L(IEnumerable<string> xs) => "[" + string.Join(", ", xs.Select(x => $"\"{x}\"")) + "]";
        static string N(decimal d) => d.ToString(CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        sb.AppendLine($"version_esquema = {a.VersionEsquema}");
        sb.AppendLine($"etiquetas = {L(a.Etiquetas)}");
        sb.AppendLine($"formas_devolucion = {L(a.FormasDevolucion)}");
        sb.AppendLine($"escalones_monton_m3 = [{string.Join(", ", a.EscalonesMontonM3.Select(N))}]");
        foreach (var r in a.Recursos)
        {
            sb.AppendLine().AppendLine("[[recursos]]");
            sb.AppendLine($"id = \"{r.Id}\"").AppendLine($"nombre = \"{r.Nombre}\"").AppendLine($"unidad = \"{r.Unidad}\"");
            sb.AppendLine($"masa_por_unidad_kg = {N(r.MasaPorUnidadKg)}").AppendLine($"etiquetas = {L(r.Etiquetas)}");
            sb.AppendLine("atributos = [" + string.Join(", ", r.Atributos.Select(x =>
                x.Catalogo is not null ? $"{{ id = \"{x.Id}\", catalogo = \"{x.Catalogo}\" }}" : $"{{ id = \"{x.Id}\", valores = {L(x.Valores!)} }}")) + "]");
        }
        return sb.ToString();
    }
}
