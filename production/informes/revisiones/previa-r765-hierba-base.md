# Previa de `sesion/r765-hierba-base` (r766, solo lectura)

Vegetación 002, 004 y 026. Primera pasada: `main...b63a7f23`. Repasos: `b63a7f23..bd2ce0f6` y `bd2ce0f6..9bd8ee84` (2 commits: m4 y m5).
Filtro del último repaso: `comprobar-premisas` sin hallazgos. Sin `dotnet`: m4 se ha comprobado leyendo el código.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Cerrados en el último repaso
- **m4** (`dc3f55aa`): `RoadSurfaceCells.AddStripCells` (`src/Simulation/Roads/RoadSurfaceCells.cs:61-70`) usa los mismos rectángulos, el mismo eje y el mismo `CellsOf` que `RoadPlanSurface.Strip`, así que da las mismas celdas, también las que solo cruza el eje. Ya no busca el punto más cercano del eje ni reserva listas por celda. Va en un `refactor(...)` aparte y solo toca ese archivo.
- **m5** (`9bd8ee84`): la 029 tiene un criterio que compone `FreeCells` con todos los dueños reales, incluidos `RoadSurfaceCells` e `IRoadDecks` si la 010d ya está hecha, y pide un test en la partida sobre un camino empezado. No añade archivos a la historia.

## Cerrados antes
- **S1:** `RoadSurfaceCells` lee la franja de la red, con encargo o sin él, y `RoadFootprints` no cambia. Tests sobre una `RoadNetwork` real: estados, tramo partido y pasarela. `Split`, `Transition`, `SetWaterCut`, borrado y carga suben `Revision`.
- **Pasarela:** decisión del usuario anotada en la 026; la conexión queda en CA-H010d-R4.
- **m1:** `IsFree_OfAFloodedCell_IsFalse` produce el estado Inundado y lo comprueba.
- **m2:** notas de coste de la 026 y la 028 corregidas (caminos, encargos y acopios).
- **m3:** TD-406 ampliada con los dos archivos y citada en la ficha 002.
- P-V anotado como resuelto en la épica; 002, 004 y 026 ya figuran `Implementada`.

## Queda apuntado (no se puede cerrar en la rama)
| Qué | Por qué no ahora | Destino |
|---|---|---|
| Medir el coste en la partida | La hierba aún no tiene paso diario ni está montada | Criterios de rendimiento de la 028 y la 029 |
| Saber qué tramo es pasarela; hasta entonces no crece hierba debajo | La red no lo guarda | Caminos 010d, CA-H010d-R4 |
| Edificios en `FreeCells` | No existen; ningún código de producción implementa `IRoadObstacleReader` | Criterio de la 029 («dueños reales»): si al hacerla siguen sin existir, no se montan |
| Cultivo en curso (CA-64) y especies que germinan en agua | Faltan esos sistemas | Cultivos y vegetación 037 |
| TD-406 | Disparador sin cumplir | Primer mod o contenido con un sustrato de suelo |

## Para la principal
**Verde tras m4, sin constancia.** El último anotado (`Vegetation` 104/104, ficha 026) es anterior a `dc3f55aa`, y ni la ficha ni el commit registran otro. Lo cubre la batería completa al integrar; los tests que miran este código son `FreeCellsRoadTests`.

**Glosario, al integrar.** Faltan estos identificadores de `data/ecology/vegetation/vegetation.jsonc`:

| Español (especificación) | Inglés |
|---|---|
| `f_suelo_min_herb` | `min_soil_factor_herb` |
| `h_min_pct` (herbácea) | `herb_min_moisture_pct` |
| `h_max_pct` (herbácea) | `herb_max_moisture_pct` |
| `margen_humedad_pct` (herbácea) | `herb_moisture_margin_pct` |
| `tau_humedad_dias` (herbácea) | `herb_moisture_memory_days` |
| `fertilidad_min` (herbácea) | `herb_min_fertility` |
| `fertilidad_opt` (herbácea) | `herb_optimal_fertility` |
| `tolerancia_sombra_herb` | `herb_shade_tolerance` |
| `kc_herb` | `herb_crop_coefficient` |
| `crecimiento_herb_dia` | `herb_growth_per_day` |
| `agostamiento_herb_dia` | `herb_withering_per_day` |
| `biomasa_herb_kg_m2` | `herb_biomass_kg_m2` |
| fertilidad de cada sustrato (F de F3) | `substrate_fertility`, con `substrate` y `fertility` |

`fertility` ya está en el glosario como la fertilidad por edad de los colonos: conviene distinguir los dos usos.
