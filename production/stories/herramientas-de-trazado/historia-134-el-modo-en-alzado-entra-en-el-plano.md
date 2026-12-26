# Historia 134: El modo en alzado y el límite de pendiente entran en el plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (079 y 100: mismos archivos) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: r417 H4 (Alzado sin historia de pantalla)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 6, 9 y 12 · **ADR**: ADR-0016 (aprobado) D2
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna
> **Cambia la simulación**: no (el evaluador ya admite rasante fija: caminos 006 y 007).

## Contexto
`RoadPlanAssembler.SectionOf` manda siempre `RoadProfileMode.FollowTerrain` y nunca `SlopeLimitPpm`.

## Criterios de aceptación
- [ ] CA-H134-1: sin tocar nada, el plano montado es el de hoy (seguir el terreno, sin límite) y su huella no cambia (test que ya pasa).
- [ ] CA-H134-2: con «rasante fija», los tramos de los trazos dibujados desde ese momento salen con `FixedGrade`; los ya terminados conservan el suyo (regla 6).
- [ ] CA-H134-3: con un límite puesto, esos tramos llevan `SlopeLimitPpm`; al quitarlo, nulo.
- [ ] CA-H134-4: cambiar de modo o de límite es un paso de deshacer y sube la versión del plano (se reevalúa).
- [ ] CA-H134-5: el camino fantasma usa el modo y el límite vigentes.
- [ ] CA-H134-6: el `BuildRoadCommand` de la confirmación lleva el modo y el límite de cada tramo.

## Archivos (5)
`src/Presentation/Tools/`: `RoadProfileOptions.cs` (nuevo, como `TrenchOptions`), `PlanStroke.cs`, `RoadPlanAssembler.cs`, `RoadPlanController.cs`, `PlanGhost.cs`.
Contados contra `07349c36`. Se apoyan en la fuente de valor por trazo que añade la 100 (`ToolPlan`, `PlanHistory`): **recontar al integrarla**; si hay que tocarlos, se parte antes de empezar.
Tests: `tests/Presentation.Tests/Tools/RoadProfileOptionsTests.cs` (nuevo).

## Fuera de alcance
El botón (135). Las teclas y la rueda del límite, la altura escrita o con cuentagotas de un nodo (pide la selección de la 131) y la pendiente de cada tramo en pantalla: fila en «Para desbloquear» de la épica.

## Dependencias
079 y 100.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
