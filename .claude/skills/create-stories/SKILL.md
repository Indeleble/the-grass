---
name: create-stories
description: "Divide una épica en historias implementables: cada una con sus criterios de aceptación (de pruebas.md), su requisito TR, su ADR aprobado, su tipo, su estimación y como mucho 6 archivos. Las que dependen de un ADR sin aprobar nacen bloqueadas."
argument-hint: "<slug-de-épica>"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion
model: sonnet
---

# Create Stories

Una historia es un comportamiento implementable: cabe en una rama, toca 6 archivos o menos (`CLAUDE.md`) y está ligada a un requisito y a la decisión que la gobierna. Se ejecuta una vez por épica, en orden de capa.

Escribe `production/stories/<epica>/historia-NNN-<slug>.md` con la plantilla `references/plantilla-historia.md`, actualiza la tabla de historias de la épica y su fila en `production/epics/indice.md`. Después: `/story-readiness <ruta>` y luego `/dev-story`.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/production.md`, `.claude/rules/codigo.md` y `.claude/rules/tests.md` antes de empezar.
- **Los criterios salen de `pruebas.md` y de la especificación; las notas, de los ADRs; las reglas, del manifiesto. Nada se inventa.** Si falta algo: `[PREGUNTA]`.
- Una historia nunca toca una especificación ni un ADR que no estén aprobados (`.claude/rules/production.md`): en ese caso nace bloqueada.
- No se escribe código: la skill para en los archivos de historia.

## Fase 1: Épica
El slug o la ruta `production/epics/<slug>.md`. Sin argumento: lista las épicas con su estado y pregunta cuál. Si no hay ninguna, remite a `/create-epics`. Si la épica no existe, para: nunca se trabaja sobre una suposición.

## Fase 2: Entradas
1. La épica entera (capa, especificación, ADRs y tabla de requisitos).
2. De la especificación, por secciones: Diseño detallado, Fórmulas, Casos límite y Parámetros. De su `pruebas.md`, todos los casos (CA-…).
3. Del manifiesto, la sección de la capa de la épica y su versión.
4. Las filas de `requisitos-tecnicos.md` del sistema.
5. Cada ADR que nombra la épica, también los que están en borrador: cabecera (`estado`), `## Resumen`, `## Decisión` con `### Pautas de implementación`, la tabla de compatibilidad, `## Dependencias entre ADRs` y `## Última verificación`.
Un ADR nombrado sin archivo: para y dilo (las historias de la Base y el Núcleo no se escriben sin él); en otras capas, sus historias nacen bloqueadas.
Informa con el estado real de cada ADR, uno por uno: "ADR-0001 aprobado · ADR-0004 borrador · ADR-0007 no existe". Nunca "todo presente" si falta algo.
Historias que ya existen en la carpeta: nunca se reescriben. Solo se añaden historias para criterios no cubiertos, numerando a partir de la más alta.

## Fase 3: Tipo
| Tipo | Cuando los criterios hablan de |
|---|---|
| Lógica | fórmulas, umbrales, transiciones, decisiones de IA, flujos de recursos |
| Integración | dos o más sistemas, comandos entre Game y Simulation, guardado y carga, mods |
| Visual | shaders, render del agua o del terreno, animación, efectos |
| UI | pantallas, HUD, capas de información |
| Datos | solo valores y archivos de `data/` |
Si una historia mezcla tipos, gana el de mayor riesgo. El tipo decide qué evidencia pide `/story-done`.

