---
titulo: Ficha de versión del motor (Godot)
sistema: arquitectura
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - CLAUDE.md
  - global.json
  - src/Game/TheGrass.Game.csproj
---

# Ficha de versión del motor

| Campo | Valor |
|---|---|
| Versión del motor | 4.7.2 stable mono |
| Instalada al fijar | `4.7.2.stable.mono.official.ed1daf0bf` (`Godot_v4.7.2-stable_mono_win64_console.exe --version`) |
| .NET exigido por Godot | `net8.0` (`GodotSharp/Api/Release/GodotPlugins.runtimeconfig.json`: `tfm: net8.0`, `rollForward: LatestMajor`). Las docs 4.7 dicen ".NET 8 o superior" |
| SDK de .NET instalados | 7.0.410, 8.0.428, 10.0.115 |
| SDK fijado en `global.json` | 8.0.428 (`rollForward: latestPatch`), por decisión del usuario del 2026-11-20 |
| `Godot.NET.Sdk` | 4.7.2 (`GodotSharp/Tools/nupkgs/`); `dotnet build` lo restaura sin configuración extra |
| Versión de C# | 12.0, la del SDK 8. La guía de estilo de Godot pide no usar características de C# 13 o posteriores mientras el mínimo sea .NET 8 |
| Corte del modelo | Junio de 2026 |
| Riesgo | **ALTO**: Godot 4.7 queda en el borde o fuera del corte del modelo. Las API de C# no se escriben de memoria |
| Fuente de API durante el desarrollo | Context7: `/godotengine/godot-docs/__branch__4.7`. Si no basta, la documentación oficial de Godot |
| Última verificación | 2026-11-20 |

## Runtime de referencia y rutas críticas (ADR-0021)

- **Runtime de referencia: .NET 8**, el del juego exportado (8.0.34 en SP-10), SimCli y los tests. **El juego lanzado desde el editor corre en .NET 10** (10.0.15 en SP-10); no se fija su runtime (D11).
- Rutas críticas, **pendientes de implementar** (aún no hay cargador de mods ni SimCli); las lista `/smoke-check`:

| Ruta | Qué comprueba | Cuándo | Origen |
|---|---|---|---|
| Hash editor / SimCli | Mismo hash en la partida corta de referencia (semilla fija) entre el juego lanzado desde el editor y SimCli. Si difiere, es un defecto de determinismo a investigar | Desde que existan SimCli y una partida que lanzar desde el editor | ADR-0021 D11 |
| Cargador en el juego exportado | Un guion exporta el juego y pasa la batería de SP-10: mod de datos, de código y de recursos; mod que falla; `.pck` con ruta ajena y con script. Necesita las plantillas de exportación, que no están en el repositorio | Al cerrar la historia del cargador, en cada cambio de Godot (`/setup-engine upgrade`) y antes de publicar una versión | ADR-0021 D13 |

## Cambios incompatibles y API obsoletas

Lista **parcial**: Context7 devolvió solo las secciones Core y 2D de cada guía, y las columnas de compatibilidad de C# llegaron vacías. Antes de usar cualquier API de Godot, comprobarla en Context7.

Fuente 4.6 → 4.7: https://github.com/godotengine/godot-docs/blob/4.7/tutorials/migrating/upgrading_to_godot_4.7.rst
- `Object.is_class`: el parámetro `class` pasa de `String` a `StringName` (GH-118582).
- `ZIPPacker.start_file`: añade los parámetros opcionales `permissions` y `modified_time` (GH-115946).
- `OptimizedTranslation.generate`: el tipo de retorno pasa de `void` a `bool` (GH-119563).
- `CPUParticles2D` y `GPUParticles2D`: `request_particles_process` añade el parámetro opcional `process_time_residual` (GH-109142).

Fuente 4.5 → 4.6: https://github.com/godotengine/godot-docs/blob/4.7/tutorials/migrating/upgrading_to_godot_4.6.rst
- `FileAccess.create_temp`: `mode_flags` pasa de `int` a `FileAccess.ModeFlags` (GH-114053).
- `FileAccess.get_as_text`: se elimina el parámetro `skip_cr` (GH-110867).
- `Performance.add_custom_monitor`: añade el parámetro opcional `type` (GH-110433).

Fuente 4.4 → 4.5: https://github.com/godotengine/godot-docs/blob/4.7/tutorials/migrating/upgrading_to_godot_4.5.rst
- Exportar C# a Android exige .NET 9. El resto de plataformas siguen con .NET 8 como mínimo.

## Estado de la verificación

- `dotnet build` de la solución: sin warnings.
- `dotnet format --verify-no-changes`: sin cambios.
- Importación headless (`--headless --path src/Game --import`): terminó los cinco pasos; la primera ejecución salió con segmentation fault (139) tras terminar y la segunda con código 0, sin `ERROR`.
- Compilación de C# desde Godot (comprobado el 2026-11-20 en un clon desechable): Godot compila el `.csproj` directamente, no la solución, y **solo lo encuentra si se llama `<assembly_name>.csproj`** (aquí `src/Game/TheGrass.Game.csproj`). Con otro nombre, `--build-solutions` sale con código 0 sin compilar nada. `dotnet/project/solution_directory` no hace falta.
- godot-mcp-runtime con C#: comprobado con `attach: true` (el arranque normal pide una confirmación que el cliente no muestra). Deja sus archivos en `src/Game/.mcp/` (en `.gitignore`). Godot crea un `*.cs.uid` junto a cada script.
- NO VERIFICADO: que Godot admita `.slnx`. Las docs solo mencionan `.sln`, que es el formato elegido.
