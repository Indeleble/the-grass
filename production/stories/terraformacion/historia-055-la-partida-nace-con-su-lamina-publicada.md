# Historia 055: La partida nace con su primera lámina publicada

> **Épica**: terraformacion (congelada: solo defectos con test) · **Estado**: Bloqueada (`src/Simulation/Water/*` lo tiene reclamado `r1238-031-032`) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: XS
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
- [ ] CA-H055-1: partida asentada, sin ningún paso: hay lámina publicada, es la del agua asentada y su paso es el 0.
- [ ] CA-H055-2: el día 1, sin acopios, lo excavado junto al río nace en una celda sin agua visible. Fallo inicial: nace en el cauce.
- [ ] CA-H055-3: el día 1, un corte pendiente bajo el río pasa a esperar bajo agua, y un acopio colocado en el cauce consta como mojado.
- [ ] CA-H055-4: guardada antes del primer cierre y cargada, la partida conserva la lámina y el hash.

## Archivos
Producción: 2 (con ellos, 9 en la rama).
- `src/Simulation/Water/WaterPublication.cs`: un método interno que ponga la primera lámina. **Reclamado por `r1238-031-032`**, que no lo ha tocado ni en sus commits ni en su árbol (2026-12-31).
- `src/Simulation/Session/SessionWaterSettlement.cs`: usar una sola foto para la publicación y para los estados de celda.

Tests: `SessionWaterSettlementTests.cs` y `SessionTerraformingTests.cs`, en `tests/Simulation.Tests/Session/`. Al desarrollar se pasan también `IsolatedTrenchTests` y `ValleyRiverDepthTests`, que asientan el agua.

## Notas
- La lámina ya entra en el hash y en el guardado (`WaterPublication.WriteState`): no cambia el formato, pero sí el hash de las 12:00.
- Descartado, para no rodear el reclamo: guardar la foto en `Session` y leerla mientras no haya lámina. Pediría un segundo estado guardado con el mismo dato, o recalcularlo al cargar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia el dibujo.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
