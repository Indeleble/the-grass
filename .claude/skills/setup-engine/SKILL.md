---
name: setup-engine
description: "Fase B: verifica Godot 4.7.2 mono y el SDK de .NET que exige, crea el esqueleto vacío de la solución (Simulation, ModApi, Game) con las reglas de calidad de §15c y escribe la ficha de versión del motor. Modos: sin argumentos (montar o completar), 'refresh' (reverificar la ficha) y 'upgrade <nueva>' (cambio de versión de Godot)."
argument-hint: "[refresh | upgrade <version-nueva>]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, WebSearch, WebFetch, AskUserQuestion, Bash(dotnet *), Bash(git status*), Bash(git log *), Bash(C:/GameDev/Godot_4.7/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe *)
model: sonnet
---

# Setup Engine

Reescrita para The Grass. La original elegía motor (web por defecto), escribía `project.yaml` y `technical-preferences.md`, editaba la pila tecnológica de `CLAUDE.md` y generaba un `project.godot` suelto. Aquí el motor y el lenguaje están fijados en `CLAUDE.md` (Godot 4.7.2 stable mono, C#) y la estructura de carpetas en el paquete (§7). La skill no elige nada: **verifica** lo instalado y **monta el esqueleto vacío** que exigen §7, §10 y §15c.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/shell.md` y `.claude/rules/codigo.md`.
- Se ejecuta en **modo admin** (paquete §14.6). Si `GRASS_ADMIN` no es `1`, avísalo y pregunta si sigues.
- **Esqueleto vacío:** proyectos, configuración y nada más. Ni clases de dominio, ni ECS (lo decide un ADR), ni SimCli (es una historia de la épica Base, con TDD), ni formato de `data/` (lo decide el ADR de R-07).
- **Nunca sobrescribe** un archivo existente: si está, lo dice y lo compara.
- **Nada se rellena de memoria.** Versiones, banderas de la línea de comandos de Godot, nombres de reglas de analizador y propiedades de MSBuild se comprueban en la documentación (Context7 si está en `.mcp.json`; si no, WebFetch de la documentación oficial) o ejecutando la herramienta (`--help`). Lo que no se pueda comprobar se escribe como `NO VERIFICADO — <qué>, <dónde se buscó>`.
- `CLAUDE.md` no se toca. Si algo de su sección Entorno o Comandos resulta falso, se marca `[PREGUNTA]` y se pide OK.
- Antes de cada grupo de archivos: "¿Puedo crear …?".

## 1. Verificar lo instalado
1. **Godot:** `…_console.exe --version` (ruta de `CLAUDE.md`). Debe decir 4.7.2 stable mono. Usa siempre el ejecutable `_console` en la línea de comandos: el otro no devuelve la salida a la consola en Windows.
2. **.NET que exige Godot 4.7.2:** búscalo en la documentación de Godot para C# y contrástalo con el `GodotPlugins.runtimeconfig.json` de la carpeta del motor. Anota la fuente.
3. **SDK instalados:** `dotnet --list-sdks`. Coincide / no coincide / NO COMPROBADO.
4. **Versión del paquete `Godot.NET.Sdk`:** la de `GodotSharp/Tools/nupkgs/` en la carpeta del motor (debe ser 4.7.2).

Si falta el SDK necesario, para: instalarlo es del usuario (instalar paquetes globales pide confirmación, §14).

## 2. Brecha de conocimiento
Di cuál es tu fecha de corte de entrenamiento y si Godot 4.7 cae dentro, en el borde o fuera. En la duda, **riesgo ALTO**: las API de C# de Godot cambian entre versiones menores y un agente que las inventa produce código que parece bueno.
- Riesgo ALTO o MEDIO → la ficha del paso 4 lleva cambios incompatibles y API obsoletas desde la última versión que conoces, con URL de cada dato.
- Riesgo BAJO → ficha mínima.
Si Context7 está configurado, la ficha lo nombra como fuente principal para consultar API durante el desarrollo.

## 3. Esqueleto de la solución
Enseña primero el plan completo (árbol y contenido de cada archivo) y pide un solo OK para el grupo. Plan base (§7 del paquete):

```
<solución>                       en la raíz (.sln o .slnx: [PREGUNTA], comprobar que Godot 4.7.2 y dotnet test admiten .slnx)
global.json                      fija el SDK del paso 1
Directory.Build.props            Nullable, TreatWarningsAsErrors, analizadores, AnalysisLevel
.editorconfig                    estilo y severidades; dotnet format lo aplica
CodeMetricsConfig.txt            si la regla de complejidad lo usa (comprobar: CA1502 y su configuración)
src/Simulation/Simulation.csproj   classlib, sin referencia a Godot
src/ModApi/ModApi.csproj           classlib, ensamblado TheGrass.ModApi, con versión; sin Godot
src/Game/project.godot             proyecto Godot (C#), sin escena principal
src/Game/Game.csproj               Sdk="Godot.NET.Sdk/4.7.2"; referencia a Simulation y ModApi
```
Puntos a comprobar en la documentación antes de escribir:
- **[PREGUNTA]** Cómo encuentra Godot una solución que no está en la carpeta del proyecto (ajuste `dotnet/project/solution_directory` u otro) y si `.godot/` debe ir al `.gitignore`.
- Umbrales de §15c: **siguen sin confirmar** (métodos ~30 líneas, clases ~300, complejidad 10, 4 parámetros). Decisión del usuario (2026-11-19): mientras no se confirmen, solo se configura la complejidad ciclomática máxima, con 10 como valor provisional y comentado como tal.
- Que `Directory.Build.props` de la raíz no alcance a `prototypes/`: cada prototipo lleva el suyo, relajado (ver `/prototype`).
- `.gitignore` para .NET y Godot (`bin/`, `obj/`, `.godot/`, `*.user`): si existe, proponer solo lo que falte.

## 4. Ficha de versión del motor
Ruta: `docs/90-referencias/godot/version.md` (90-referencias = fuentes externas, §7b). Cabecera YAML de §7b con `estado: borrador`.
```
| Campo | Valor |
| Versión del motor | 4.7.2 stable mono |
| Instalada al fijar | <resultado del paso 1> |
| .NET exigido / instalado / fijado en global.json | … |
| Godot.NET.Sdk | … |
| Corte del modelo | <el que declara el modelo que ejecuta la skill> |
| Riesgo | ALTO / MEDIO / BAJO — por qué |
| Fuente de API durante el desarrollo | Context7 / documentación oficial |
| Última verificación | <fecha> |
## Cambios incompatibles y API obsoletas (solo riesgo MEDIO o ALTO), con URL
```

## 5. Verificar
1. `dotnet build` sin warnings.
2. `dotnet format --verify-no-changes`.
3. Importación headless del proyecto de Godot (comprueba las banderas con `--help`; la idea es `--headless --path src/Game --import`). Lee la salida buscando `ERROR`: la importación puede salir con 0 aunque algo falle. Si sale con un código de cierre anómalo tras terminar, repítela una vez e informa del segundo resultado.
4. Compilación de C# desde Godot si existe una bandera para ello (comprobar con `--help`).
Lo que no se pueda ejecutar: `NO VERIFICADO — <motivo>`.

## 6. refresh
Relee la ficha, busca versiones de parche o avisos nuevos de Godot 4.7.x y .NET, actualiza solo lo comprobado y la fecha. Informa de lo que cambió.

## 7. upgrade <versión>
Cambiar la versión de Godot es una decisión del usuario y afecta a los ADRs: esta skill **no actualiza el motor**.
1. Lee la ficha y busca la guía de migración oficial.
2. Audita `src/Game/` (y solo `src/Game/`: `Simulation` y `ModApi` no ven Godot) buscando API afectadas. Tabla: archivo, API, esfuerzo.
3. Pide OK para actualizar la ficha, `global.json` y la versión de `Godot.NET.Sdk`. Marca `[PREGUNTA]` la ruta de `CLAUDE.md` (Entorno), que solo cambia el usuario.
4. Siguiente: `/architecture-review` (puede invalidar ADRs) y `/propagate-design-change` si alguno cambia.

## 8. Resumen
```
Godot: <versión> · .NET: exigido <x>, fijado <y>
Esqueleto: creado | ya existía | parcial (<qué falta>)
Ficha: <ruta> — riesgo <nivel>
Verificación: build <OK/FALLO> · format <OK/FALLO> · importación Godot <OK/FALLO/NO VERIFICADO>
NO VERIFICADO: <lista>
Archivos creados: <lista>
```
Siguiente paso: `/test-setup`.
