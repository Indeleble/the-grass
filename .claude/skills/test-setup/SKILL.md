---
name: test-setup
description: "Fase B: monta la infraestructura de tests sobre el esqueleto de /setup-engine: tests/Simulation.Tests con xUnit, el test de arquitectura que impide referenciar Godot desde Simulation y ModApi, tests/README.md y la lista de rutas críticas de /smoke-check. Una vez, antes de la primera historia. Nunca sobrescribe."
argument-hint: "[force]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, WebFetch, Bash(dotnet *), Bash(git status*), Bash(git remote -v)
model: sonnet
---

# Test Setup

Reescrita para The Grass. La original montaba gdUnit4 en GDScript, Unity o Unreal y un flujo de GitHub Actions. Aquí (paquete §10 y §15b): **xUnit para `Simulation`**, gdUnit4 para la lógica no visual de `src/Game` cuando haga falta, todo ejecutable con `dotnet test`.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/tests.md`, `.claude/rules/codigo.md` y `.claude/rules/shell.md`.
- Requiere el esqueleto de `/setup-engine` (solución, `Directory.Build.props`, `src/Simulation`). Si falta: "Ejecuta `/setup-engine` primero" y para.
- **No escribe tests de comportamiento.** Los tests nacen de los criterios de `pruebas.md` en cada `/dev-story`. La única excepción es el test de arquitectura del paso 3, que vigila una regla de `CLAUDE.md` y no una historia.
- **No crea SimCli**: `tools/` se programa con TDD en una historia de la épica Base.
- `force` crea lo que falte aunque ya haya infraestructura; **nunca sobrescribe**.
- Versiones de paquetes NuGet: las comprueba en la documentación o en nuget.org en esta ejecución; no las escribe de memoria.
- Antes de crear: un plan y un OK.

## 1. Estado
- Esqueleto de `/setup-engine` presente.
- `tests/`, `tests/Simulation.Tests/*.csproj`, `tests/README.md`, `tests/smoke/`.
- `git remote -v`: sin remoto, no hay CI que montar.
Informe: "Esqueleto: sí/no. Tests: <lo que hay>. Remoto: sí/no." Si ya está todo y no hay `force`, dilo y para.

## 2. Plan
```
tests/
  Simulation.Tests/Simulation.Tests.csproj   xUnit; referencia a Simulation y ModApi; en la solución
  Simulation.Tests/Arquitectura/ReferenciasProhibidasTests.cs   (paso 3)
  README.md                                    cómo se ejecutan y dónde va cada test
  smoke/rutas-criticas.md                      lista que lee /smoke-check
```
Aplazado por decisión del usuario (2026-11-19):
- **gdUnit4 para `src/Game`** (`tests/Game.Tests/`, con gdUnit4Net vía `dotnet test`): se monta con la primera historia que tenga lógica no visual en `src/Game`, no antes. Si esa historia llega, `/test-setup force` lo añade.
- **CI** (`.github/workflows/tests.yml`): no se crea mientras el repositorio no tenga remoto. Con remoto, se pregunta.
Pregunta: "¿Puedo crear estos archivos? No sobrescribo ninguno que exista."

## 3. Test de arquitectura
Un test que falla si `Simulation` o `ModApi` referencian Godot (`CLAUDE.md`, Arquitectura; paquete §4, hook 2). Comprueba las referencias del ensamblado compilado (`GetReferencedAssemblies()`), no el texto de los `.cs`.
TDD también aquí: escríbelo primero de forma que **falle** (por ejemplo, contra una lista de prohibidos que incluya a propósito un ensamblado que sí se referencia), comprueba que falla por la razón esperada, después déjalo en su forma real y comprueba el verde. Enseña las dos salidas en el informe. Esto demuestra que el test es capaz de fallar.

## 4. tests/README.md
- Comandos: `dotnet test tests/Simulation.Tests` (de `CLAUDE.md`) y `dotnet test` para todo.
- Dónde va cada test (tipos de historia de la plantilla de `/create-stories`):

| Tipo | Evidencia | Dónde |
|---|---|---|
| Lógica | test unitario xUnit, en verde | `tests/Simulation.Tests/<Sistema>/` |
| Integración | test de integración o soak | `tests/Simulation.Tests/<Sistema>/`, `/soak-test` |
| Datos | validación de `data/` al arrancar + `/smoke-check` | `tests/Simulation.Tests/Datos/` |
| Visual / UI | captura con godot-mcp-runtime revisada por el usuario | anotada en la historia |

- Nombres: clase `<Clase>Tests`, método `<Escenario>_<ResultadoEsperado>`. Semilla fija en todo test de simulación. Sin tiempo real ni red (`.claude/rules/tests.md`).
- Cuarentena de tests intermitentes: `tests/suite-de-regresion.md`.

## 5. tests/smoke/rutas-criticas.md
```
# Rutas críticas (las lee /smoke-check)
## Siempre
1. La solución compila sin warnings y `dotnet format --verify-no-changes` pasa.
2. `dotnet test` en verde, con al menos un test ejecutado.
3. El proyecto de Godot importa sin ERROR en modo headless.
## Cuando exista SimCli
4. `--seed <canónica> --days <corto>` termina, y dos ejecuciones dan el mismo hash.
## Cuando exista una escena principal
5. El juego arranca y muestra la escena principal (captura).
## Sistemas núcleo (se añaden al cerrar sus épicas)
```

## 6. Verificar e informar
1. `dotnet build` sin warnings y `dotnet format --verify-no-changes`.
2. `dotnet test tests/Simulation.Tests`: debe ejecutar el test de arquitectura y pasar. "0 tests" no es un verde.
```
Creado: <lista> · Ya existía: <lista> · Aplazado: gdUnit4 / CI (<motivo>)
Test de arquitectura: fallo inicial <salida> → verde <salida>
```
Siguiente paso: `/smoke-check` para tener la primera referencia, y después `/next-step`.
