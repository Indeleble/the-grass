# Historia 051: Subpasos al abrir una boca: la acequia nueva cuenta desde el paso en que se construye

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1176-subpasos-boca
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (creada; decisión del usuario)

## Contexto
**Origen**: decisión del usuario (2026-12-30): antes de poder trazar acequias, el agua se calcula más fino mientras la acequia se llena. Fuente: `production/informes/revisiones/previa-r1159-boca.md` (revisión de la 037).
**Especificación**: `agua/obras-hidraulicas` (aprobada).
**ADR**: ADR-0020 (aprobado), D4 y nota del 2026-12-30.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué pasa hoy (medido en la revisión, 50 caras, zanja a ras de suelo)
El planificador usa el resumen de 8 pasos atrás, que aún no trae la acequia recién construida, así que sus caras cortas no cuentan.

| Ancho × hondo | Cara | Hoy: litros fuera | Con los subpasos de la acequia llena |
|---|---|---|---|
| 1 × 0,9 | 1,41 m | 412 | 353 |
| 1 × 0,9 | 1 m | 11.460 | 197 |
| 0,5 × 0,5 | 1,41 m | 88 | 58 |
| 0,5 × 0,5 | 1 m | 112 | 41 |

## Criterios de aceptación
- [x] Desde el paso en que se añade una cara de acequia y hasta que el resumen la trae, el planificador cuenta su largo y el hondo que puede llegar a tener. `ChannelNewFaceSubstepTests` (N por paso) y `ChannelMouthTests.ADitchOfShortFacesJustOpened_HardlySpills` (antes 11.460 L).
- [x] Litros fuera: 300 L como mucho con 1 × 0,9 y 1 m (**169**); 400 L con 1,41 m (**307**); 60 L con 0,5 × 0,5 y 1 m (**35**). El mismo test.
- [x] Pasados esos pasos, los subpasos son los de hoy (`ANewFace_CountsItsDepth_UntilTheSummaryBringsIt`). Sin acequias, N y hash no cambian (rápidas, dorados de agua y SimCli). El arnés: sus casos de subpasos dan el mismo N que antes.
- [x] Guardar y cargar en mitad de esos pasos: `SectionSavedWhileTheFaceIsNew_HashesAsWithoutSaving` y `SavedWhileTheFaceIsNew_LoadedAndContinued_PlansAsWithoutSaving`.
- [x] El mismo N con la gemela y con la GPU: caso `channel-substeps-new-ditch` del arnés.
- [x] Margen extra de velocidad en esos pasos, medido sin implementarlo (abajo).

## Qué cuenta el planificador
- Las caras **nuevas** de los últimos R pasos: el hondo de su solera bajo la tierra. El largo ya contaba desde el paso de la edición: faltaba el hondo.
- Con una boca entre ellas, además el hondo hasta la tierra de su hueco (lo que baja su solera + el hondo de la acequia), **como mucho el agua más honda del resumen**. El resumen cuenta el hueco como zanja; sin esto, 0,5 × 0,5 daba 77 L (tope 60). El límite evita que un extremo abierto sobre un barranco seco dispare N.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] La regla del hueco de la boca y su límite (arriba).
- [PREGUNTA: aplicada la recomendada] La boca cuenta con el hondo de las caras de **su mismo paso**. Si una obra por tramos la pone sola, cuenta solo lo que baja su solera hasta que el resumen la traiga.
- [PREGUNTA: aplicada la recomendada] Una cara que ya existía y se reedita (más honda, compuerta) no cuenta como nueva. Una cara nueva que se quita sigue contando hasta R pasos.
- [PREGUNTA: aplicada la recomendada] La sección de agua sigue en la versión 4: lleva un bloque (marca −3) solo mientras hay caras nuevas, como se hizo con los canales y el hondo de zanja. Un guardado sin ellas es idéntico al de antes.

## Margen extra por velocidad (medido, no implementado)
Multiplicando N solo mientras hay caras nuevas (8 pasos), litros fuera:

