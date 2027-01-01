# Historia 010: Caminos confirma con el mismo código que las demás

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1 y Q-H7)
> **Estado**: Bloqueada (009)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `PlanConfirmation` es la tercera copia. Su nombre parece común y es solo de caminos, pero guarda `StrokesSeen` y los tipos `ConfirmationResult`, `ConfirmationOutcome` y `ConfirmationPorts`, que usan todas.
**Qué hace**: lo de caminos pasa a `RoadConfirmation`, sobre `ConfirmationFlow`. `PlanConfirmation.cs` se queda con lo común, y así no cambian los 10 archivos que llaman a `StrokesSeen`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0003, ADR-0011 y ADR-0016 (aprobados) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H010-1: `RoadConfirmation` usa `ConfirmationFlow` y no repite sus pasos. Si caminos pide un paso nuevo, entra como función con su test, sin preguntar «si es caminos».
- [ ] CA-H010-2: `PlanConfirmation` queda como clase estática con `StrokesSeen` y los tipos comunes; no confirma nada.
- [ ] CA-H010-3: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después; en los tests solo cambia el nombre de la clase.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Presentation/Tools/RoadConfirmation.cs (nuevo)
- src/Presentation/Tools/PlanConfirmation.cs
- src/Presentation/Tools/ConfirmationFlow.cs
- src/Presentation/Tools/RoadPlanController.cs

## Fuera de alcance
Renombrar `RoadToolInput` (014).

## Dependencias
Depende de: 009. En serie con herramientas 115, bloqueada hoy, que toca `PlanConfirmation` y `RoadPlanController`.

## Evidencias
**Exigido**: los tests existentes en verde antes y después.
**Fallo inicial**: N/A (refactor puro; si se añade un paso, el de su test)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A; la principal prueba en el juego confirmar un camino.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
