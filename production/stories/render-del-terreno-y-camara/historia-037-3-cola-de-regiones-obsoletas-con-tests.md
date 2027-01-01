# Historia 037-3: Cola de regiones obsoletas en Presentation, con sus tests

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: revisión independiente r341 (`production/informes/revisiones/2026-12-19-render-subida-revision-independiente.md`): 1 medio y 1 menor sobre la 037-2.
> **Especificación**: `mundo/render-del-terreno-y-camara` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] CA-H037-3-1: la decisión de qué región refresca antes sus mipmaps (la que más lleva esperando), hoy en `Terrain3DView.cs:163-204`, pasa a una pieza de `Presentation` sin Godot, `StaleRegionQueue`, que el nodo solo consulta.
- [ ] CA-H037-3-2 (era CA-H037-2-3): test con 3 regiones que se ensucian por turnos: ninguna espera sin límite, y el vaciado de 4096 trozos termina en ≤ 147 fotogramas.
- [ ] CA-H037-3-3 (era CA-H037-2-4): una región se refresca después de su última escritura de color, nunca antes.
- [ ] CA-H037-3-4: `RefreshColourMipmaps` falla (aserción o excepción de depuración) si quedan escrituras sin subir (`_pending`) al bajar `edited`.
- [ ] CA-H037-3-5: el comportamiento visible no cambia; sin reservas nuevas por fotograma.

## Archivos
Producción: 3 (recontados contra el código actual el 2026-12-19; ≤ 5, sin corte).
- src/Presentation/View/StaleRegionQueue.cs (nuevo). `src/Presentation/Terrain` no existe: la pieza va junto a `TerrainUploadPump`, en `src/Presentation/View` (namespace `TheGrass.Presentation.View`). `[PREGUNTA: aplicada la recomendada: carpeta View, sin carpeta nueva; el usuario lo confirma al integrar]`
- src/Game/Terrain/Terrain3DView.cs (consulta la cola y añade la comprobación)
- src/Presentation/View/ITerrainColourTarget.cs (solo documenta el invariante en el puerto)
- Tests (no cuentan): tests/Presentation.Tests/View/StaleRegionQueueTests.cs

## Evidencias
**Exigido**: TDD; «Fallo inicial» con aserción (firmas primero). Remedir en reposo la sonda sigue pendiente aparte.

**Fallo inicial** (real, commit `fe248053`, firmas compiladas con cuerpos que no hacen nada): 6 de 10 tests fallan por aserción, p. ej. `PickOldest_RegionsWrittenInTurn_GoesInTheOrderTheyWaited` (esperado 2, real 0), `MarkWritten_AfterTheRefreshOfThatRegion_WaitsAgainAfterTheOthers` (esperado `[2, 1]`, real `[0, 0]`), `PickOldest_ARegionWrittenAgainWhileWaiting_KeepsItsPlace` (esperado 5, real 0) y `Pump_ThreeRegionsDirtiedInTurns_NoneWaitsBeyondTheBound` (sin refrescos). El test de 4096 trozos pasa también con la firma vacía, porque ningún mip queda pendiente: solo vigila la cota ≤ 147 de la bomba (128 fotogramas de trozos + 19 de mips) frente a cambios futuros.

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 1862 y Simulation 8672 en verde; `StaleRegionQueueTests` 10/10; `comprobar-premisas.ps1` sin hallazgos; `dotnet format --verify-no-changes` limpio; 0 warnings. Commits: `fe248053` test, `44d5106c` feat cola, `60ad36f2` refactor adaptador (aparte), `01ed4580` feat comprobación.

**CA-H037-3-4**: la comprobación (`InvalidOperationException` si `_pending` no está vacío) vive en `Terrain3DView`, que depende de Godot y no se puede ejercer en `Presentation.Tests`; verificada por lectura. Por el lado del llamador, el doble `RegionModel` de los tests de la bomba imita el invariante (marca en `UploadChunk`/`UploadColours`, se quita en `CommitUploads`, y `RefreshColourMipmaps` lanza si sigue activa), así que los tests de la bomba lo vigilan; test directo `RegionModel_RefreshBetweenWriteAndCommit_Throws`. Pendiente para quien pueda ejecutar la sonda: ver que no salta en la medición.

**Arreglos de la revisión previa (commits `a73761d5` test, `e20c0b6b` fix)**:
- Hallazgo 1: `Terrain3DView.CreateTerrain` vuelve a llamar a `_stale.Clear()` junto a los demás reseteos. Verificado por lectura (Godot); la cola reutilizable tras `Clear` la cubre `Clear_ThenWrites_WaitsInTheNewOrder`.
- Hallazgo 2: el test de 4096 trozos añade `Assert.InRange(Refreshes, 1, 147)`. **Fallo inicial** por mutación (`MarkWritten` siempre sale sin anotar): `Assert.InRange() Failure: Range (1 - 147) Actual: 0`. Mutación revertida.
- Hallazgo 3: ver CA-H037-3-4. La mutación sobre la bomba (llamar a `RefreshColourMipmaps` antes de `CommitUploads`) no se pudo hacer: `TerrainUploadPump.cs` no está en los reclamos de la sesión. Se comprobó el invariante del doble con el test directo; la mutación de la bomba queda para la principal o el revisor.
- Verde final: rápidas Presentation 1864 y Simulation 8672 en verde; premisas sin hallazgos; `dotnet format --verify-no-changes` limpio.

**CA-H037-3-5**: sin cambio visible; la cola no reserva tras el constructor (test `PickOldestAndMark_InTheSteadyState_AllocateNothing`). Sin captura (no aplica).

## Revisión de código
Pasada propia tras el filtro (premisas sin hallazgos, batería rápida en verde); sin subagentes.
- **`StaleRegionQueue`**: sin Godot, determinista, solo índices enteros; `_waitingSince` y `Count` se dimensionan en el constructor, sin reservas después (test de 0 B). El recorrido por índice con `<` estricto da el desempate por el índice menor sin código aparte. `CA1711` (sufijo `Queue`) se suprime con motivo: es una fila por antigüedad, no una cola de `System.Collections` (nombre fijado por la ficha).
- **Adaptador**: `Terrain3DView` convierte índice ↔ `Vector2I` en `RegionIndex`/`LocationOf` y ya no decide nada; `_refreshBatch` es un `int[]` fijo. La comprobación de `_pending` va antes de elegir regiones, así no se baja ninguna marca con escrituras sin subir. `Build` limpia la cola tras `UpdateAllMaps`.
- **Menores**: `PickOldest` sigue siendo O(regiones × regionsMax) (irrelevante con tope 1). CA-H037-3-4 cubierto por el lado del llamador con el doble de la bomba; la excepción del adaptador depende de Godot.
- **Revisión independiente previa** (`previa-r344-render-037-3.md`): 3 menores, los tres arreglados en la rama (ver Evidencias). Pendiente el repaso del revisor.

## Dependencias
- Depende de: 037-2 (Implementada, integrada). Específico de shaders: no.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (sin cambio visible esperado)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
