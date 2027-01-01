# Historia 055: La partida nace con su primera lámina publicada

> **Épica**: terraformacion (congelada: solo defectos con test) · **Estado**: Hecha (2027-01-01) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: XS
> **Rama**: `sesion/r1219-caudal`
> **Origen**: hallazgo M3 de `production/informes/revisiones/previa-r1219-caudal.md` (repaso r1255)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 5 y 14 · **ADR**: ADR-0016 y ADR-0024 D2 (aprobados)

## Problema
Hasta que se publica la primera lámina (cierre del día 1 más R pasos), `PublishedStockpileWater.DepthMm` da 0 en todo el mapa. El asentamiento ya calcula la foto del río, pero solo la usa para los estados de celda. Ese primer día, lo excavado puede amontonarse dentro del río.

## Sitios que deciden por la lámina (por lectura, sobre `b9766cda5`)
Todos los montados leen el mismo `PublishedStockpileWater`; publicar la foto al asentar los arregla a la vez.

| Sitio | Qué falla el día 1 sin lámina |
|---|---|
| `StockpileSurplus.IsFree` | El montón automático nace en el río (M3) |
| `UnderwaterProcess` | Los cortes y vaciados bajo agua no se paran (regla 14) |
| `Stockpiles.EvaluateWater`, al colocar y en cada paso | Un acopio puesto en el agua no consta como mojado: se prepara, recibe y se vacía |
| `ClosingSurroundings.IsUnderWater` | El talud que cierra una orden cancelada se hace bajo el agua |

No les afecta: `StockpileSheetRequests` (lee el resumen, que se publica desde el paso 1), el techo de agua de la cámara (tiene su resumen inicial) y la vegetación (lee los estados de celda, ya evaluados al asentar).
Sin montar todavía: `CellExtractionQuery`, y en caminos `SiteWaterProcess` y `WearLayer`. El primero usa el mismo puerto; los de caminos necesitarán agua desde el paso 0 cuando se monte el suyo.

## Criterios de aceptación
- [x] CA-H055-1: partida asentada, sin ningún paso: hay lámina publicada, es la del agua asentada y su paso es el 0. — `Settling_PublishesTheSettledWaterAsTheSheetOfStepZero`
- [x] CA-H055-2: el día 1, sin acopios, lo excavado junto al río nace en una celda sin agua visible. — `OnTheFirstDay_AnAutomaticStockpileIsNotBornInTheSettledRiver`
- [x] CA-H055-3: el día 1, un corte pendiente bajo el río pasa a esperar bajo agua, y un acopio colocado en el cauce consta como mojado. — `OnTheFirstDay_ACutUnderTheSettledRiverWaitsUnderWater`, `OnTheFirstDay_AStockpilePlacedInTheSettledRiverIsWet`
- [x] CA-H055-4: guardada antes del primer cierre y cargada, la partida conserva la lámina y el hash, también al seguir jugando. — `ASettledGame_SavedLoadedAndContinued_KeepsItsFirstSheetAndTheHash`

## Archivos
Producción: 2 (con ellos, 9 en la rama).
- `src/Simulation/Water/WaterPublication.cs`: `PublishFirst`, que pone la primera lámina.
- `src/Simulation/Session/SessionWaterSettlement.cs`: una sola foto para la publicación y para los estados de celda.

Tests: `SessionWaterSettlementTests.cs` y `SessionTerraformingTests.cs`, en `tests/Simulation.Tests/Session/`. `IsolatedTrenchTests` y `ValleyRiverDepthTests`, que asientan el agua, van en las lentas de `Session` y `Water`.

## Notas
- La lámina ya entra en el hash y en el guardado (`WaterPublication.WriteState`): no cambia el formato, pero sí el hash de las 12:00.
- Descartado, para no rodear el reclamo: guardar la foto en `Session` y leerla mientras no haya lámina. Pediría un segundo estado guardado con el mismo dato, o recalcularlo al cargar.

- `WaterDiagnosticsLog` ya preveía una lámina del paso 0: no cambia.

## Evidencias
**Fallo inicial** (`8b922a4c1`; 5 fallan de 52):
```
OnTheFirstDay_AnAutomaticStockpileIsNotBornInTheSettledRiver: Assert.Equal() Failure
Expected: [CellIndex { Value = 169 }]  Actual: [CellIndex { Value = 138 }]   (138 está en el cauce)
OnTheFirstDay_ACutUnderTheSettledRiverWaitsUnderWater: Expected: Underwater  Actual: Finished
OnTheFirstDay_AStockpilePlacedInTheSettledRiverIsWet: Expected: True  Actual: False
ASettledGame_SavedLoadedAndContinued_… y Settling_PublishesTheSettledWater…: Assert.IsType() Failure: Value is null
```
En el primer commit de tests (`e4e6fd89e`), el del corte miraba el tramo 1, un talud de la orilla seca; `8b922a4c1` lo busca por su celda, y el rojo de arriba se repitió con él, sin la implementación.

**Verde final**: sobre `f2de0101e`. `dotnet format` limpio. Rápidas de la solución: 3.826 de presentación y 12.267 de simulación pasan, 0 fallan, 1 omitido. Lentas en Release: `Session` 40, `Water` 140 (5 omitidas), `Terraforming` 16 y `SimCli` 30, 0 fallan. SimCli con río, `--seed 1`: 12:00 `535b9d6f9013378b` (antes `5a0b7be9894687bc`), 24:00 `4196cf8193ad2ac0` (antes `be5d36707f9f0b0f`), sin rechazos ni violaciones de conservación.

## Decisiones propias
- Los tests de las obras usan un cauce pequeño y quieto, medio metro de hondo, y no el valle entero: el asentamiento es el de la partida.

## Revisión de código
Autorrevisión: no hay estado nuevo ni cambia el formato del guardado; la lámina del primer cierre sustituye a la inicial como a cualquier otra. Una partida sin río se entrega sin lámina, como antes. Falta el repaso independiente (toca `src/Simulation`).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Las líneas base ya caducan con la rama: renovarlas necesita el sí del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia el dibujo.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: solo logica; el usuario acepta cerrarlas.
