# Historia 035: Cruces de la réplica y la captura (tres correcciones y sus tests)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentation
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r312-herramientas-035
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
- [x] CA-H035-1 (riesgo 1): la réplica no puede evaluar capas que el publicador no publicó: o `RegionMirror` toma su profundidad del mismo valor `column_fills_depth_max` que el publicador (un solo origen, el de `TerraformingParameters`), o `IsTooDeep` compara con el tope del publicador. Un test con réplica más profunda que el publicador y una columna por encima del tope da «demasiado profundo», no fills falsos.
- [x] CA-H035-2 (riesgo 3): confirmar con un trazo en curso captura los mismos trozos que `Declare` y `Ask` (`StrokesSeen`); un test con un trazo en curso cuyo conjunto de trozos difiera del de los trazos confirmados confirma sin «have not arrived». La caché de `RegionOf` no se reasigna al alternar los dos conjuntos (o se prueba que no importa).
- [x] CA-H035-3 (riesgo 4): `RegionMirror.Apply` no reserva memoria cuando no hay herramienta abierta (región vacía y conjuntos vacíos: sale antes) y no usa LINQ en el camino por publicación; test de 0 bytes en 100 llamadas, como CA-H032-5.
- [x] CA-H035-4 (riesgo 5): un test fija que `Take` copia cada capa una sola vez (por ejemplo con un almacén contador) y devuelve la misma instancia mientras no cambian las cuatro versiones y otra al cambiar cualquiera de ellas.
- [x] CA-H035-5 (riesgo 6): un test publica 8 o más pasos sin liberar para forzar la fusión: la región resultante es la del último paso y la réplica olvida el trozo del primero. Otro test cubre región cambiada con `HoldsUnsent` y otro pausa + instantánea + región nueva en la misma llamada a `PublishBetweenSteps`.
- [x] CA-H035-6: el hash del día 1 12:00 sigue siendo `b8dd4e089ab7259d` (no cambia estado).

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
**Exigido**: test xUnit escrito antes que cada corrección.

**Fallo inicial** (2026-12-19; commits `2a600c8b` y `7e43a58e`, con el stub de la firma en `CaptureBuilder.cs`):
- CA-H035-1: `Build_AColumnAboveTheCapOfThePublisher_IsTooDeepEvenIfTheReplicaHasRoomForIt` → `Assert.Null() Failure: Value is not null` (la réplica, con 4 capas y un publicador con tope 2, capturó una columna de 3 rellenos con una capa nunca enviada).
- CA-H035-3: `Apply_WithNoToolOpen_ReservesNoMemory` → `Assert.Equal() Failure: Expected 0, Actual 50400` (bytes en 100 llamadas).
- CA-H035-4 (hueco de test, ya pasaba): mutación `RegionMirror.Copy` con `new CapturedChunk(...)` (copia doble) en lugar de `TakingOwnership` → `Build_CopiesEachLayerOfTheChunksOnce` falla con `Assert.InRange() Failure` (142 584 bytes fuera del rango). Mutación revertida. Los tests de misma instancia / otra instancia por cada una de las cuatro versiones (`Build_NothingChanged_GivesTheSameChunks_...`) ya pasaban y se quedan.
- CA-H035-5 (hueco de test, ya pasaba): mutación `BufferCount = 7` en `PublicationPool` → `Publish_MoreStepsThanBuffers_MergeIntoOne_...` y `PublishBetweenSteps_ANewRegionWhileTheBufferHoldsUnsent_...` fallan con `Assert.Equal() Failure: Expected 7, Actual 6`. Mutación revertida (`git checkout`). Los tests de región cambiada con `HoldsUnsent`, de pausa + instantánea + región nueva y `Apply_MergedPublications_ForgetsByTheRegionOfTheLastOne` (réplica) pasan.
- CA-H035-2: el test `Confirm_WithAStrokeInProgressInOtherChunks_CapturesWhatWasDeclared` PASA sin cambiar producción: ver abajo (el riesgo ya no se sostiene).

