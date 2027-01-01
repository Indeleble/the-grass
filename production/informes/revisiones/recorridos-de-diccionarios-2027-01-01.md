# Recorridos de diccionarios en `src/Simulation` (2027-01-01)

Revisión de solo lectura de los 15 avisos de `tools/comprobar-recorridos.ps1`, sobre `196e24893`. No se ha compilado ni ejecutado nada: las conclusiones salen de leer el código y a quién llega cada recorrido.

**Pregunta:** ¿puede el orden cambiar el estado, el hash, el guardado o lo publicado, entre dos ejecuciones o tras cargar?

**Resultado: 0 defectos reales, 15 seguros, 0 dudas.** El 9 es el único cuyo orden llega a un cálculo; es estable, pero por cómo funciona `HashSet` hoy en .NET, no por contrato.

| # | Lugar | Clase | Por qué |
|---|---|---|---|
| 1 | `Commands/CommandQueueSaving.cs:57` | Seguro | Los contadores se leen en orden comprobado y `Restore` los mete por clave en `_lastSequences`, que al escribir se ordena por emisor (`WriteCounters`). |
| 2 | `Content/ContentHashWriter.cs:70` | Seguro | Solo lo llama `ContentSet.Create`: con la copia ordenada (`ImmutableSortedDictionary`, ordinal) o con un diccionario de una sola entrada (`load_order`). |
| 3 | `Publication/ChunkDeltaSet.cs:159` | Seguro | Las cabeceras se ordenan después por capa y trozo, clave única (`InOrder`). |
| 4 | `Publication/ChunkDeltaSet.cs:181` | Seguro | Vacía cada almacén por separado. |
| 5 | `Publication/ChunkDeltaSet.cs:194` | Seguro | Recorta cada almacén por separado. |
| 6 | `Publication/ChunkDeltaSet.cs:215` | Seguro | Devuelve la memoria de cada almacén; el contenido ya no se puede leer. |
| 7 | `Publication/SentChunks.cs:36` | Seguro | Solo comprueba. Si faltan trozos de varias capas, el orden decide cuál nombra el error, no si lo hay. |
| 8 | `Publication/StepPublication.cs:255` | Seguro | Vacía cada columna por separado; se leen por tipo, no recorriéndolas. |
| 9 | `Roads/RoadPlanJunctions.cs:256` | Seguro, con nota | Ver abajo. |
| 10 | `Water/WaterProcesses.cs:210` | Seguro | Solo llena un `SortedSet`; los cambios salen por cara. |
| 11 | `Water/WaterSimulation.cs:191` | Seguro | Es un mínimo de enteros. |
| 12 | `World/Terraforming/Batters.cs:27` | Seguro | Una entrada por celda. `TargetSurface`, `WallDemolition` y `ClosingBatters.PlanOnce` ordenan por celda; `OwnersOf` decide cada celda por separado. |
| 13 | `World/Terraforming/RoadWorkOrders.cs:344` | Seguro | Su único uso (`AskedOf`) ordena por celda, y las celdas no se repiten. |
| 14 | `World/Terraforming/SlopeCheck.cs:30` | Seguro | Cada triángulo se mira por separado, el resultado es un conjunto y sale ordenado por celda. |
| 15 | `World/Terraforming/WallSupport.cs:156` | Seguro | Cambia cada celda solo con su propio límite; los límites ya son mínimos calculados. |

## Nota del 9 (`PlanJunctionSet.JunctionsAt`)
- `stops` fija el orden de los nodos, y este el orden en que entran los caminos vecinos.
- Ese orden es el mismo en dos ejecuciones y tras cargar: los nodos salen de las secciones por id ascendente (`SectionIds`, `SectionsOf`) o en el orden de la lista de la orden. El conjunto solo recibe altas, y así .NET lo recorre en orden de inserción.
- El resultado solo se consulta o se ordena por id (`RoadSectionsAgain.NeighboursOf`).
- Mejora opcional, sin cambio de comportamiento: pasar al constructor una lista (`Distinct().ToList()`) y dejar el conjunto solo para consultar.

## Límites de la herramienta
- **Clases parciales con otro nombre de archivo.** Agrupa por lo que va antes del primer punto, así que `CommandQueueSaving.cs` no conoce los campos de `CommandQueue.cs`. Por eso no avisa de `foreach ... in _sinks` (`CommandQueueSaving.cs:144`). Revisado: seguro, cada emisor recibe su propia cuenta.
- **Conjuntos que llegan como propiedad de otro objeto.** No avisa de `request.Kept` (`ClosingBatters.cs:205` y `:255`). Revisado: seguro, el primero llena un `SortedDictionary` y el segundo un diccionario que solo se consulta.
- Puede haber más casos de estos dos tipos: no se han buscado en todo `src/Simulation`.

## Propuesta
Marcar los 15 con `// order-ok: <motivo>` para que la herramienta quede a cero y cualquier aviso nuevo destaque. Agrupar las clases parciales por nombre de clase, no de archivo.
