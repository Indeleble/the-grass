---
name: revisar-codigo
description: "Revisión de código escrito: arquitectura Simulation/Game, determinismo, datos en data/, TDD, código limpio y C# en Godot 4. Solo lectura. Úsala tras /dev-story y antes de /story-done."
argument-hint: "[ruta-de-archivo-o-carpeta] [ruta-de-historia opcional]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash(git log *), Bash(git diff *), Bash(dotnet build *), Bash(dotnet test *), Bash(dotnet format *), Agent, AskUserQuestion
model: sonnet
---

# Revisar código

Solo lectura: esta skill no escribe archivos. Adaptada de `/code-review` de Claude Code Game Studios; se renombra para no chocar con la skill integrada de Claude Code.

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]` y se pregunta. No se inventa.
- Conversación en español. Los veredictos se mantienen en inglés.

## Si faltan datos, no hay informe
Marca cada entrada ENCONTRADO o AUSENTE: archivos a revisar, historia, especificación, ADRs, tests. Una sección sin sus datos es `NOT ASSESSED — SIN DATOS`. Si no hay código que revisar, el veredicto entero es `NOT ASSESSED`. Cero hallazgos sobre cero archivos no es un aprobado.

## Fase 1: Cargar
- Lee completos los archivos indicados.
- Si se da una historia (`production/stories/...`), léela: criterios de aceptación, especificación enlazada (`docs/10-sistemas/.../especificacion.md` y `pruebas.md`) y ADRs que la afectan.
- Lee la regla de `.claude/rules/` que corresponda a cada ruta (`simulation.md`, `game.md`, `codigo.md`, `tests.md`, `data.md`).

## Fase 2: Comprobaciones automáticas (si existe la solución)
**No se repiten** si esta misma sesión acaba de pasar los tres en verde (la batería completa de `/dev-story`) y desde entonces no ha cambiado ningún archivo de código, tests, `tools/`, `data/` ni de compilación (ni por edición ni por `git merge`): se citan sus resultados en el informe y la sección cuenta como evaluada. En cualquier otro caso, también ante la duda, se ejecutan:
- `dotnet build`: cero warnings.
- `dotnet format --verify-no-changes`.
- `dotnet test TheGrass.sln`: en verde.
Si no se pueden ejecutar (no hay solución todavía), esa sección es `NOT ASSESSED`.

## Fase 3: ADRs
Busca referencias a ADRs en la historia, en cabeceras de los archivos y en `git log --oneline -- <archivo>`, y lee `docs/20-arquitectura/manifiesto-de-control.md` si existe (su versión debe coincidir con la que cita la historia). Lee de cada ADR solo `## Decisión` (con sus `### Pautas de implementación`) y `## Consecuencias` (localiza las cabeceras con Grep y lee por rangos).
- **ARCHITECTURAL VIOLATION** (bloquea): usa un patrón que el ADR rechaza.
- **ADR DRIFT** (aviso): se aparta del enfoque elegido sin usar uno prohibido.
- **MINOR DEVIATION** (info).
Un ADR citado que no existe deja esta sección en `NOT ASSESSED`. Ninguna referencia es `NO ADRS FOUND` (no bloquea).

## Fase 4: Arquitectura de The Grass (no negociable)
- [ ] `src/Simulation` y `src/ModApi` no referencian Godot (`using Godot`, tipos de Godot, `GD.`).
- [ ] `src/Game` no contiene reglas del juego: lee estado y envía comandos.
- [ ] El terreno solo se toca a través de `ITerrainView`.
- [ ] Determinismo: RNG con semilla inyectada; sin `DateTime.Now`, sin `Random` global, sin `string.GetHashCode()` para semillas, sin iterar `Dictionary`/`HashSet` donde el orden afecte al resultado.
- [ ] Sin números de diseño en el código: balance, contenido y parámetros vienen de `data/`. Las excepciones llevan comentario que las justifica.
- [ ] Los mods solo ven `TheGrass.ModApi`; un mod envía comandos, no toca estado.

## Fase 5: TDD (§15b del paquete)
- [ ] En el historial de la rama, el commit del test es anterior al de la implementación (`git log --oneline --reverse <rama-base>..HEAD`).
- [ ] Cada criterio de aceptación tiene un test o una verificación por captura (presentación pura y shaders).
- [ ] Los refactors van en commits separados de los cambios funcionales.

## Fase 6: Código limpio
Umbrales orientativos de `.claude/rules/codigo.md`: métodos ≤ ~30 líneas, clases ≤ ~300, complejidad ciclomática ≤ 10, ≤ 4 parámetros. Una excepción se justifica.
- [ ] Nombres que dicen la intención.
- [ ] Una responsabilidad por función y por clase.
- [ ] Sin duplicación.
- [ ] Dependencias hacia abstracciones (interfaces, inyección; sin singletons con estado del juego).
- [ ] Comentarios solo para el porqué.
- [ ] En bucles calientes de la simulación se admite código menos elegante si lleva comentario con el porqué y una medición.

