# Previa de `sesion/r765-hierba-base` (r766, solo lectura)

Vegetación 002, 004 y 026. Primera pasada: `main...b63a7f23`. Repaso: `b63a7f23..bd2ce0f6` (4 commits).
Filtro del repaso: `comprobar-premisas` sin hallazgos; `comprobar-deuda` con una EXACTA (TD-406, disparador sin cumplir). Sin `dotnet`: el verde es el de la ficha 026 (`Vegetation` 104/104), no repetido aquí.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

## Abiertos
**m4 (menor, 026, nuevo del arreglo). Reconstruir las celdas de camino cuesta mucho más de lo necesario.** `RoadSurfaceCells.Rebuild` (`src/Simulation/Roads/RoadSurfaceCells.cs:52-57`) llama a `RoadPlanSurface.Strip` con `(_, _) => 0`. La función no usa las cotas, pero sus argumentos se calculan igual: `Strip` (`RoadPlanSurface.cs:53-56`) ejecuta `RoadPlanTopology.ClosestOn(axis, cell.Centre)` en cada celda. Eso recorre todo el eje y reserva una lista de candidatos por celda (`RoadPlanTopology.cs:110-111`), y además se monta un `ImmutableArray<TargetCell>` que se tira.
- Escenario: el coste es celdas × puntos del eje, sobre la red entera, y se repite en la primera consulta tras cualquier cambio de la red (cualquier transición de cualquier tramo). En tramos largos y curvos domina la reconstrucción.
- Arreglo, solo en `RoadSurfaceCells.cs` (la historia sigue en 5 archivos): `PathFootprint.Cells(StrokeBand.Rectangles(axis, ancho), [eje], …)` y `RoadPlanSurface.CellsOf`, las mismas celdas que `Strip` sin las cotas. No sirve `CellsUnder`: deja fuera las celdas que solo cruza el eje. Es un `refactor(...)`; los tests actuales cubren el resultado.
- El resto está bien: la consulta por celda es una comparación y un `HashSet`, y la red solo se recorre cuando cambia `Revision`.

**m5 (menor, deuda solucionable; se me pasó en la primera pasada). La 029 no recoge en sus criterios el cableado de `FreeCells`.** `historia-029-hierba-en-la-partida.md:28-35` no nombra `FreeCells`, sus dueños ni `RoadSurfaceCells`; hoy el destino es solo una frase de la revisión de la 026. Sin criterio, la hierba puede montarse sin el lector de caminos (es opcional) y crecer sobre ellos. Arreglo: un criterio en la 029 que componga `FreeCells` con todos los dueños reales, incluido `RoadSurfaceCells`, y con `IRoadDecks` si caminos 010d ya está hecha, con un test en la partida sobre un camino.

## Cerrados en el repaso
- **S1:** `RoadSurfaceCells` lee la franja de la red, con encargo o sin él, y `RoadFootprints` no cambia. Tests sobre una `RoadNetwork` real: estados, tramo partido y pasarela. `Split`, `Transition`, `SetWaterCut`, borrado y carga suben `Revision`.
- **Pasarela:** decisión del usuario anotada en la 026; la conexión queda en CA-H010d-R4.
- **m1:** `IsFree_OfAFloodedCell_IsFalse` produce el estado Inundado y lo comprueba.
- **m2:** notas de coste de la 026 y la 028 corregidas (caminos, encargos y acopios).
- **m3:** TD-406 ampliada con los dos archivos y citada en la ficha 002.
- P-V anotado como resuelto en la épica; 002, 004 y 026 ya figuran `Implementada`.

## Queda apuntado (no se puede cerrar en la rama)
- Medir el coste en la partida: historias 028 y 029.
- Saber qué tramo es pasarela: la red no lo guarda aún (caminos 010d, CA-H010d-R4). Hasta entonces bajo una pasarela no crece hierba.
- Cultivo en curso (CA-64) y especies que germinan en agua (037): esperan a esos sistemas.
- TD-406: primer mod o contenido con un sustrato de suelo.

## Para la principal
- Glosario: faltan los identificadores de `vegetation.jsonc` (`herb_*`, `min_soil_factor_herb`, `substrate_fertility`).
