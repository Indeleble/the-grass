# Revisión previa: sesion/r1006-veg031 (historia vegetación 031, la cola del tinte verde)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1008-previa-r1006 (solo lectura, Opus) · **Diff**: `main...sesion/r1006-veg031` (`13d3815f7` refactor → `2294815ae` test → `5a613a46e` feat → `23f9ac50b` docs)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-27, commit `36b8cd056`): los tres hallazgos quedan arreglados. El test de vaciado anota las cifras sin exigirlas, hay test de cero reservas y `HasPendingWork` tiene su test y su línea para la 032b. En producción solo se añade esa propiedad; pasan los 25 tests de `Greenery` y `ValleyTerrainFeed`.

Un hallazgo medio y dos menores. Son los mismos tres puntos que cuentan como deuda solucionable. El código de producción no tiene ningún fallo de comportamiento; el medio está en un test.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `comprobar-deuda.ps1 -Rama` y `comprobar-historia.ps1`: sin hallazgos. `git diff --check`: limpio. La fusión con `main` no da conflictos.
- No se ha compilado ni se han pasado tests (hay dos sesiones compilando). Los resultados en verde son los que cita la ficha. Los hallazgos salen de leer el código.

## Hallazgos
1. **[MEDIO] El test de vaciado falla en cuanto se cambia la cuota, justo lo que la 032b puede tener que hacer.**
   - **Dónde**: `tests/Presentation.Tests/View/GreeneryFeedTests.cs:166`, `Assert.Equal((489, 720), (frames, (int)framesOfADay))`.
   - **Qué pasa**: 489 es el resultado con 32 trozos por fotograma, y 720 el de un día de 600 s a 50x. El criterio pide leer la cuota de `data/`, no repetirla, y **anotar** los fotogramas. Aquí quedan exigidos.
   - **Escenario**: la 032b mide la subida, no cabe en 2 ms y baja `grass_uploads_per_frame_max` a 28. Salen 559 fotogramas, con cota 563 y por debajo de 720: el criterio se cumple, pero el test falla. La 032b exige que «el test de vaciado de la 031 siga en verde» con la cuota bajada. También falla si se retoca `day_real_s` o la velocidad máxima.
   - **Arreglo**: quitar esa línea y escribir las cifras con `ITestOutputHelper`. Las aserciones de las líneas 160 a 163 ya cubren el criterio.
2. **[MENOR] Nada comprueba que subir el verde no reserve memoria.**
   - **Dónde**: `src/Presentation/View/GreeneryFeed.cs:52`; la ficha lo afirma en «Revisión de código».
   - **Qué pasa**: leyendo el código es cierto (búfer fijo del planificador, `Span` sobre la réplica). Pero `TerrainUploadPump`, `RoadFieldUploadPump`, `UploadScheduler` y `ViewMirror` tienen su test con `GC.GetAllocatedBytesForCurrentThread`, y esta cola no.
   - **Escenario**: un cambio que copie los trozos (`ToArray`) reservaría hasta 16 KB por fotograma durante los 8 s de cada vaciado, y ningún test lo vería.
   - **Arreglo**: un test que marque y suba en caliente con un destino que no guarde nada, y exija 0 bytes.
3. **[MENOR] Desde fuera no se sabe si queda verde por subir, y la sonda de rendimiento lo necesita.**
   - **Dónde**: `src/Presentation/View/GreeneryFeed.cs` (sin equivalente a `TerrainUploadPump.HasPendingWork`); `src/Presentation/View/ValleyTerrainFeed.cs:104` (`Frame` devuelve solo terreno); `src/Game/Valley/ValleyFrameProbe.cs:175-187`.
   - **Escenario**: con la 032b montada, la sonda da el calentamiento por terminado tras 60 fotogramas sin subir terreno, pero la cola inicial del verde dura unos 489. Las primeras medidas saldrían con el verde subiendo por debajo, en la misma historia que tiene que medir.
   - **Arreglo aquí**: exponer `HasPendingWork` en `GreeneryFeed`, con su test, y añadir a «Para la 032b» que el calentamiento espere a que sea falso. Hoy no afecta: nadie crea la cola todavía.

Los tres caben en la vía corta: un test, una propiedad de una línea y la ficha. No tocan la simulación ni `data/`.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| Réplica con las dos capas | Cumple. Los identificadores se atan a `VegetationViewLayers`. |
| Verde y seca juntas | Cumple. Con una sola capa cambiada suben las dos; con las dos, el trozo sube una vez. |
| Cuota propia | Cumple. Tiene su propio `UploadScheduler`; no comparte cupo con relieve y sustrato. |
| Lo cercano primero y tope | Cumple, con la nota de abajo sobre las regiones. |
| Trozo que vuelve a cambiar | Cumple. Espera, cambia y sube una vez con el dato nuevo. |
| Vaciado a 4 km | Cumple el código; el test, con el hallazgo 1. La cota vale para cualquier pivote: un fotograma que no llena la cuota ha agotado al menos una región. |
| Nada antes de `Built` | Cumple. Lo marcado espera y sube después. |
| Excavar sin retrasarse | Cumple. El relieve sube en el fotograma en que llega, con verde pendiente antes y después. |

**Orden entre regiones**: el test usa una sola región. Entre varias manda la región más cercana, así que cerca de una frontera puede subir antes un trozo lejano de la misma región que uno vecino de la otra. Es el orden que fija ADR-0017 D3, lo prueban los tests de `UploadScheduler` y la ficha lo dice. No es un hallazgo.

## Constructor de `ValleyTerrainFeed`
Correcto. `ValleyConsumers` agrupa los cuatro consumidores opcionales, como aconsejó la previa de la 088d4 para el séptimo. El refactor va en su commit, sin cambio de comportamiento, y las tres llamadas están adaptadas. La suscripción se hace antes de pedir la instantánea, así que no se pierde ningún trozo. No se da de baja, pero réplica, cola y `ValleyTerrainFeed` viven lo mismo.

## Montaje de la 032 y la 032b
- **032**: `IGreeneryTarget` basta. Da el índice del trozo, las dos capas y un cierre por lote; no obliga a reservar memoria y no expone tipos de Terrain3D. `GreeneryReplica` está en `Presentation`, así que cabe en `TerrainBuildSource`.
- **032b**: todo lo que necesita está a mano en `ValleyView.Start`: la cuarta salida de `NewMirror`, `TerrainView.Grass`, `_uploader.Layout` y `_terrain`. Nada sube antes de `Build`, porque `Frame` espera a `Built`.
- **Reconstrucción**: el terreno se construye una sola vez por `ValleyTerrainFeed`. No hay caso en que las texturas se vacíen y la cola no lo sepa.

## Lo comprobado sin hallazgo
- TDD: el commit de test va antes, con firmas inertes y fallos por aserción. Son 4 archivos de producción.
- `SkirtStaleness` y `TerrainUploadPump` ignoran las capas 8 y 9: el faldón no se rehace al cambiar la hierba.
- La réplica suma 8 MB a 4 km desde ya, aunque nadie la lea hasta la 032b. Lo pide el criterio.
