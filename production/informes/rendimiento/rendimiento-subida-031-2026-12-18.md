# Rendimiento: subida con miles de trozos sucios (historia 031), 2026-12-18

## Causa confirmada (sin Godot)
Test `NextBatch_ARegionOf4096DirtyChunks_RanksEachChunkAFewTimesAtMost` (`Presentation.Tests`): una región de 64 × 64 trozos sucios, topes reales (2 regiones, 32 trozos). Mide pasos (cálculos de rango, `UploadScheduler.RankEvaluations`), no milisegundos.

| | Cálculos de rango en el primer `NextBatch` |
|---|---|
| Antes (ordenación por inserción de todos los sucios de la región) | **2 038 131** (cuadrático; ~120 ms en el test) |
| Después (selección de los 32 mejores, un rango por trozo sucio) | ≤ 4096 (cota del test: 2 × sucios) |

La ordenación era la causa, no la subida a Terrain3D. Orden y contenido idénticos: 21 tests previos en verde y uno nuevo que compara los 32 elegidos con `OrderBy(distancia).ThenBy(índice)`; 0 B por fotograma con la región llena (test nuevo).

## Remedida en el valle (CA-H031-4)
Mismo método que la 019c (`--valley-probe`, Debug con `-p:Optimize=true`, 1920×1080, semilla `development`, partida creada y en pausa). **Medida con carga**: otras dos sesiones compilaban en la máquina durante la remedida; no es una medida en reposo.

| Pasada | Primer fotograma (ms) | p50 (ms) | p99 (ms) | máx (ms) |
|---|---|---|---|---|
| 019c (antes), pasada 3 | 101,054 | 8,724 | 99,221 | 101,054 |
| 031, 1 | 3,785 | 0,804 | 2,854 | 3,785 |
| 031, 2 | 4,005 | 0,700 | 3,576 | 4,005 |

- **p50 cumple** (≤ 2 ms; 0,7–0,8 ms). **p99 no cumple** (2,85–3,58 ms): el p99 de 128 fotogramas es el primero, que además de 32 subidas y un `CommitUploads` recorre los 4096 sucios. Mejora ×25–×30 en el primer fotograma.
- Fotograma entero de la sonda, de paso: p50 1,67–1,78 ms, p99 3,0–3,5 ms, ~600 Hz, 183,2 B por fotograma (sin cambio respecto a la 019c).
- El límite de 2 ms no se toca. **CA-H031-4 queda pendiente** de remedir en reposo (la carga puede explicar parte del primer fotograma). Si en reposo el primer fotograma sigue > 2 ms, la propuesta es repartir el recorrido de los 4096 sucios (conservar el orden parcial entre fotogramas o un contador de sucios por región) o aceptar que el primer fotograma de una obra de 4096 trozos es una vez, no p99 sostenido; decide el usuario.
