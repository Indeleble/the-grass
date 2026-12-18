# Historia 033: Limpieza de los lectores de la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación + Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2xx-herramientas-033
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: hallazgos 7, 8 y 9 de la revisión independiente (r294), menores.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), reglas 3 y 4
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 y D8
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation (Preview y Terraforming) y Presentation · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en ba1dad43)**:
- (7) `CaptureRoadReader.PolylineOf` hace `new Primitive[points.Count - 1]` (`CaptureRoadReader.cs:64`): con un eje publicado vacío `points.Count` es 0 y lanza `OverflowException`. No se ha comprobado si hay tramos publicados sin eje (cancelados, desmantelados): se cubre igual.
- (8) `WorkOrderValidation.cs:79-80` dice «until a capture can demolish (story 015b-2)», pero 015b-2 está hecha; `CaptureWorkOrderSites` documenta que la captura no demuele muros y que la validación nunca lo pide.
- (9) `RoadPlanController.ToolOf` usa `rules.Types[0]` sin guarda (`RoadPlanController.cs:105`): con la tabla de tipos vacía el constructor lanza. Está marcado `[PREGUNTA: aplicada la recomendada …]` y es aceptable; falta la guarda explícita.

## Criterios de aceptación
- [ ] CA-H033-1 (hallazgo 7): un tramo publicado con eje vacío o de un solo punto se lee como una polilínea sin segmentos (cero primitivas), sin lanzar; con ejes normales el resultado es idéntico al de hoy. — `CaptureRoadReaderTests`
- [ ] CA-H033-2 (hallazgo 8): el comentario de `WorkOrderValidation.Orders` dice solo que la captura no demuele muros y que la validación nunca lo pide; no cita la 015b-2 como pendiente. Sin cambio de comportamiento (el test existente de `Orders` en verde).
- [ ] CA-H033-3 (hallazgo 9): con una tabla de tipos de camino vacía, `RoadPlanController` se construye sin lanzar y queda sin herramienta (`View` y `Outcome` nulos, `Confirm` da `QueryFailed` como sin reglas), igual que con `Rules` nulo. — `RoadPlanControllerTests`
- [ ] CA-H033-4: el hash de estado del día 1 12:00 sigue siendo `b8dd4e089ab7259d`.

## Archivos
Producción: 3, con tope de 5. Contados contra el código actual.
- src/Simulation/Preview/CaptureRoadReader.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (solo el comentario)
- src/Presentation/Tools/RoadPlanController.cs
- tests/Simulation.Tests/Preview/CaptureRoadReaderTests.cs y tests/Presentation.Tests/Tools/RoadPlanControllerTests.cs (no cuentan)

## Fuera de alcance
Los hallazgos de las historias 028–032. El comentario del hallazgo 8 es el único cambio sin test; va en commit aparte (refactor).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que el arreglo (CA-H033-1 y 3).
**Fallo inicial**: esperado — CA-H033-1: `System.OverflowException: Arithmetic operation resulted in an overflow` al leer el tramo de eje vacío (`Assert.Empty(stroke.Primitives)` no se alcanza); CA-H033-3: `System.ArgumentOutOfRangeException` del indexador de `Types[0]` en el constructor.

## Dependencias
- Depende de: 032 (en serie por `RoadPlanController.cs`).
- Desbloquea: nada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