## Fase 7: Godot 4 y C#
Aplica a `src/Game`:
- Movimientos, temporizadores y ritmos en `_Process`/`_PhysicsProcess` escalados por `delta`.
- Sin asignaciones por fotograma (`new`, LINQ, cierres, `GetNode` en bucles); cachear en `_Ready`.
- Nodos liberados comprobados (`IsInstanceValid`) si se guardan más allá del fotograma.
- Señales conectadas una vez y desconectadas cuando el oyente se va.
- Nada de sintaxis de Godot 3. Lo costoso (mallas, generadores) fuera del hilo principal cuando se pueda.
- Shaders (`.gdshader`): coste por píxel, divisiones por cero, `TIME` en vez de uniforms por fotograma.
- UI: lee estado, no lo escribe; no reconstruye listas cada fotograma.

La fase la hace la propia sesión (`.claude/rules/sesiones.md`: sin subagentes por defecto). Solo si el usuario o el prompt piden una revisión con contexto limpio, lanza **un** agente `godot-csharp-specialist` con los archivos y esta lista de la Fase 7, y verifica cada hallazgo antes de darlo por bueno: archivo:línea, código citado, `VERIFIED` o `UNVERIFIED — afirmación del revisor`.

## Fase 8: Testabilidad
Con historia: ¿cada caso de `pruebas.md` y cada criterio tiene un camino de código testeable? ¿Hay algo oculto tras `private`/`internal` que un test necesitaría? ¿Hay casos límite nuevos sin test?

## Fase 9: Informe

```
## Revisión de código: [archivos/sistema]
### Comprobaciones automáticas: [OK / FALLOS / NOT ASSESSED]
### ADRs: [NOT ASSESSED / NO ADRS FOUND / COMPLIANT / DRIFT / VIOLATION]
### Arquitectura The Grass: [CLEAN / VIOLATIONS]
### TDD: [OK / TEST DESPUÉS DE IMPLEMENTACIÓN / NOT ASSESSED]
### Código limpio: [lista con archivo:línea]
### Godot y C#: [N/A / CLEAN / ISSUES]
### Testabilidad: [N/A / TESTABLE / GAPS / BLOCKING]
### Lo que está bien
### Cambios obligatorios
### Sugerencias
### Verdict: [CHANGES REQUIRED / NOT ASSESSED / APPROVED WITH SUGGESTIONS / APPROVED]
```
Gana el primero que aplique: CHANGES REQUIRED (cualquier cambio obligatorio; toda ARCHITECTURAL VIOLATION y toda violación de la Fase 4 lo es) → NOT ASSESSED (alguna sección sin evaluar) → APPROVED WITH SUGGESTIONS → APPROVED.

**Qué se hace con cada hallazgo:**
- **Defecto real** (hoy, y con datos válidos, el código o un test contradice un criterio, la especificación, un ADR o una regla del proyecto, o da un resultado equivocado): es un **cambio obligatorio**. Se arregla en la misma sesión, con su test primero, y no va a deuda. Si arreglarlo se sale del alcance de la historia o pasa de 6 archivos, se consulta; si queda como deuda, se dice por qué.
- **Sin consecuencia** (no le pasa nada a nadie aunque no se arregle): no se escribe, ni en el informe ni en la historia.
- **Rendimiento sin medir:** propuesta «medir con SimCli»; no abre una entrada de deuda propia.
- **El resto con consecuencia** (riesgo futuro, mantenimiento): sugerencia.

**Bloque para la historia (obligatorio si hay cambios obligatorios o sugerencias).** Termina el informe con este bloque, listo para pegar tal cual en la sección `## Revisión de código` de la historia. La skill no escribe archivos: lo escribe quien la lanzó (el usuario, o la sesión que hizo `/dev-story` y la revisión) **antes de acabar su turno o su sesión**. Una sugerencia que no queda en la historia se pierde: ya pasó con registro-de-contenido 028 y 029.
```
## Revisión de código
Fecha: AAAA-MM-DD · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: <lista corta>
1. <hallazgo, una línea> — Consecuencia: <qué le pasa a quién si no se arregla> — Propuesta: arreglado en <commit> / deuda (disparador: …) / medir con SimCli
2. …
```
Un defecto ya arreglado se anota así y el veredicto se actualiza sin repetir la revisión entera.

## Fase 10: Siguiente paso
Pregunta según el veredicto: aplicar cambios y repetir `/revisar-codigo`, pasar a `/story-done`, o parar. Si una violación contradice un ADR aprobado: se corrige el código; si el diseño ha cambiado de verdad, `/architecture-decision` para revisar ese ADR (nunca uno paralelo).
