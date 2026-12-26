# Revisión previa INDEPENDIENTE: r878-huella-146 (2026-12-26)

Hecha por r883, de solo lectura, sobre `git diff main...sesion/r878-huella-146` en `303a7df6` (herramientas 146). Sin compilar ni ejecutar tests: los resultados de la ficha no se han repetido.

Filtro sin modelo: `comprobar-premisas.ps1` (`Roads` y `Session` de la rama), sin hallazgos; `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1`, ninguna EXACTA. Árbol de la rama limpio y test (`3d3c1660`) antes que implementación (`adc07e02`).

La corrección funcional es buena: no hay ningún defecto de comportamiento. Falta una deuda de coste que se puede pagar en la rama.

## Hallazgos
| Id | Gravedad | Hallazgo | Estado |
|---|---|---|---|
| D1 | menor (deuda solucionable) | `At` construye la descripción completa para dos lectores que solo preguntan si hay camino, y la rama amplía los casos en que ocurre | Abierto |

### D1 — `At` describe el tramo entero para responder sí o no
- **Dónde:** `RoadFootprints.cs`, `At` y `Describe` (rama); `ClosingSurroundings.cs:21` y `SessionTerraformingPorts.cs:216`, únicos lectores, solo miran `Count > 0`.
- **Escenario:** un camino cortado en n partes. Antes, sus celdas no salían y no se describía nada. Ahora cada celda preguntada que cae en una parte recorre toda su franja y, en `OrdersBeside`, pide la huella de los encargos de los demás tramos del camino. Cada una se monta de nuevo con `Distinct` y un `SortedDictionary` (`WorkOrders.Roads.cs:59-91`). Todo se tira al leer `Count`. La caché de la 146 ahorra la franja, no esto. No está medido: es trabajo inútil comprobado por lectura, no una lentitud observada.
- **Por qué no vale dejarlo apuntado:** está en un archivo que la rama toca, y su destino no es seguro. `hallazgos-abiertos.md` («m2, m3») lo manda al disparador de TD-463 y TD-469, pero TD-463 trata del solape entre encargos, TD-469 de `RoadPlanChecks`, y terraformación 023 (Bloqueada) no lo recoge en ningún criterio. Quitar un cálculo que nadie lee no necesita medida previa.
- **Arreglo propuesto (S):** en `IRoadFootprintReader`, `bool IsRoad(CellIndex cell) => At(cell).Count > 0;` como implementación por defecto, para no tocar los dobles de test. `RoadFootprints` la implementa con `Takes` y sin `Describe`; `DeferredRoadFootprints` la reenvía a `Target` (si no, usaría la de por defecto y no se ganaría nada); los dos lectores la llaman.
- **Archivos:** `RoadWorkOrders.cs`, `RoadFootprints.cs`, `ClosingSurroundings.cs`, `SessionTerraformingPorts.cs`. Con `SessionRoads.cs`, ya tocado, son 5: cabe en el límite.
- **Test antes:** `IsRoad` coincide con `At(cell).Count > 0` dentro y fuera, con encargo y sin él; y sobre un tramo con encargo no lee `Shape` (`CountingTerrain` ya existe), también a través de `DeferredRoadFootprints`.
- **Queda fuera:** `TryGetFootprint` seguirá montando los niveles de cada tramo vivo con encargo en cada consulta. Eso ya era así y pide medir. La principal debe darle un destino propio (ver abajo).

## Comprobado sin hallazgos
- **Determinismo:** `_bareStrips` solo se consulta por id, nunca se recorre. El resultado sale por id ascendente y `OrdersBeside` ordena por id, así que la cota no depende del historial de consultas. La franja sale en orden ascendente de celda (`PathFootprint` por filas), como necesita `BinarySearch`. No es estado: ni hash ni guardado.
- **Invalidación:** la franja sin encargo depende de `HasStarted`, estado final, tipo, ancho y eje. `Transition`, `SetWaterCut`, `Insert` (también desde `Split`) y `RemoveSection` suben `Revision`. `RememberWorkOrder` y `ForgetWorkOrder` no, pero el encargo se mira en cada consulta: un tramo que gana o pierde encargo sale bien sin invalidar.
- **Tras cargar:** `RoadNetwork.RebuildDerived` sube `Revision` (`RoadNetwork.Saving.cs:78`) sobre el mismo objeto, sin ponerla a cero, así que una caché ya llena se vacía. Lo sube antes de rehacer los ejes, pero nadie llama a `At` en medio: solo lo leen el cierre de encargos y los montones automáticos. `RoadNetworkPublisherTests.Publish_AfterALoad_SharesTheLoadedNetwork` ya fija que la carga cambia la revisión.
- **Hilos:** solo se lee desde la simulación; las vistas previas usan los lectores de la captura.
- **Coste de la franja:** una vez por revisión y tramo, solo al preguntar. Una pasarela o un tramo sin empezar guarda una franja vacía y no lee `Shape`.
- **Comportamiento:** los dos lectores reales ven ya las partes. Un borde entre dos celdas de camino da `BetweenRoads`, como con encargo. Con encargo, la huella ya incluye la franja (`WorkOrderEvaluation.Footprint`), así que ese caso no cambia.
- **Refactor `d60ab2d6`:** mismo filtro (vivos, distintos del propio) y mismo orden que antes.
- **Tests:** cada criterio tiene el suyo; CA-H146-4 usa el comando real y CA-H146-5 la red real. El fallo inicial es por aserción.

## Para la principal
- El coste de `TryGetFootprint` por tramo y consulta necesita un destino que hoy no tiene: un criterio en terraformación 023, por ejemplo, y corregir la fila «m2, m3» de `hallazgos-abiertos.md`.
- F146 pasa a cerrado al integrar la rama.
- La pregunta de la ficha (sin encargo se protege solo la franja, no los taludes) sigue siendo del usuario; no bloquea.
- La batería rápida de la ficha es anterior a `d60ab2d6`; después solo se pasaron las clases de la historia y las lentas afectadas. La sesión de arreglo debe pasarla al final.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1