## Fase 4: Redactar
Agrupa los criterios que comparten implementación. Orden: comportamiento base primero, casos límite después, UI al final. **Tamaño:** 1-4 criterios y **6 archivos o menos** (los de test no cuentan). Si no cabe, se divide. Por cada historia:
- **Requisito:** el TR-ID. Si no hay ninguno que encaje: `TR-<sistema>-???` y se dice. Estados del registro: `resuelto` (por un ADR aprobado) y `activo` valen; `parcial` vale si lo que le falta no afecta a la historia; si la historia depende de algo en `[PREGUNTA]` (o `parcial [PREGUNTA]`), nace **Bloqueada**; `obsoleto` o `sustituido por TR-…` no se citan.
- **Tipos de valor y parseo:** si la historia crea o cambia un tipo de valor o un parser, sus criterios fijan el tipo de excepción de cada error, los formatos admitidos y los rechazados (con ejemplos) y qué vale `default`. Si la especificación o el ADR no lo dicen: `[PREGUNTA]`.
- **ADR:**
  - `aprobado`: se incluye su resumen y sus pautas.
  - `borrador` o `en-revision`: **Bloqueada** — "ADR-NNNN en borrador: `/architecture-decision aprobar ADR-NNNN`".
  - `sustituido`: **Bloqueada** — "apunta al ADR que lo sustituye".
  - Un ADR aprobado que depende de uno no aprobado: **Bloqueada**, nombrándolo.
  - Ninguno aplica: `N/A — <motivo>`. Nunca en blanco.
- **Versión del ADR** y **versión del manifiesto:** las fechas actuales.
- **Archivos previstos:** rutas en `src/<ensamblado>/…` y `tests/Simulation.Tests/<Sistema>/…`. No se adivinan carpetas que no estén en la arquitectura.
- **Estimación:** S (unas horas), M (un día) o L (varios). Es una propuesta que el usuario puede cambiar.
- **Rama:** `historia/<epica>-NNN-<slug>`.

## Fase 5: Revisión del qa-tester
Si existe el agente `qa-tester`, pásale todas las historias a la vez, con sus criterios, tipo y TR, más los casos de `pruebas.md`. Que juzgue para cada una si los criterios se pueden comprobar (ADEQUATE, GAPS, INADEQUATE o NOT ASSESSED) y escriba los casos de prueba de las ADEQUATE. Que no escriba archivos.
- **GAPS:** pregunta si se revisan los criterios o se acepta así.
- **INADEQUATE:** la historia no se escribe tal cual; se revisa con el usuario o se descarta.
Si no hay agente, los casos de prueba dicen "N/A — implementar contra los criterios de aceptación" (nunca se improvisan) y se dice que la revisión no se hizo.

## Fase 6: Mostrar y preguntar una vez
```
## Historias de la épica <nombre>
ADRs: ADR-0001 aprobado · ADR-0004 borrador
001: <título> — Lógica — ADR-0001 — Lista — M — 4 archivos
  Cubre: TR-… · Test: tests/Simulation.Tests/<Sistema>/<Clase>Tests.cs
002: <título> — Integración — ADR-0004 — BLOQUEADA (ADR-0004 en borrador) — L
003: <título> — Visual — ADR-0001 — Lista — S — Evidencia: captura + revisión del usuario
N historias: … · N bloqueadas · Revisión del qa-tester: <resultado | sin agente>
```
Pregunta: "¿Puedo escribir estas N historias en `production/stories/<epica>/` y actualizar `production/epics/<slug>.md` y `production/epics/indice.md`?" Opciones: `Sí, escribir las N` / `Todavía no, quiero ajustar` (un ajuste puede cambiar cualquier estimación).

## Fase 7: Escribir
- Cada historia, con la plantilla. Se escribe como archivo (Write), nunca con un comando de shell.
- Épica: la sección `## Historias`, con la tabla `# | Historia | Tipo | Estado | ADR`. Al volver sobre una épica, solo se añaden filas.
- Índice: la columna de historias de la épica pasa a "N historias".

## Fase 8: Cierre
"N historias escritas en `production/stories/<epica>/`. Ejecuta `/story-readiness <ruta de la primera>` antes de `/dev-story`." Si es la primera historia de la Base, recuerda que hace de **piloto del flujo TDD** (§15b): si el ciclo falla en ella, se ajustan las skills antes de seguir.
`/dev-story` nunca se arranca desde aquí: se escribe como línea para que la ejecute el usuario.
```
Verdict: COMPLETE — N historias (N listas, N bloqueadas)
Siguiente paso: /story-readiness <ruta>
```
Si el usuario no aprueba la escritura: **BLOCKED** — no se ha escrito ninguna historia.
