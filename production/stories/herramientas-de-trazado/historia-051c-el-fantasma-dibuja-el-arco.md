# Historia 051c: El fantasma dibuja el arco que pondrá el clic

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista (2026-12-27: 051 y 048 integradas)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: la 048 suponía que la 046 ya daba el arco hasta el cursor; no: `PlanGhostCutter.CutWith` (`PlanGhost.cs`) añade siempre un tramo recto (`default(PlanSpan)`).
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 · **ADR**: ADR-0016 D6 (aprobado)

## Criterios de aceptación
- [ ] En curva tangente, el fantasma es el mismo arco, o dos, que pondrá el clic en ese punto.
- [ ] En tres puntos, sin control es una recta; con el gesto armado, los arcos hasta el cursor.
- [ ] Sin solución (justo detrás) no hay fantasma.
- [ ] El fantasma y el clic usan la misma función; en recto no cambia nada.
- [ ] Armar o soltar el gesto y cambiar de modo, con el cursor quieto, rehacen el fantasma: `ArmedControl` y el modo entran en `GhostInputs` (no cambian `ToolPlan.Version`; previa r1038 de la 051).
- [ ] Una curva que se sale del mapa no tiene fantasma, con el mismo `RoadCurves` (límites y `CurveArea.Holds`) que el clic (CA-H048-6, previa r1042 de la 048).

## Archivos (5)
`src/Presentation/Tools/RoadToolInput.cs`, `RoadMagnetCursor.cs`, `PlanMarkModel.cs`, `PlanGhost.cs`, `src/Game/Valley/ValleyTools.cs` (donde nace el fantasma; hoy `RoadCurves` solo llega a `RoadToolNode`).

## Dependencias
051. En serie por `PlanMarkModel.cs` con 041, y por `RoadToolInput.cs` con 111 y 048b.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (N/A: es la 048b)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
