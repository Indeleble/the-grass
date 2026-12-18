# Historia 015a: Los lectores de la captura: red y terreno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r277-herramientas-015a
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: primera mitad de la [015](historia-015-captura-del-mundo-para-un-plano-de-caminos.md) (D114, vista previa).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5; «Se valida la física, no el agua del momento»
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 (`WorldCapture`: trozos copiados y referencias a los objetos publicados; lleva el paso) y D8 (los lectores de la captura viven en `TheGrass.Simulation.Preview` y se prueban contra los del estado).
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-16; ampliado contra main el 2026-12-17)**: `IWorldReaders` pide `IRoadNetworkReader` e `ITerrainReader`; `RoadStateReaders` no ofrece `Water` (queda en `null`); la columna de la región se publica por trozo (014b); la red publicada la da 013a. La tasación (015b-2) llama a `Occupancy` e `IsColumnLocked` (`WorkOrderValidation.cs:285` y `:290`) y lee encargos, muros y acopios: lo primero lo publica [022](historia-022-ocupacion-y-bloqueo-por-canal-publicados.md) y lo segundo, [023](historia-023-ordenes-muros-y-acopios-publicados.md). No hay lectores sobre lo publicado.

## Criterios de aceptación
- [x] CA-H015a-1 (`WorldCapture_KeepsTheStep…`, `WorldCapture_IsACopy…`, `CapturedChunk_ACellWithMoreFillsThanLayers_IsRefused`): `WorldCapture` es inmutable, lleva el paso de la publicación de la que sale, los trozos de relieve, columna, ocupación y bloqueo por canal que recibe, la referencia a la red publicada (013a) y la referencia a los encargos, muros y acopios publicados (023). Esta historia solo los guarda y los expone; quien tasa con ellos es 015b-2.
- [x] CA-H015a-2 (`RoadReader_Gives…`, `RoadReader_SectionsNear_…`): el lector de red de la captura da los mismos nodos, tramos (con tipo y estado), ejes y tramos cerca de un rectángulo que la red del estado en ese paso.
- [x] CA-H015a-3 (`TerrainReader_GivesTheSurfaceOccupancyAndLock…`, `TerrainReader_GivesTheColumn…`): el lector de terreno de la captura da la misma cota del suelo, la misma columna (capa superior, rellenos de abajo arriba y fondo), la misma `Occupancy` y el mismo `IsColumnLocked` que el lector del estado en cada celda de los trozos capturados.
- [x] CA-H015a-4 (`TerrainReader_ACellOfAChunkNotCaptured_…`): leer una celda de un trozo que no está en la captura lanza un error que nombra el trozo; nunca devuelve un valor por defecto (tampoco «sin ocupar» ni «sin canal»).
- [x] CA-H015a-5 (`Readers_OfferNoWater_…`): los lectores de la captura no ofrecen agua (`IWorldReaders.Water` es `null`, igual que en `RoadStateReaders`).

`[PREGUNTA: aplicada la recomendada: la captura no lleva la profundidad del agua de hoy. La réplica de Presentation solo tiene el techo de agua por trozo y ninguna regla de un plano de caminos lee el agua (caminos, regla 9); la nota de agua se limita a la cota del suelo. Publicar la profundidad por celda queda para la historia que dibuje o explique el agua en la vista previa]`
`[PREGUNTA: aplicada la recomendada: la ocupación y el bloqueo por canal entran en la captura como capas de la región (022) y los encargos, muros y acopios como un objeto publicado por referencia (023); los demás miembros de ITerrainReader que la tasación no usa (filas de canales, entidades) lanzan NotSupportedException. Si al implementar 015b-2 aparece otro miembro que la tasación sí usa, se amplía su publicación, no se le da un valor por defecto]`

## Archivos
Producción: 4.
- src/Simulation/Preview/WorldCapture.cs (nuevo)
- src/Simulation/Preview/CaptureReaders.cs (nuevo: `IWorldReaders` sobre la captura)
- src/Simulation/Preview/CaptureRoadReader.cs (nuevo)
- src/Simulation/Preview/CaptureTerrainReader.cs (nuevo)
- tests/Simulation.Tests/Preview/CaptureReadersTests.cs (nuevo; no cuenta)