| Ancho × hondo, cara | Sin margen | × 1,25 | × 1,5 | × 2 |
|---|---|---|---|---|
| 1 × 0,9, 2 m | 366 | 219 | 116 | 44 |
| 1 × 0,9, 1,41 m | 307 | 183 | 106 | 32 |
| 1 × 0,9, 1 m | 169 | 107 | 69 | 29 |
| 0,5 × 0,5, 2 m | 49 | 24 | 7 | 4 |
| 0,5 × 0,5, 1 m | 35 | 16 | 6 | 3 |
| N máximo con caras de 1 m | 277 | 347 | 416 | 554 |

Coste: +25 / +50 / +100 % de subpasos en todo el mapa durante 8 pasos tras construir; nada después. **Propuesta:** historia aparte con × 1,5 en `data/water/core`; compensa sobre todo con caras de 2 m, que esta historia no toca.

## Archivos
Producción (5): `WaterSimulation.cs`, `WaterSubstepPlanner.cs`, `WaterSaving.cs`, `WaterStateHashing.cs`, `WaterSnapshot.cs` (en `src/Simulation/Water/`).
Tests: `ChannelNewFaceSubstepTests.cs` (nuevo), `ChannelMouthTests.cs` (el montaje planifica con `WaterSimulation`), `tests/WaterGpu.Harness/ChannelSubstepCases.cs`.

## Fuera de alcance
- La difusión y los subpasos en las acequias ([049](historia-049-la-difusion-y-los-subpasos-en-las-acequias.md)).
- El coste de un paso de agua en la GPU (046b de hidrología).

## Deuda
- `comprobar-deuda.ps1`: EXACTA TD-485 (M, ya en la 046b de hidrología; no se toca). CARPETA TD-434 y TD-452: disparador sin cumplir.

## Qué cambia en el hash, la huella y el soak
Solo en partidas con acequias. Cambia el formato de la sección de agua del guardado si hay que guardar los pasos pendientes.

## Dependencias
- Depende de: 037 y 038.
- Desbloquea: 040.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~ChannelMouthTests|FullyQualifiedName~ChannelNewFace"`: 5 fallan.
- `ADitchOfShortFacesJustOpened_HardlySpills`: `Range (0 - 300), Actual 11459,5`; `(0 - 400), 411,7`; `(0 - 60), 112,4`.
- `ANewFace_CountsItsDepth_UntilTheSummaryBringsIt`: `Expected [2, 263, 263, 263, 2], Actual [2, 2, 2, 2, 2]`.
- `AStepTheSolverRejects_LeavesTheFaceAsNew`: `Expected [263], Actual [2]`.
**Verde final** (2026-12-30):
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Simulation 11.904 pasan, 1 omitido; Presentation 3.801 pasan; 0 fallan.
- `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Water"`: 133 pasan, 5 omitidos (los conocidos), 0 fallan.
- Arnés (RTX 4070 Laptop): `channel-summary-depth`, `channel-substeps-deep-ditch`, `-deep-river`, `-loaded` y `-new-ditch` pasan. El caso nuevo se escribió después de la implementación.
- SimCli `-c Release --seed 1 --days 1`: día 1 12:00 `53c88b320adbd892`, 24:00 `0c6d60f624eafa2c` (sin cambios). `dotnet format` limpio. `data/` sin cambios.

## Revisión de código
**Autorrevisión** (2026-12-30, la sesión que implementó); **falta la revisión independiente** (es agua: la pide `sesiones.md` antes de integrar).
- Sin Godot, `DateTime` ni azar en `Simulation`; los mínimos y máximos sobre diccionario y lista no dependen del orden.
- Sin números de diseño nuevos. `ChannelLengths.After` pasa en poco de las 30 líneas.
- Sin defectos conocidos. A mirar: la regla del hueco de la boca y la boca construida en un paso distinto (ver «Decisiones propias»).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
