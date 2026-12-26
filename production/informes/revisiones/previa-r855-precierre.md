# Revisión previa de r855-precierre (2026-12-26, segunda pasada completa)

Diff `main...sesion/r855-precierre` (`55b051fb`): casillas de 033, 036, 088b3 y 119, y el informe `precierre-2026-12-26.md`. Sin `dotnet`: se han leído tests, código, `.po`, fichas e historial; no se ha ejecutado nada.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

El hallazgo M1 de la primera pasada (`PlanMark` por trazo) queda cerrado: la casilla está desmarcada, con el motivo escrito en la ficha y en el informe.

## Hallazgo
**M2 (menor). 088b3, primera casilla: el test citado no comprueba que el texto lleve el parámetro.**
- El criterio pide que el texto de `segment_not_excavated` «lleva el parámetro del motivo, la superficie sin excavar».
- `TerrainRejectionTextsTests.TheTextOfAnUndugSegment_CarriesItsSurfaceInSquareMetres` (`:71-83`) solo mira que contenga «m²» y que no diga «cell» ni «casilla».
- Escenario: si `data/locale/es/tools.po:200` quedara en «Tramo sin excavar (m²)», sin `{surface, number}`, el test seguiría en verde y el jugador no vería la cifra. `TrenchSightTests` usa un catálogo propio, así que no lo cubre.
- Los dos `.po` de hoy sí llevan el parámetro: el código y los datos son correctos; falta la prueba.
- Arreglo en la rama: añadir `Assert.Contains("{surface, number}", text)` a ese test. La otra salida es desmarcar la casilla y decir por qué.

## Casillas comprobadas
| Ficha | Marcadas | Resultado |
|---|---|---|
| 033 | CA-1, CA-3 | Los tests existen y comprueban el criterio. |
| 036 | CA-1, CA-2 | Correcto, en plano y en red. El radio solo decide el giro suave (`RoadPlanJunctions.cs:305-309`). CA-2 se apoya en el caso `(0, 0)` y en la batería. |
| 088b3 | 5 | Cuatro correctas; la de los textos, M2. |
| 119 | CA-2 a CA-5 | Correcto. CA-4 prueba la parte desmantelada; la cancelada sigue el mismo camino (`SectionEnds.cs:94-121`). |

Las casillas sin marcar (033 CA-2, 088b3 las tres de celdas y la de marcas, 119 CA-1) coinciden con el informe.

## Muestra de cinco filas LIMPIA (distintas de las de la primera pasada)
| Historia | Comprobado | Resultado |
|---|---|---|
| publicación 021 | Tests `A_released_publication_*`; test antes (`ec32c36d` → `b000eb3a`); previa r844 APROBADA, 0 | Correcta |
| terraformación 047 | Tests en `WallMaterialReservationTests`; test antes (`521d6204` → `0df5fa14`); previa r825 APROBADA, 0 | Correcta |
| hidrología 050 | Tests citados; test antes (`bbe63091` → `131e11f9`); previa r401 APROBADA, 0; el hash sin cambio consta en `hallazgos-abiertos.md:96` | Correcta |
| vegetación 030b | Tests en `TerrainViewDataTests`; test antes (`8d5f8747` → `2799f9cc`); previa r842 APROBADA, 0 | Correcta |
| montaje 042 | `AbsentPorts.cs` 126 líneas; constructor de `SessionTerraforming` 30; previa r838 APROBADA, 0 | Correcta |

## Deuda solucionable pendiente
M2. No hay nada más apuntado por esta revisión.
