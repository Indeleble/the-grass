# Historia 138: Borrar un nodo de dos ramas une sus vecinos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (falta `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: regla 15, «borrar un nodo: si tiene dos ramas, sus vecinos se unen con un tramo»
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 · **ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## Criterios de aceptación
- [ ] CA-H138-1: `DeleteNodeCommand` sobre un nodo con dos tramos terminados del mismo tipo y ancho los elimina y deja un tramo entre sus dos vecinos, del mismo camino, tipo y ancho.
- [ ] CA-H138-2: si el tramo nuevo no se puede construir (pendiente, solape), se rechaza con `not_buildable` y no cambia nada.
- [ ] CA-H138-3: con un tramo sin terminar, una pasarela, o tipos o anchos distintos, se rechaza con `not_editable` y no cambia nada.
- [ ] CA-H138-4: mismo hash en dos ejecuciones y tras guardar y cargar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La especificación dice «con un tramo», sin forma: es un recto entre los dos vecinos.
- `[PREGUNTA: aplicada la recomendada]` Con tipos o anchos distintos no dice qué tramo nace: se rechaza.

## Archivos (≤ 3, recontar tras la 137)
`src/Simulation/Roads/DeleteNodeHandler.cs`, `RoadSectionsAgain.cs`; `RoadNetwork.cs` si hace falta.
Tests: `tests/Simulation.Tests/Roads/DeleteNodeTests.cs`.

## Dependencias
137.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
