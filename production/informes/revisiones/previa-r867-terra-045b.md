# Revisión previa: r867-terra-045b (`main...sesion/r867-terra-045b`, `110f458a`)

> **Fecha**: 2026-12-26 · **Sesión**: r869 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª, completa
> **Historias**: terraformación 045b (umbral del agua y carga de muros) y 049 (el corte de roca va antes que el muro que espera su piedra)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

Los dos son menores y son también los dos de la deuda solucionable (no hay más). Los criterios escritos de las dos historias se cumplen.

## Filtro sin modelo (worktree de la rama)
- `comprobar-premisas.ps1`, sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas; `validar-docs.ps1`, 0 errores y 0 avisos.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; TD-503 y TD-511 (CARPETA), sin relación con el cambio.
- `git merge-tree` con `main`: sin conflictos.
- Build y tests: **no los he ejecutado**. La ficha da 0 advertencias y rápidas con 12 687 superadas, 0 con error.

## Hallazgos

### H1 · menor · abierto: la carga acepta un tramo repetido en dos secciones o de otra celda
- `src/Simulation/World/Terraforming/WorkOrders.Saving.cs:75-89` (`RequireWallSegments`) exige que el tramo exista, sea de muro y del mismo encargo, pero no que sea **el de esa sección**. `WorkOrders.AddWalls` da a cada sección un tramo distinto y `WallPlan.Segment` le da su misma celda: ningún guardado sano incumple esto.
- **Tramo repetido:** un muro terminado con las secciones A y B, las dos con el tramo 1. Al demolerlo se crean dos tramos de demolición. El primero quita las dos secciones (`Walls.Remove` borra por tramo, `Walls.cs:220`); el segundo ya no encuentra la suya (`WallDemolition.TryFindStanding`), `IsPendingWork` lo rechaza siempre y el encargo no termina nunca.
- **Celda distinta:** la sección está en la celda 22 y su tramo en la 24. Al levantarlo, `ApplySegmentHandler.RaiseWalls` busca la coronación en la celda del tramo, así que la 22 tiene muro para taludes y apoyo, pero no la subida de obstáculo.
- **Arreglo:** en el mismo bucle, exigir que cada tramo aparezca una sola vez entre todas las secciones y que `segments.Cells[row]` sea una única celda, la de la sección. Test antes: los dos casos, con el hash del destino igual antes y después.
- No conviene comparar también la coronación con el objetivo del tramo sin ajustar los dobles: `Define` pone 5000 + celda y `Planned`, 900.

### H2 · menor · abierto: dos funciones aplican la excepción de la piedra con órdenes distintos
- La 049 deja bien `SegmentOrder.Of`: muros con piedra, cortes de roca, muros que esperan, demás cortes, rellenos. Pero `WorkOrders.AppendInServiceOrder(into, feedsWall)` (`WorkOrders.ServiceOrder.cs:14-47`, de la 013b) aplica el mismo punto 2 de la regla 3 y pone los cortes que dan piedra antes que **todos** los muros del encargo o lote, también los que ya tienen su material.
- **Escenario:** encargo con el muro A con piedra, el muro B que la espera y un corte de roca que toca la línea de A. `SegmentOrder` da A, corte, B; `AppendInServiceOrder` da corte, A, B, y se cava junto a A antes de levantarlo. La regla solo exceptúa al muro que espera (CA-H049-3).
- Hoy no se observa: ninguna de las dos variantes con piedra tiene llamador de producción. Las obras con colonos tendrán que elegir una, y la de `WorkOrders` es la única que cubre lotes.
- **Arreglo:** que la sobrecarga reciba también qué muros esperan piedra y sirva antes los que no esperan, en el encargo y en el lote; corregir su comentario. Es 1 archivo de producción más (la 049 pasa de 1 a 2). Test antes en `RockStoneTests`, con un muro de cada clase, suelto y en lote. Sin `feedsWall`, el orden no debe cambiar.

## Comprobado, sin hallazgo
- **Umbral del agua:** la suma vive solo en `Stockpiles.EntersWaterAtMm`; la usan `Stockpiles`, `UnderwaterProcess.EntersAtMm` (y con él `ClosingSurroundings`) y `CellExtractionQuery`. El redondeo es el mismo de antes en los dos primeros; en la consulta cambia lo previsto (71 a 70 mm con los valores del test).
- **Determinismo:** `StoneWait` usa conjuntos solo para preguntar si contienen un id, nunca para recorrerlos; los muros se ordenan antes y los tramos van por id. Sin azar, reloj ni coma flotante nueva en el estado.
- **Guardado:** no cambian el formato ni `StateVersion`. La comprobación va antes de `Restore`, así que una carga rechazada no toca nada. La búsqueda binaria es válida: `TableImport.ReadRows` exige ids ascendentes.
- **Guardados sanos:** los tramos no se borran ni cambian de encargo o tarea, y demoler quita la sección. Los de versión 1 y 2 también pasan.
- **Orden (049):** vaciados primero y rellenos al final; un id de relleno en `RockCuts` no se adelanta; un muro que espera pero no es del encargo no altera nada.
- **Hash:** el del día 1 12:00 que cita la ficha (`1622e6deff71784a`) es el de `baseline-s1-d10.json`. La 049 no tiene llamador de producción; no hace falta soak por esta rama.
- **TDD:** cada `test(...)` va antes de su implementación y los fallos iniciales son de aserción.

## Apuntado, no solucionable en esta rama
- `SegmentOrder` no pone al final los tramos de conexión con el agua (regla 3, punto 4): falta saber qué tramos lo son. Destino: terraformación 018 (`Lista`), que ya tiene `SegmentOrder.cs` entre sus archivos y CA-26, CA-39 y CA-40a.

## Para la principal
- Reclamar para r867 `WorkOrders.ServiceOrder.cs` y `RockStoneTests.cs` (H2). H1 no necesita archivos nuevos.
- Al integrar: cerrar TD-457 en `deuda-tecnica.md`, y M2 y M3 (r353) en `hallazgos-abiertos.md`; poner la 045b y la 049 al día en la tabla de la épica.