**Hallazgos de la reverificación (antes de escribir tests)**:
- Riesgo 1: SE SOSTENÍA, y más: `ColumnChunkSet` publica el recuento real de rellenos pero solo `depthMax` capas, así que una réplica con más capas que el publicador evaluaba capas nunca enviadas. La solución del prompt (pasar `TerraformingParameters` a `CaptureBuilder`) no es posible: `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` prohíbe ese tipo en Presentation (probado y revertido). `RegionMirror` cuenta ahora las capas de relleno que han llegado por trozo (`_fillsArrived`) y `IsTooDeep` compara con `min(capas de la réplica, capas llegadas)`: no necesita conocer el tope. El valor que pasa el host a `CaptureBuilder` sigue siendo de `TerraformingParameters` por convención, pero ya no es un requisito de corrección.
- Riesgo 3: YA NO SE SOSTENÍA. `PlanConfirmation.Confirm` llama a `plan.FinishStroke()` antes de pedir `LatestCapture`, así que `_plan.Strokes` ya contiene el trazo en curso y coincide con `StrokesSeen`; la caché de `RegionOf` no se reasigna porque los dos conjuntos son iguales. No se toca `RoadPlanController.cs`; queda un test de regresión.
- Riesgo 4: se sostenía y está corregido (salida temprana con los tres conjuntos vacíos, sin LINQ ni arrays por publicación).
- El informe leyó mal `AddRegionChunk`: se escribe también entre pasos (solo ignora el origen de la instantánea); los tests lo reflejan.
- Eje degenerado `Start == End` sin eje (sugerencia del informe): FALLA de verdad (`Stroke` lanza `ArgumentException: Two consecutive points of a stroke cannot coincide`, `CaptureRoadReader.cs:71`). Corregirlo exige tocar `src/Simulation/Preview/CaptureRoadReader.cs`, fuera de mis rutas reclamadas: no se toca; queda propuesto a la principal.

**Verde final** (2026-12-19): `dotnet build` 0 avisos; `dotnet format TheGrass.sln --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"` 1767 (Presentation) + 8607 (Simulation) en verde; lentas de `Publication` (1) en verde y `Preview` sin lentas; `comprobar-premisas.ps1` sin hallazgos. No se ejecuta SimCli (Presentation no cambia el estado: CA-H035-6 sin tocar el estado).

## Criterios cumplidos
- CA-H035-1 con otra solución (la réplica sabe qué capas le llegaron). CA-H035-2: ya no se sostenía; test de regresión. CA-H035-3, CA-H035-4 y CA-H035-5: cumplidos. CA-H035-6: no cambia el estado.
- El test del eje degenerado `Start == End` (sugerencia) NO está: falla y su arreglo es de `src/Simulation/Preview/`; pendiente de la principal.

## Revisión de código
Una pasada (sesión autora, sin subagentes; filtro sin modelo pasado: premisas, formato y batería rápida). `RegionMirror`: salida temprana en `ForgetOutside`, lista reutilizada y búsqueda lineal sobre `Span` sin LINQ; `_fillsArrived` es un array por trozo (sin asignación en llegada); el diccionario `_fillDepthOf` se construye una vez. Sin Godot, sin números de diseño. Los tests miden bytes de forma relativa (rango 1×–1,5× de la carga) para `Build`: sensible a un tamaño de `ColumnFill` distinto, que se calcula con `Unsafe.SizeOf`. Duplicación aceptada: los dos tests de fusión comparten el relleno de buffers en un auxiliar. Sin defectos abiertos. Sugerencias pendientes: el arreglo de `CaptureRoadReader` para `Start == End` (hallazgo del especialista, fuera de las rutas).

## Dependencias
- Depende de: 028-033 (en `main`; 034 va en serie si toca los mismos tests).
- Choques: `RegionMirror.cs`, `CaptureBuilder.cs` y `RoadPlanController.cs`: ninguna otra historia abierta los toca hoy; la 018b-1 los usa.
- Desbloquea: 018b-1 (sin defectos abiertos de la revisión sobre los que construir).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el estado: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
