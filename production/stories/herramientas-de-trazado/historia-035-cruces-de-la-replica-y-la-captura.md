# Historia 035: Cruces de la réplica y la captura (tres correcciones y sus tests)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2026-12-19; archivos contados contra `main` tras integrar la 033: 3 de producción)
> **Capa**: Presentation
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/<nombre>-herramientas-035
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: revisión del especialista `godot-csharp-specialist` (contexto limpio, sin leer las fichas) sobre el grupo 028-033: `production/informes/revisiones/2026-12-19-herramientas-028-033-especialista.md`, riesgos 1, 3, 4, 5 y 6 («cerrar antes los riesgos 1, 3 y 6»). Es la historia de tests de cruce de la práctica 5 de épica para el estado compartido réplica-publicador. Ninguna corrección cambia la simulación.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), regla 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7; ADR-0010 (aprobado)
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Presentation (y tests de Simulation) · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-19, según el informe; la sesión lo reverifica antes de editar)**: `RegionMirror.cs:51` (`fillDepths`) y `ColumnChunkSet.cs:68` (`Math.Min(column.FillCount, _depthMax)`) vienen de números distintos; `RoadPlanController.cs:117` captura con `ChunksOf(_plan.Strokes)` mientras `Declare` (`:107`) y `Ask` usan `ChunksOf(StrokesSeen(_plan))`; `RegionMirror.cs:114-117` (`ForgetOutside`) asigna en cada `Apply`; `Publish_MergedPublications_KeepTheRegionOfTheLastStep` (`ToolRegionPublicationTests`) no fuerza la fusión (7 buffers libres).

## Criterios de aceptación
- [ ] CA-H035-1 (riesgo 1): la réplica no puede evaluar capas que el publicador no publicó: o `RegionMirror` toma su profundidad del mismo valor `column_fills_depth_max` que el publicador (un solo origen, el de `TerraformingParameters`), o `IsTooDeep` compara con el tope del publicador. Un test con réplica más profunda que el publicador y una columna por encima del tope da «demasiado profundo», no fills falsos.
- [ ] CA-H035-2 (riesgo 3): confirmar con un trazo en curso captura los mismos trozos que `Declare` y `Ask` (`StrokesSeen`); un test con un trazo en curso cuyo conjunto de trozos difiera del de los trazos confirmados confirma sin «have not arrived». La caché de `RegionOf` no se reasigna al alternar los dos conjuntos (o se prueba que no importa).
- [ ] CA-H035-3 (riesgo 4): `RegionMirror.Apply` no reserva memoria cuando no hay herramienta abierta (región vacía y conjuntos vacíos: sale antes) y no usa LINQ en el camino por publicación; test de 0 bytes en 100 llamadas, como CA-H032-5.
- [ ] CA-H035-4 (riesgo 5): un test fija que `Take` copia cada capa una sola vez (por ejemplo con un almacén contador) y devuelve la misma instancia mientras no cambian las cuatro versiones y otra al cambiar cualquiera de ellas.
- [ ] CA-H035-5 (riesgo 6): un test publica 8 o más pasos sin liberar para forzar la fusión: la región resultante es la del último paso y la réplica olvida el trozo del primero. Otro test cubre región cambiada con `HoldsUnsent` y otro pausa + instantánea + región nueva en la misma llamada a `PublishBetweenSteps`.
- [ ] CA-H035-6: el hash del día 1 12:00 sigue siendo `b8dd4e089ab7259d` (no cambia estado).

## Notas de implementación
- Riesgo 2 del informe (la réplica creada después de entregada la instantánea completa nunca recibe el relieve) NO se arregla aquí: lo comprueba la 018b-1, que monta la réplica en el valle. Se anota como criterio de la 018b-1 (que la instantánea llegue a la réplica antes de abrir la herramienta) si su ficha no lo recoge.
- Sugerencia menor del informe: un test del eje degenerado `Start == End` en `CaptureRoadReader` (`CaptureRoadReader.cs:66-69`); va aquí como test, sin tocar producción salvo que falle.
- TDD: cada criterio nace de un test que falla antes de la corrección. Los de CA-H035-4 y CA-H035-5 son huecos de test: si ya pasan, el «fallo inicial» se obtiene mutando la producción (volver a la copia doble; reducir a 7 buffers) y se anota la mutación; no se deja ese cambio.
- `[PREGUNTA: aplicada la recomendada — CA-H035-1 se resuelve con un solo origen del valor (la réplica lo recibe de `TerraformingParameters`); la 018b-1 construye `CaptureBuilder` con él]`

## Fuera de alcance
La instantánea completa y el host (018b-1); la conversión `PreviewResult → PlanSummary` (018b-1).

## Archivos
Producción: 3, con tope de 5.
- src/Presentation/Tools/RegionMirror.cs
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/CaptureBuilder.cs (solo si CA-H035-1 o la caché de `RegionOf` lo exigen; si no, 2)
- tests/Presentation.Tests/Tools/CaptureBuilderTests.cs, `RoadPlanControllerTests.cs`, tests/Simulation.Tests/Publication/ToolRegionPublicationTests.cs, tests/Simulation.Tests/Preview/CaptureReadersTests.cs (no cuentan)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que cada corrección. **Fallo inicial**: (lo rellena la sesión con la aserción que falla de cada criterio). · **Verde final**: (lo rellena la sesión).

## Dependencias
- Depende de: 028-033 (en `main`; 034 va en serie si toca los mismos tests).
- Choques: `RegionMirror.cs`, `CaptureBuilder.cs` y `RoadPlanController.cs`: ninguna otra historia abierta los toca hoy; la 018b-1 los usa.
- Desbloquea: 018b-1 (sin defectos abiertos de la revisión sobre los que construir).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el estado: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
