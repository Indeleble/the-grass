# Spike: difusión del agua en recodos y agua quieta

> **Pregunta**: ¿qué regla de difusión calma el agua quieta sin frenar el río en los recodos ni subirlo a sus orillas? · **Fecha**: 2026-12-28 · **Sesión**: r1065 · **Historia**: `production/stories/hidrologia/historia-059-el-rio-no-sube-a-sus-orillas.md` · **ADR**: ADR-0001 (nota del 2026-12-04)
> **Decidido por**: el usuario encargó el spike (2026-12-28).

## Criterios (fijados antes de medir)
| Id | Prueba | Umbral | De dónde sale |
|---|---|---|---|
| C1 | Agua por debajo de la orilla no sube a ella (`WaterBelowTheBank_…`) | ≤ 10 unidades | CA-H059-1 |
| C2 | Cauce que gira en cada celda frente a recto | ± 10 % | CA-H059-2 |
| C3 | Zanja a 12 m del cauce tras un día (1.440 pasos), valle `development` | seca | CA-H059-3 |
| C4 | `FullBasin_…` y `FlatSheetStabilityTests` | sus tolerancias de hoy | CA-H059-4 |
| C5 | Hidrograma frente a 2D de 0,5 m: IoU en la meseta y pico | ≥ 0,9 y ≤ 5 % | encargo, ADR-0001 |
| C6 | Tormenta de 20 mm frente a 2D de 0,5 m: IoU a 1 h (> 5 cm) | ≥ 0,9 | encargo, nota 2026-12-04 |
| C7 | Agua que queda tras la tormenta, 3 h | no peor que −11 % (≥ 4.600 de 5.168 m³) | nota 2026-12-04 |
| C8 | IoU del hidrograma tras la recesión | no peor que 0,78 | nota 2026-12-04 |
| C9 | GPU con la misma regla frente a la gemela | `tests/WaterGpu.Harness` en verde | CA-H059-5 |
| C10 | Coste por paso | anotado, sin umbral | CA-H059-6 |

El pico de la tormenta es un dato, no un criterio (nota del 2026-12-04).

## Candidatas (máximo 5)
Notación: `q` es el caudal de la cara. El desequilibrio de una celda es lo que sale por sus cuatro caras menos lo que entra; en un río estable es cero en todas las celdas, también en un recodo.

| Id | Regla |
|---|---|
| K1 | Amortiguar el desequilibrio: se mezcla con la diferencia de desequilibrio entre las dos celdas de la cara, en todas las caras. En una dimensión es la θ de siempre |
| K2 | K1 y, además, la mezcla no empuja agua desde una celda cuya superficie está por debajo del lecho de la otra (paso por la orilla) |
| K3 | θ de siempre entre láminas parecidas; donde no lo son, K2 |
| K4 | θ de siempre con solo el paso por la orilla de K2 |
| K5 | K2 con el doble de fuerza (reserva por si la tormenta no llega) |

Referencias: la θ anterior y la opción A.

**Orden:** C1, C2 y C4 (segundos), C7 (un minuto), C5, C8 y C6, y el valle (C3) solo para lo que quede.
