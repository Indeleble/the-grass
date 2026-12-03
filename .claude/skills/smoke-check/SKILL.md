---
name: smoke-check
description: "Comprobación rápida de salud del proyecto entero: build sin warnings, formato, todos los tests, importación headless de Godot, SimCli corto con doble ejecución y las rutas críticas que necesitan al usuario. PASS / PASS WITH WARNINGS / NOT ASSESSED / FAIL. Úsala tras integrar historias en main, antes de un playtest y antes de /gate-check."
argument-hint: "[rapido]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Bash(dotnet *), Bash(git rev-parse *), Bash(git status*), Bash(git branch*), Bash(git log *), Bash(C:/GameDev/Godot_4.7/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe *)
model: sonnet
---

# Smoke Check

Adaptada de Game Studios. Allí era la puerta "implementación hecha → entrega a QA" del sprint, con Godot/Unity/Unreal/web, `project.yaml` y lotes por plataforma. Aquí no hay sprints ni equipo de QA: es la comprobación rápida de que **el proyecto entero** está sano, no una historia (eso lo hace `/story-done`) ni la simulación a largo plazo (eso lo hace `/soak-test`).

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/tests.md` y `.claude/rules/shell.md`.
- **No arregla nada.** Informa y nombra qué hay que resolver. No edita código, tests ni datos.
- **Lo que no se ejecutó no pasa.** NO EJECUTADO nunca es FAIL automático, pero tampoco PASS: lleva a NOT ASSESSED salvo que el usuario confirme el resultado.
- "0 tests ejecutados" es NOT ASSESSED, nunca un verde.
- El informe se escribe tras preguntar.

## 1. Entorno
- Rama (`git branch --show-current`), commit (`git rev-parse HEAD`), `git status` limpio o no (si hay cambios sin commit, el informe lo dice: no describe un commit concreto).
- Qué existe: solución, `tests/`, `tools/SimCli`, `src/Game/project.godot`, escena principal (`run/main_scene` en `project.godot`), `tests/smoke/rutas-criticas.md`.
- Si no hay solución: `NOT ASSESSED — no existe el esqueleto; ejecuta /setup-engine` y para.

## 2. Comprobaciones automáticas
Cada una con su resultado: OK / FALLO / NO EJECUTADO (motivo).
1. `dotnet build` — sin warnings (`TreatWarningsAsErrors` los convierte en error).
2. `dotnet format --verify-no-changes`.
3. `dotnet test` — total, en verde, fallidos (hasta 10 nombres). Cero tests → NOT ASSESSED.
4. **Godot headless:** importación de `src/Game` (banderas comprobadas con `--help`, ejecutable `_console` de `CLAUDE.md`). Busca `ERROR` y `SCRIPT ERROR` en la salida: el código de salida no basta.
5. **SimCli** (si existe): `dotnet run --project tools/SimCli -- --seed <n> --days <n>` con la semilla canónica y un número corto de días, **dos veces**. Hash distinto entre ejecuciones = determinismo roto = FAIL. Semilla y días: **[PREGUNTA]** los mismos que fije `/soak-test` (aún abiertos); hasta entonces, pregúntalos.
6. **Validación de `data/`:** la hace la simulación al arrancar (`CLAUDE.md`, Datos y mods). Si SimCli corrió, un error de validación aparece en su salida.

`rapido` hace solo 1 a 3.

## 3. Rutas críticas manuales
Fuente, en este orden (y el informe dice cuál usó): `tests/smoke/rutas-criticas.md`; si no existe, solo las automáticas.
Para las que piden ver el juego (arranque, escena principal):
- Si godot-mcp-runtime está en `.mcp.json`: arranca, captura y **enseña la captura al usuario**; su revisión es el resultado.
- Si no: pregunta con AskUserQuestion. Primera pregunta siempre: "¿Has arrancado el juego en este commit, en esta sesión?". Si no, esas rutas quedan NO EJECUTADO y no se pregunta el resto.
Las historias cerradas desde el último informe de smoke (`production/informes/smoke/`) aportan sus rutas: léelas de `production/stories/` (estado Hecha, fecha posterior).

### Rutas críticas de ADR-0021 (pendientes de implementar)
Aún no hay cargador de mods ni SimCli. Mientras falte lo que cada una necesita, el informe la lista como `[-] PENDIENTE DE IMPLEMENTAR` y cuenta como aviso (PASS WITH WARNINGS), no como NOT ASSESSED. Cuando exista, es una ruta crítica como las demás.
- **Hash editor / SimCli (D11):** la partida corta de referencia, con semilla fija, da el mismo hash en el juego lanzado desde el editor (corre en .NET 10) y en SimCli (.NET 8, el runtime de referencia). Hash distinto = determinismo roto = FAIL. Semilla y días: **[PREGUNTA]** los mismos de la comprobación 5. Necesita SimCli.
- **Cargador en el juego exportado (D13):** un guion exporta el juego y pasa la batería de SP-10 (mod de datos, de código y de recursos; mod que falla; `.pck` con ruta ajena y con script). Va fuera de `dotnet test`, necesita las plantillas de exportación y al usuario. Obligatoria al cerrar la historia del cargador, en cada cambio de Godot (`/setup-engine upgrade`) y antes de publicar; fuera de esos momentos se informa `NO APLICA`.

## 4. Informe
Pregunta: "¿Puedo escribir `production/informes/smoke/smoke-<AAAA-MM-DD>.md`?"
```
# Smoke check — <fecha>
Rama · Commit · Árbol limpio: sí/no · Modo: completo/rápido
## Automáticas
| Comprobación | Resultado | Detalle |
## Rutas críticas (fuente: <archivo | solo automáticas>)
- [x] … · [ ] … FALLO: <descripción del usuario> · [-] NO EJECUTADO: <motivo>
## Problemas
## Verdict: [FAIL / NOT ASSESSED / PASS WITH WARNINGS / PASS]
```
Precedencia (gana la primera):
- **FAIL:** build, formato o tests fallan; un test no compila; determinismo roto; `ERROR` en la importación de Godot; una ruta crítica ejecutada falla.
- **NOT ASSESSED:** una comprobación exigida no se ejecutó y el usuario no confirmó su resultado; 0 tests; ruta de arranque sin ejecutar existiendo escena principal.
- **PASS WITH WARNINGS:** todo en verde salvo avisos (árbol con cambios sin commit, SimCli aún inexistente, resultado confirmado por el usuario en vez de ejecutado aquí, modo `rapido`).
- **PASS:** el resto.

## 5. Siguiente paso
- FAIL: `/bug-report` con la comprobación que falla (y semilla y días si es SimCli). Si es determinismo, es prioridad máxima.
- NOT ASSESSED: lo que falta para ejecutar (`/test-setup`, arrancar el juego, MCP).
- PASS: seguir con `/next-step`, o `/gate-check` si se iba a una puerta.
