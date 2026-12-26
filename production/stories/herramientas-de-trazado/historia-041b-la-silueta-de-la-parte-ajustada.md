# Historia 041b: La silueta discontinua de la parte ajustada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r899-041b
> **Última actualización**: 2026-12-27
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: CA-H041-2 y 4 de la [041](historia-041-la-parte-ajustada-a-la-vista.md), partida el 2026-12-25. `PlanDrawing` no sabe hacer líneas discontinuas y el largo del guion es un valor de diseño.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 · **ADR**: ADR-0007, ADR-0017 (aprobados)

## Criterios de aceptación
- [ ] `plan_view` de `drawing.jsonc` declara el largo de guion y de hueco, con esquema; el tipo tipado los lleva. Test antes.
- [ ] `PlanDrawing` dibuja la polilínea original de la marca como silueta discontinua sobre la pieza ajustada.
- [ ] CA-H041-4 (captura, la revisa el usuario): quiebros de 90° y 45°, con semilla.

**Qué debe mirar el usuario**: que se entiende sin color que la esquina se ha cambiado.

## [PREGUNTA: aplicada la recomendada]
Guion de 0,5 m y hueco de 0,25 m.

## Archivos (4; 5 con `PlanViewFields.cs`)
`data/game/tools/drawing.jsonc`, `drawing.schema.json`, `src/Content/PlanViewParameters.cs`, `src/Game/Tools/PlanDrawing.cs`.

## Dependencias
041.

## Evidencias
**Exigido**: test xUnit de los datos antes que la implementación; captura.
**Fallo inicial**:
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~PlanViewDataTests"`: 1 falla. `BaseData_PlanView_HasTheStartingValues`: Expected `DashLengthM = 0,5, DashGapM = 0,25`, Actual `DashLengthM = 0, DashGapM = 0`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanSilhouetteTests"`: 10 de 10 fallan, `NotImplementedException` en `PlanSilhouette.Of`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
