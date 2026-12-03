// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Part 1: the four load contexts under test.
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using TheGrass.ModApi;

namespace SpikeModHost;

public enum Modo { AlcColeccionable, AlcNulo, LoadFile, LoadFrom }

public sealed record Manifiesto(string Id, string Version, string ModApi, string? Ensamblado, string? Tipo)
{
    public static Manifiesto Leer(string dirMod) =>
        JsonSerializer.Deserialize<Manifiesto>(File.ReadAllText(Path.Combine(dirMod, "mod.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
}

public sealed class ModCargado
{
    public required string Id { get; init; }
    public IMod? Instancia { get; set; }
    public AssemblyLoadContext? Contexto { get; set; }
    public string Diagnostico { get; set; } = "";
}

// C: shares the host's ModApi (type identity) and resolves the rest next to the mod. C0: Load returns null.
public sealed class ModAlc(string id, string rutaMod, bool compartirModApi)
    : AssemblyLoadContext("mod:" + id, isCollectible: true)
{
    readonly AssemblyDependencyResolver resolver = new(rutaMod);

    protected override Assembly? Load(AssemblyName nombre)
    {
        if (!compartirModApi) return null;
        if (nombre.Name == typeof(IMod).Assembly.GetName().Name) return typeof(IMod).Assembly;
        var ruta = resolver.ResolveAssemblyToPath(nombre);
        return ruta is null ? null : LoadFromAssemblyPath(ruta);
    }
}

public static class Cargador
{
    public static ModCargado Cargar(string dirMod, Manifiesto m, Modo modo)
    {
        var cargado = new ModCargado { Id = m.Id };
        var ruta = Path.GetFullPath(Path.Combine(dirMod, m.Ensamblado!));
        try
        {
            Assembly asm;
            switch (modo)
            {
                case Modo.AlcColeccionable:
                    cargado.Contexto = new ModAlc(m.Id, ruta, compartirModApi: true);
                    asm = cargado.Contexto.LoadFromAssemblyPath(ruta);
                    break;
                case Modo.AlcNulo:
                    cargado.Contexto = new ModAlc(m.Id, ruta, compartirModApi: false);
                    asm = cargado.Contexto.LoadFromAssemblyPath(ruta);
                    break;
                case Modo.LoadFile:
                    asm = Assembly.LoadFile(ruta);
                    break;
                default:
                    asm = Assembly.LoadFrom(ruta);
                    break;
            }
            var tipo = asm.GetType(m.Tipo!, throwOnError: true)!;
            var imodDelMod = tipo.GetInterfaces().FirstOrDefault(i => i.FullName == typeof(IMod).FullName);
            cargado.Diagnostico = $"ctx_mod={Ctx(asm)}; ctx_modapi_visto_por_mod={Ctx(imodDelMod?.Assembly)}; imod_identico={imodDelMod == typeof(IMod)}";
            if (typeof(IMod).IsAssignableFrom(tipo)) cargado.Instancia = (IMod)Activator.CreateInstance(tipo)!;
        }
        catch (Exception e)
        {
            cargado.Diagnostico += (cargado.Diagnostico.Length > 0 ? "; " : "") + "error=" + Informe.Breve(e);
        }
        return cargado;
    }

    public static string Ctx(Assembly? a) =>
        a is null ? "-" : AssemblyLoadContext.GetLoadContext(a) is { } c ? $"{c.Name}({c.GetType().Name})" : "?";
}
