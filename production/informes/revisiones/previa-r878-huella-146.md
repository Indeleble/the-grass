# Revisión previa INDEPENDIENTE: r878-huella-146 (2026-12-26)

Hecha por r883, de solo lectura, sin compilar ni ejecutar tests: los resultados de la ficha no se han repetido. Primera pasada sobre `main...sesion/r878-huella-146` en `303a7df6`; segunda sobre los arreglos, hasta `4969f371`.

Filtro sin modelo (segunda pasada): `comprobar-premisas.ps1` (`Roads`, `Session`, `World/Terraforming`), sin hallazgos; `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1` sobre los archivos del arreglo, ninguna EXACTA (solo CARPETA). Test antes que implementación: `3d3c1660` → `adc07e02` y, para D1, `38d1f375` → `0648c9ef`.

## Hallazgos
| Id | Gravedad | Hallazgo | Estado |
|---|---|---|---|
| D1 | menor (deuda solucionable) | `At` construía la descripción completa del tramo para dos lectores que solo preguntan si hay camino | **Cerrado** (`38d1f375`, `0648c9ef`, `4969f371`) |

## Repaso de D1 y de los destinos
- **Puerto:** `IRoadFootprintReader.IsRoad`, con `At(cell).Count > 0` por defecto. Los dobles de test y `AbsentRoadFootprints` siguen valiendo sin tocarlos.
- **Equivalencia:** `RoadFootprints.IsRoad` usa los mismos tramos (`LiveOrdered`), la misma huella (`TakenBy`, `Takes`) y la misma invalidación de la caché que `At`, sin `Describe`.
- **Composición:** `DeferredRoadFootprints` la reenvía a `Target`; `ClosingSurroundings` y `AutomaticStockpileGround` la llaman. No queda en `src/` otro lector que use `At` para responder sí o no.
- **Tests:** cubren con y sin encargo, dentro y fuera, y que no se lee `Shape`, directo y a través del puerto diferido. El fallo inicial anotado es por aserción (`Expected: 0, Actual: 1`).
- **Alcance:** 5 archivos de producción, declarados en la ficha (CA-H146-8). Sin estado nuevo: ni hash ni guardado.
- **Batería:** la ficha anota la rápida de la solución, las lentas de `Roads`, `Terraforming` y `Session` y `dotnet format` tras el arreglo.
- **Destino del coste restante:** terraformación 023, CA-COSTE-R1, mide `RoadWorkProcess`, `IsRoad` y `At` en una partida montada y obliga a escribir la historia o a descartar con motivo. La fila «m2, m3» de `hallazgos-abiertos.md` y la nota de la ficha 146 apuntan ya allí.

## Comprobado en la primera pasada, sin hallazgos
- **Determinismo:** `_bareStrips` solo se consulta por id; la salida va por id ascendente y la franja por celda, como pide `BinarySearch`. No es estado.
- **Invalidación y carga:** `Transition`, `SetWaterCut`, `Insert`, `RemoveSection` y `RebuildDerived` suben `Revision`; el encargo se mira en cada consulta.
- **Hilos:** solo se lee desde la simulación.
- **Comportamiento:** los lectores ven ya las partes de un camino cortado; un borde entre dos celdas de camino da `BetweenRoads`; con encargo nada cambia.

## Queda apuntado, porque no se puede resolver ahora
- Montar la huella y los niveles de cada encargo en cada consulta (`TryGetFootprint`): ya era así antes de la rama y pide medir en una partida montada. Destino: terraformación 023, CA-COSTE-R1.

## Para la principal
- F146 pasa a cerrado al integrar la rama.
- La pregunta de la ficha (sin encargo se protege solo la franja, no los taludes) sigue siendo del usuario; no bloquea.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
