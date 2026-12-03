// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Contexts ED (editor binary, --path) and EXP (exported): the same battery as the console, plus .pck (M9, M10).
// Usage: ... -- --parametros=<json> --mods=<dir> --datos=<dir> --pcks=<dir> --salida=<txt>
using Godot;
using SpikeModHost;

namespace SpikeGodot;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs().Select(a => a.TrimStart('-').Split('=', 2))
            .Where(kv => kv.Length == 2).ToDictionary(kv => kv[0], kv => kv[1]);
        var inf = new Informe();
        inf.Anotar("contexto", OS.HasFeature("editor") ? "ED" : "EXP");
        inf.Anotar("godot", Engine.GetVersionInfo()["string"]);
        inf.Anotar("ctx.juego", Cargador.Ctx(typeof(Main).Assembly));
        try
        {
            Bateria.Ejecutar(Parametros.Leer(args["parametros"]), args["mods"], args["datos"], incluirBucle: false, inf);
        }
        catch (Exception e) { inf.Anotar("bateria.error", Informe.Breve(e)); }
        Pcks(args["pcks"], inf);
        inf.Guardar(args["salida"]);
        GetTree().Quit();
    }

    void Pcks(string dir, Informe inf)
    {
        static string Leer(string ruta) => Godot.FileAccess.FileExists(ruta) ? Godot.FileAccess.GetFileAsString(ruta).Trim() : "(no existe)";
        const string colision = "res://compartido/colision.txt";
        inf.Anotar("M9.inicio.colision", Leer(colision));

        inf.Anotar("M9.carga_a_replace_true", ProjectSettings.LoadResourcePack(System.IO.Path.Combine(dir, "mod_a.pck")));
        inf.Anotar("M9.tras_a.colision", Leer(colision));
        inf.Anotar("M9.tras_a.mod_a_hola", Leer("res://mods/mod_a/hola.txt"));

        inf.Anotar("M9.carga_b_replace_false", ProjectSettings.LoadResourcePack(System.IO.Path.Combine(dir, "mod_b.pck"), false));
        inf.Anotar("M9.tras_b.colision", Leer(colision));
        inf.Anotar("M9.tras_b.mod_b_hola", Leer("res://mods/mod_b/hola.txt"));
        inf.Anotar("M9.tras_b.mod_a_hola", Leer("res://mods/mod_a/hola.txt"));

        inf.Anotar("M9.recarga_b_replace_true", ProjectSettings.LoadResourcePack(System.IO.Path.Combine(dir, "mod_b.pck"), true));
        inf.Anotar("M9.tras_b2.colision", Leer(colision));
        inf.Anotar("M9.tres_mod_a", ResourceLoader.Load("res://mods/mod_a/dato.tres") is { } r ? r.GetType().Name : "null");

        // M10: a scene from the pack whose GDScript runs on _ready, outside ModApi.
        var escena = ResourceLoader.Load<PackedScene>("res://mods/mod_a/escena.tscn");
        if (escena is null) inf.Anotar("M10.gdscript", "escena no cargada");
        else
        {
            AddChild(escena.Instantiate());
            inf.Anotar("M10.gdscript", GetTree().Root.HasMeta("marca_gdscript") ? $"ejecutado: {GetTree().Root.GetMeta("marca_gdscript")}" : "no ejecutado");
        }
    }
}
