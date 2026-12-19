# Historia 033: Limpieza de los lectores de la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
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
- [ ] CA-H033-1 (hallazgo 7): un tramo publicado con eje vacío o de un solo punto distinto se lee, sin lanzar, como la recta entre los nodos del tramo (dos puntos y una primitiva: `Stroke` exige dos puntos como mínimo, así que «cero primitivas» no existe); con ejes normales el resultado es idéntico al de hoy. — `CaptureReadersTests`
  `[PREGUNTA: aplicada la recomendada — el criterio original pedía «polilínea sin segmentos (cero primitivas)», imposible con `Stroke`; se lee como la recta entre nodos en vez de lanzar]`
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
**Fallo inicial** (commit 198cc9ca): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Section_WithAnAxisOfLess"` y `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~WithNoRoadTypes"`:
- CA-H033-1 `Section_WithAnAxisOfLessThanTwoDistinctPoints_…` (0 puntos): `System.OverflowException : Arithmetic operation resulted in an overflow.`; (1 y 2 puntos iguales): `System.ArgumentException : A stroke has at least two points.`
- CA-H033-3 `WithNoRoadTypes_TheControllerHasNoTool_LikeWithNoRules`: `System.IndexOutOfRangeException : Index was outside the bounds of the array.`

**Verde final** (commits 0594be31 y 9dd769a9): rápidas (`Category!=Slow`) Presentation 1731 y Simulation 8602 pasan; lenta `Publication` 1 pasa (`Preview` no tiene lentas); build sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos. SimCli `--seed 1 --days 1` (Release, una ejecución al terminar la 032 y la 033): día 1 12:00 `b8dd4e089ab7259d` y 24:00 `85298827815ebb70`, ambos sin cambio (CA-H032-6 y CA-H033-4).

## Criterios
- [x] CA-H033-1 — `CaptureReadersTests.Section_WithAnAxisOfLessThanTwoDistinctPoints_…` (ejes normales: los tests existentes de 015a en verde)
- [x] CA-H033-2 — comentario de `WorkOrderValidation.Orders` corregido (commit 9dd769a9, refactor aparte); el test existente de `Orders` en verde
- [x] CA-H033-3 — `RoadPlanControllerTests.WithNoRoadTypes_TheControllerHasNoTool_LikeWithNoRules`
- [x] CA-H033-4 — SimCli, ver arriba.

## Desviaciones y decisiones
- CA-H033-1 reinterpretado (ver `[PREGUNTA]` en el criterio): con dos puntos coincidentes o menos, `Stroke` lanza, de modo que el eje degenerado cae a la recta entre los nodos del tramo. Si los dos nodos coincidieran, `Stroke` seguiría lanzando `ArgumentException`: es un dato corrupto, no un caso de uso.
- `TestRules.Types` pasa a `init` en los tests para poder vaciar la tabla.

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CaptureRoadReader.cs, RoadPlanController.cs, WorkOrderValidation.cs (tras el filtro sin modelo: premisas sin hallazgos y batería rápida en verde). Sin defectos.
1. El eje degenerado se sustituye por la recta entre nodos sin avisar: un tramo publicado sin muestras queda indistinguible de uno recto — Consecuencia: ninguna conocida (no se ha visto un tramo publicado sin eje); si apareciera, el plano se evaluaría sobre una geometría inventada — Propuesta: si el publicador llega a emitir ejes vacíos, arreglarlo en `RoadNetworkPublisher` (disparador: primer eje vacío visto en un soak).

## Dependencias
- Depende de: 032 (en serie por `RoadPlanController.cs`).
- Desbloquea: nada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
