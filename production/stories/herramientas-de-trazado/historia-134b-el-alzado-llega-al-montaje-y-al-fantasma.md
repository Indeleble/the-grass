# Historia 134b: El alzado de cada trazo llega al montaje, al fantasma y al comando

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y tras la 134) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 9 y 12 · **ADR**: ADR-0016 (aprobado) D2
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Contexto
`RoadPlanAssembler.SectionOf` manda siempre `RoadProfileMode.FollowTerrain` y nunca `SlopeLimitPpm`.

## Criterios de aceptación
- [ ] CA-H134b-1: con los valores de partida, el plano montado y su huella son los de hoy.
- [ ] CA-H134b-2: los tramos de un trazo en «rasante fija» salen con `FixedGrade`; con límite, con `SlopeLimitPpm`; sin él, nulo.
- [ ] CA-H134b-3: el camino fantasma usa el modo y el límite vigentes.
- [ ] CA-H134b-4: el `BuildRoadCommand` de la confirmación lleva el modo y el límite de cada tramo.

## Archivos (3)
`src/Presentation/Tools/`: `RoadPlanAssembler.cs`, `RoadPlanController.cs`, `PlanGhost.cs`.

## Dependencias
134.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
