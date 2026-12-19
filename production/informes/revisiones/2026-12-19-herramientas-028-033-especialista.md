# Revisión especialista: herramientas 028-033 (sin leer fichas)

Alcance: commits dcabfc9a, bd65db24, 8fa9e09f, 8e564566, 0594be31 y sus tests. No he ejecutado tests; todo es lectura.

## Defectos reales
Ninguno que rompa el resultado de una ejecución normal. Las rutas de pausa, instantánea completa y región en la misma llamada son coherentes:
- `AddRegionChunk` ignora `StateOnly` (`PublicationWriter.cs:120-127`).
- `PublishToolRegion` actualiza `_columnSent` en la misma llamada.
- `ViewMirror.Apply` aplica la instantánea antes de los trozos y las capas de región ignoran el origen.
- `Merge` conserva `_chunks` y se queda con la última región (`StepPublication.cs:91-101`). La réplica olvida por la región de esa publicación, igual que el publicador.

## Riesgos
1. Sin guarda entre la profundidad de la réplica y la del publicador. NO VERIFICADO en ejecución; sí en lectura.
   - `RegionMirror.cs:51` (`fillDepths`) y `ColumnChunkSet.cs:68` (`Math.Min(column.FillCount, _depthMax)`) vienen de números distintos. `column_fills_depth_max` es 8 en `data/world/terraforming/terraforming.jsonc:36`. Nadie en `src/` construye `CaptureBuilder` todavía, así que el host puede pasarle otro valor.
   - Si `fillDepths > depthMax` y una columna tiene `FillCount` mayor que `depthMax`, `IsTooDeep` (`RegionMirror.cs:88`) da false. `Copy` toma `counts.Max()` capas (`:156,163`) y las capas por encima de `depthMax` nunca se publicaron: son ceros o restos. `CapturedChunk` solo comprueba `FillCount.Max() <= FillsByDepth.Count`, que se cumple, así que se evalúa con fills falsos.
   - El único test con profundidad (`CaptureBuilderTests.cs:198`) usa profundidad 2 en ambos lados. Falta un test que fije `fillDepths == depthMax`, o que `IsTooDeep` use el tope del publicador.
2. La instantánea completa de la que depende el relieve de la réplica. NO VERIFICADO.
   - `_relief` no ignora el origen y `HasArrived` exige relieve. `PublishRelief` solo envía el trozo del paso en que se editó (`TerrainPublisher.cs:71`). Si el `RegionMirror` se crea o se vacía tras entregarse la `FullSnapshot` (`_full.Delivered()`, `PublisherRegistry.cs:125`), el relieve no llega nunca y `Build` falla con "have not arrived".
   - Hay que comprobar que el host aplica a la réplica la misma publicación que contiene la instantánea y que la pide en su interés antes de abrir la herramienta.
3. `CaptureOf` de confirmación usa otros trozos que `Declare`. VERIFICADO en lectura.
   - `RoadPlanController.cs:117` usa `ChunksOf(_plan.Strokes)`, mientras que `Declare` (`:107`) y `Ask` usan `ChunksOf(StrokesSeen(_plan))`. Si difieren (trazo en curso), la confirmación pide trozos no declarados y falla con "have not arrived".
   - Además `RegionOf` (`CaptureBuilder.cs:118`) tiene caché de un solo elemento: alternar los dos conjuntos reasigna `_region` y `_regionPlan`.
   - `Region` solo se escribe en `Declare`, así que la región declarada no se corrompe.
4. `ForgetOutside` asigna memoria en cada `Apply`, aunque no haya herramienta abierta. VERIFICADO.
   - `RegionMirror.cs:114-117`: tres `Where`/`Concat`/`ToArray` más `region.Contains` lineal, en cada publicación (cada paso). `IsTooDeep` y `Copy` también hacen `.ToArray()`, pero solo al cambiar el plano. La regla de ausencia de asignación por fotograma solo se probó para `Declare` (`CA-H032-5`).
   - Con la región vacía y los tres `HashSet` vacíos habría que salir antes.
5. `Take` sin test que fije "una sola copia por capa". VERIFICADO.
   - No hay ninguna aserción de que `Copy` copie cada capa una vez. Lo único que hay es `TakingOwnership` en `CaptureReadersTests` (CA-H032-5: que no copia de nuevo), y no prueba que `RegionMirror` lo use.
   - Si alguien cambia `TakingOwnership` por el constructor público, todo sigue en verde con el doble de copias.
   - Tampoco hay test de que `Take` devuelve la misma instancia sin cambios y otra tras cambiar cualquiera de las cuatro versiones.
6. La fusión de publicaciones no se fuerza en ningún test. VERIFICADO.
   - `Publish_MergedPublications_KeepTheRegionOfTheLastStep` (`ToolRegionPublicationTests`) hace dos `Publish` con 7 buffers libres: no hay fusión. Las aserciones `[0]==[3]` y `[^1]==[4]` pasan sin que `Merge` se ejecute.
   - El test no prueba lo que dice. Hay que publicar 8 o más pasos sin liberar para forzar `_merging`, y comprobar que la región resultante es la última y que el trozo del primer paso sigue y se olvida en la réplica.
   - Tampoco hay test de región cambiada con `HoldsUnsent`, ni de pausa más instantánea más región nueva en la misma llamada a `PublishBetweenSteps`.
7. Test 032 `Signature_ChangesWhen...`: la parte "no cambia" depende de que `PublishAndApply(9, [])` no comparta un objeto nuevo de red o tierras. NO VERIFICADO. Si lo hiciera, `CaptureSignature` (igualdad por referencia, `CaptureBuilder.cs:16`) cambiaría y la prueba fallaría, no pasaría en falso. El riesgo real es el inverso: un host que republique la red por paso reevaluaría siempre.

## Sugerencias
- `CaptureRoadReader.cs:66-69`: el fallback a la recta entre nodos con `Start == End` da un `Stroke` de dos puntos iguales. Falta un test del caso degenerado (el 033 solo cubre eje vacío).
- `RoadPlanController.cs:113`: `typeId: 0` y `Types[0]` son un índice de tabla (PREGUNTA ya anotada). No es número de diseño.
- Commits de test con cambios de `src/`: `6b2957ea` mete el cambio funcional de `TerrainPublisher`/`SessionProcesses` (firma con `columnFillsDepthMax`) y `b6df5eee` deja un stub (`_step * 0`). Es aceptable como firma que compila. Que el fallo inicial de `6b2957ea` sea una aserción y no "no compila" depende de la ficha, que no he leído.
- `ViewMirror` y `MirrorLayer`: sin hallazgos. Los índices están comprobados con `Check` y `(uint)`, y no se captura ningún `ReadOnlySpan` entre llamadas.
- `StepPublication.ToolRegionChunks` pasa por `Readable`, así que leerlo tras `Release` lanza excepción. `RegionMirror.Apply` lo lee dentro de la ventana válida. Correcto.
- Determinismo en `Simulation`: sin hallazgos. `TerrainPublisher` y `ColumnChunkSet` iteran índices; `ColumnFillsDepthMax` viene de `data/` y no afecta al estado.
- `PublicationPool`: sin hallazgos. `Release` hace `ForbidReading` fuera del cerrojo y después empuja a `_free`, y `Submit` fija `_merging` bajo cerrojo. Las redes y tierras compartidas son clases normales (no `PooledSnapshot`), así que `CaptureBuilder` puede conservarlas tras liberar la publicación.

## Veredicto
APROBADO CON SUGERENCIAS (cerrar antes los riesgos 1, 3 y 6; el 5 y el 6 son huecos de test, no de código).
