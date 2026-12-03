// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
namespace SharedDep;

public static class Info
{
#if DEP_V1
    public static string Version() => "1";
#else
    public static string Version() => "2";
    public static string OnlyInV2() => "v2-api";
#endif
}