## Fuera de alcance
Publicar lo que falta (022, 023 y 024); el lector de movimiento de tierras (015b-2); montar la captura desde la réplica y declarar la región (015b-3); planos de terreno, muros y acequias.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CaptureReadersTests"` con solo firmas: 11 de 12 fallan por aserción, p. ej. `RoadReader_GivesTheNodesSectionsAxesAndSectionsNear…` y `TerrainReader_GivesTheColumnOfEveryCellOfTheChunks` → `Assert.Equal() Failure: Values differ`; `RoadReader_SectionsNear_…` → `Assert.Equal() Failure: Collections differ`; `TerrainReader_ACellOfAChunkNotCaptured_…` → `Assert.Throws() Failure: No exception was thrown`; `WorldCapture_IsACopy_…` → `Assert.Equal() Failure: Values differ`. Los que lanzan `NotSupportedException`/`NotImplementedException` son las firmas aún sin cuerpo (`Chunks`, `Chunk`, `Shape` del lector, `CaptureReaders.Roads/Terrain`). · **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 1615 y Simulation 8552 pasan, 0 fallan (antes de añadir el test de validación de `CapturedChunk`); `--filter "FullyQualifiedName~Preview"`: 19 pasan. Build sin warnings, `dotnet format --verify-no-changes` OK, `comprobar-premisas.ps1` sin hallazgos. No hay pruebas lentas en `Preview`. Hash de estado sin cambio (nada se monta en la raíz; no hace falta SimCli).

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada: la publicación no lleva el `Stroke` de un tramo; `CaptureRoadReader.Section` lo da como la polilínea del eje muestreado (sagita 0), sin puntos repetidos]` en `CaptureRoadReader.cs`.
- `[PREGUNTA: aplicada la recomendada: la entrada de `WorldCapture` son `CapturedChunk` (copias de las capas de un trozo: relieve, ocupación, bloqueo y columna como se publican) y `CapturedObjects` (red y encargos publicados); 015b-3 los monta desde la réplica]` en `WorldCapture.cs`. Los tipos auxiliares (`ChunkGroundLayers`, `ChunkColumnLayers`, `CapturedChunk`, `CapturedObjects`) viven en el mismo archivo para no pasar de 4 archivos.
- Un trozo repetido, un trozo con otro tamaño que el publicado, o una celda con más rellenos que capas de profundidad se rechazan al construir (frontera de entrada).
- `CapturedChunk.Column` asigna el array de rellenos de la celda en cada lectura (vida de la captura); si la tasación lo lee en caliente, se cachea entonces.
- El test de validación de rellenos se añadió junto con su código en el mismo commit `fix`, tras la revisión.

## Revisión de código
Una pasada de `/revisar-codigo` por la propia sesión (sin subagentes), tras el filtro sin modelo (`comprobar-premisas.ps1` sin hallazgos; batería rápida en verde). Veredicto: **aprobada**.
- Arquitectura: C# puro en `Simulation/Preview`, sin Godot; los lectores solo consultan; la captura no se serializa ni entra en el hash. Sin valores de diseño en el código.
- Determinismo: `WorldCapture` ordena los trozos por número y solo usa el diccionario para buscar; ninguna iteración depende del orden de un `Dictionary`.
- Defecto corregido en la revisión: una celda con más rellenos que capas de profundidad habría dado `IndexOutOfRangeException` al leer; ahora se rechaza al construir `CapturedChunk` (con test).
- Sugerencias (no bloquean): (1) `CapturedChunk.Column` asigna un array por lectura; cachear si 015b-2 lo lee en caliente. (2) El `Stroke` de `Section` es la polilínea del eje, no el trazo dibujado (decisión propia anotada); si una regla de 015b-2 necesita el trazo real, hay que publicarlo en 013a.
- Test: compara contra el lector del estado en las 1024 celdas, con relieve en pendiente, dos rellenos apilados y un canal; no hay prueba lenta.

## Dependencias
- Depende de: 013a, 022 y 023 (todas Hechas; no espera a 024); 014b (hecha). No espera a 013b ni a montaje. Sin choque de archivos con ninguna otra historia de la ruta: puede ir en paralelo con montaje y con 013b, y en serie con 015b-1 solo si esta toca `IWorldReaders`, que no toca.
- Desbloquea: 015b-2 y 021b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Lectores nuevos; el hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS
