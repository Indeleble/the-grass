# Revisión previa: r806-terraformacion-050 (`main...sesion/r806-terraformacion-050`, `8f4617ff`)

> **Fecha**: 2026-12-25 · **Sesión**: r807 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `6649d712`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3 (los tres hallazgos)

El cálculo es correcto y cumple la decisión del usuario: la cara y el trabajo siguen la línea dibujada. Los tres hallazgos de la 1.ª pasada están corregidos. Quedan tres menores, que salen del motivo nuevo `malformed_order` y del cambio de nombres; ninguno cambia lo que ve hoy el jugador.

## Hallazgos abiertos
1. **Menor. El código 12 ya estaba ocupado** (`ConfirmWorkOrder.cs`, `MalformedOrder`, y `ExtractCell.cs:37-42`). `ExtractionRejections` usa 11, 12 y 13, y su comentario dice que van «above those of WorkOrderRejections», porque la consulta de extracción responde con las dos familias. `WallTooLow` (11) ya chocaba en `main` desde la 088d0; esta rama añade el choque del 12.
   - Escenario: una extracción con profundidad 0 devuelve 12 (`NoDepth`). Quien la traduzca con `WorkOrderRejections.IdOf` obtiene `malformed_order`; con agua (11), `wall_too_low`. Hoy no lo hace nadie y la extracción no emite los motivos de muro: por eso es menor.
   - Arreglo: numerar los de extracción en un rango propio, como `DemolishWallRejections` (101 a 104), por ejemplo 201 a 203, y corregir el comentario. Test antes: `IdOf` da `null` para los tres motivos de extracción.
2. **Menor. Los textos de rechazo describen la lista antigua** (`TerrainRejectionTexts.cs`, comentario de `KeysById`, y `TerrainRejectionTextsTests.cs`, `LastCode = 10`). El comentario dice que hay un texto por cada código, «1 to 10», y que `wall_too_low` «will give». Ya son 12, y el 12 no tiene texto a propósito. Los tests no lo fijan: un código 13 sin texto pasaría sin aviso.
   - Arreglo: poner al día el comentario; `LastCode = 11`, sin añadir `wall_too_low` a mano; y un caso que fije que `malformed_order` da el texto general.
3. **Menor. Las fichas citan `CheckWalls`, que ya no existe**: ahora son `FaultOfWalls` y `FaultOfWall`. Está en la 050 (líneas 26, 32 y 74) y en la 050c, `Lista` (líneas 19 y 27), que manda cambiarlo.

Los hallazgos 1 y 2 añaden 2 archivos de producción a los 5 de la ficha y pasan del límite de 6: hace falta una ficha de arreglo en la misma rama. Hay que reclamar `ExtractCell.cs`, `TerrainRejectionTexts.cs` y `TerrainRejectionTextsTests.cs`; ahora no los tiene nadie.

## Corregido desde la 1.ª pasada
- **Vista previa y envío**: `CheckShape`, `Evaluate`, `PlannedSectionsOf` y los lotes comparten `ConfirmWorkOrder.FaultOf`. Cierra la clase entera: los 12 fallos de forma, solos y en lote, con su test antes.
- **Reparto**: una sola función, `GridResolve.ShareOfLength`; la acequia conserva su límite de `ushort` sobre el valor en 64 bits.
- **Glosario**: versión 7, códigos 1 a 12 y `malformed_order`.

## Comprobado y conforme (por lectura)
- **Octantes y sentidos**: el largo no depende de la orientación; tests en 16 direcciones y con las caras opuestas. Dibujar al revés invierte el reparto: 1 mm como mucho por celda.
- **Determinismo**: solo enteros, producto en 64 bits, sin orden de diccionario. El `SinCos` está solo en los tests.
- **Guardado**: códec simétrico, también en lotes; las versiones 1 a 6 se leen sin largo. El estado y su hash no cambian.
- **Caminos**: sus encargos pasan ahora por la comprobación de celdas repetidas y no por la de encargo vacío. Sus celdas salen sin repetir (`RoadPlanSurface.Strip`, `JunctionPlatform.Lay`): no aparece ningún rechazo nuevo.
- **Filtro**: `comprobar-premisas` y `comprobar-historia`, sin problemas. Test antes que arreglo y refactor aparte. Sin conflictos con `main` (`d96ff70d`). Los verdes son los que declara la ficha; no he ejecutado tests.

## Apuntado, con destino
- **TD-482** (EXACTA): la demolición y la piedra comprometida aún miden por orientación; lo recoge la 050b, `Lista`. **TD-418** (EXACTA por `ChannelResolve.cs`): son medidas con SimCli, ajenas a este cambio.
- **Para la principal**: la fila de la 050 en la épica sigue `Lista`; la línea 612 de la especificación (aprobada) se propaga con la 050b; la ficha deja una `[PREGUNTA]` al usuario sobre los motivos.
