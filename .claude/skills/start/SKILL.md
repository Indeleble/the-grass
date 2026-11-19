---
name: start
description: "Primera sesión o vuelta tras una pausa: comprueba el entorno de The Grass (lanzador, Godot, .NET, esqueleto técnico, MCP, skills y agentes), muestra una lista de comprobación de la Fase B y nombra el primer paso. No ejecuta ese paso ni arregla nada."
argument-hint: "[sin argumentos]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash(dotnet --list-sdks), Bash(dotnet --version), Bash(git status*), Bash(git branch*), Bash(git log *), Bash(git remote -v), Bash(printenv GRASS_ADMIN), Bash(C:/GameDev/Godot_4.7/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe --version)
model: sonnet
---

# Start

Reescrita para The Grass. La original de Game Studios era un asistente para alguien sin idea ni motor que escribía `project.yaml` (etapa, rigor, objetivo, automatización) y llevaba a un juego web. Aquí el motor, el lenguaje y el flujo ya están decididos en `CLAUDE.md`: esta skill solo comprueba que el entorno está listo y orienta.

Diferencia con `/next-step`: `/start` mira **el entorno** (herramientas, esqueleto, configuración); `/next-step` mira **el trabajo** (documentos, ADRs, historias). Si el entorno está completo, `/start` termina remitiendo a `/next-step`.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/shell.md` antes de empezar.
- Solo lectura. No crea, no instala, no configura. Cada hueco se nombra con la skill o el paso manual que lo resuelve.
- Una comprobación que no se pudo ejecutar es **NO COMPROBADO**, nunca "falta" ni "bien".
- Nunca ejecuta la skill siguiente: la escribe el usuario.

## 1. Comprobaciones
Ejecuta las que puedas en paralelo. Rutas literales, un comando por llamada.

| # | Qué | Cómo | Si falla |
|---|---|---|---|
| 1 | Modo del lanzador | `printenv GRASS_ADMIN` (vacío = diario, `1` = admin) | Solo informa. Recuerda: instalar y configurar, en admin; trabajar, en diario |
| 2 | Godot 4.7.2 mono | `…_console.exe --version` (ruta de `CLAUDE.md`, sección Entorno) | `/setup-engine` |
| 3 | SDK de .NET | `dotnet --list-sdks`; si existe `global.json`, que el SDK fijado esté instalado | `/setup-engine` |
| 4 | Esqueleto de la solución | Glob de la solución en la raíz, `Directory.Build.props`, `.editorconfig`, `src/Simulation/*.csproj`, `src/ModApi/*.csproj`, `src/Game/project.godot` | `/setup-engine` |
| 5 | Ficha del motor | `docs/90-referencias/godot/version.md` | `/setup-engine` |
| 6 | Tests | `tests/Simulation.Tests/*.csproj` y `tests/README.md` | `/test-setup` |
| 7 | SimCli | `tools/SimCli/*.csproj` | Historia de la épica Base (no es de una skill: `tools/` va con TDD) |
| 8 | MCP | `.mcp.json`: ¿Context7 y godot-mcp-runtime? | Paso manual en modo admin (paquete §5) |
| 9 | Skills | Glob `.claude/skills/*/SKILL.md`; compara con la lista de §3 del paquete si puedes leerlo | Di cuáles faltan |
| 10 | Agentes | Glob `.claude/agents/*.md` | Paquete §11, pendiente de instalar |
| 11 | Hooks | `.claude/settings.json` (sección `hooks`) y `.claude/hooks/` | Paquete §4 |
| 12 | Git | `git status`, rama actual, `git remote -v` | Solo informa (sin remoto no hay CI) |
| 13 | Descripción del juego | `docs/00-vision/descripcion-del-juego.md` | La escribe el usuario |

No leas `settings.local.json` buscando secretos; solo lo necesario para saber si existe.

## 2. Lista de comprobación
```
Entorno de The Grass — <fecha>
Lanzador: <diario | admin>
[x] Godot 4.7.2 mono — <versión leída>
[ ] Esqueleto .NET — falta src/ModApi → /setup-engine
[?] MCP — NO COMPROBADO: <motivo>
…
Descripción del juego: <existe | todavía no>
```
`[x]` comprobado y bien · `[ ]` comprobado y falta · `[?]` no comprobado.

## 3. Siguiente paso
Elige **uno**, el primero que aplique:
1. Falta Godot, .NET, el esqueleto o la ficha del motor → `/setup-engine`.
2. Falta la infraestructura de tests → `/test-setup`.
3. Faltan MCP, agentes o hooks → dilo como pendiente de instalación en admin (no es una skill).
4. Todo en orden → `/next-step`.

Termina con una sola línea: "Escribe `<skill>` para empezar." No la ejecutes tú.

Archivos cambiados: ninguno.
