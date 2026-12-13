# Historia 040: Las películas de agua no activan trozos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r87-hidrologia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna nueva (`src/Simulation/Water/` ya existe).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: revisión adversaria del núcleo (`production/informes/revisiones/codigo-agua-adversaria-2026-12-12.md`, H1 y sondas P1 y P5)
**Requisitos**: TR-agua-004, TR-agua-007
**ADR**: ADR-0001 — Método del agua (aprobado), D11, D14
**Resumen del ADR**: solo se calculan los trozos activos; el resultado no depende de cuáles se salten.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Decisión**: D19 del 2026-12-12 (`production/informes/decisiones-2026-12-12.md`)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12)**: `CpuWaterSolver.HoldsWater` activa con agua > 0; `ClearCell` borra también el agua de las dos copias; `FinishStep` solo resume los trozos activos; `SurfaceFlux.Move` devuelve cero si la lámina de la cara ≤ `lamina_minima`.

## Criterios de aceptación
- [ ] CA-HID040-1: un trozo cuenta como «con agua» solo si alguna celda supera el umbral. El umbral en unidades sale de la misma comparación que `SurfaceFlux.Move` (`unidades × profundidad_por_unidad ≤ lamina_minima`), no de un número escrito: con otro `lamina_minima`, cambia solo.
- [ ] CA-HID040-2 (resultado idéntico): en la sonda P1 (rotura de presa en ladera con escalón) y en la P5 (ladera que escurre y deja películas), la lámina, el caudal, el resto y el resumen de cada trozo son iguales bit a bit, en cada paso, a los de una ejecución que calcula todos los trozos.
- [ ] CA-HID040-3: al dejar de calcular un trozo, su agua se conserva en las dos copias; el agua total del mapa es exacta en cada paso. El caudal y el resto de sus caras quedan a cero.
- [ ] CA-HID040-4: el resumen del paso sigue contando las películas de los trozos no calculados (volumen, celdas mojadas, lámina máxima y superficie).
- [ ] CA-HID040-5: en la sonda P5, cuando solo quedan películas y ningún vecino supera el umbral, no queda ningún trozo activo.
- [ ] CA-HID040-6: extraer de una película, o aportar agua a su celda, activa el trozo y da el mismo resultado que calculando todo; guardar, cargar y continuar da lo mismo que no parar.
- [ ] CA-HID040-7 (película sobre una celda de salida; D42, revisión `gpu-equivalencia-2026-12-13.md` B3): los trozos de las celdas de salida se calculan siempre, como los de cualquier entrada (`WaterSources.Chunks` incluye `Outlets`). Caso: una película bajo el umbral sobre una celda de salida, en un trozo que sin ella estaría apagado, con un paso de dos subpasos o más. La película sale una sola vez: `OutflowUnits` es igual a su agua (no al doble), la celda queda a 0 en las dos copias y el agua total del mapa cuadra exacta (total final = total inicial − `OutflowUnits`). El resultado es el mismo que calculando todos los trozos.

## Notas de implementación
- La cuenta de «calcular todos» se consigue por una costura interna del solver para tests, sin parámetro en `data/`.
- El resumen de un trozo no calculado se guarda al apagarlo (su agua solo cambia por entradas, que lo activan). Cuando entren la infiltración y la evaporación (018, 020, 032) cambiará también apagado y habrá que rehacerlo: esas historias lo anotan.
- El cambio de la regla de `agua-nucleo.md` §3 (`activate`) lo aplica la sesión principal.
- Por qué CA-HID040-7: `WaterSources.Drain` actúa sobre la copia que se escribe en cada subpaso. Con un trozo de salida apagado, la película sigue en las dos copias: el subpaso 1 la vacía de una y la cuenta, el 2 la encuentra en la otra y la cuenta otra vez. Activar siempre esos trozos lo evita y deja la misma regla para la GPU (029b).

## Comprobado sobre main tras hidrología 015 (2026-12-13, preparación)
- `WaterSources.Chunks` todavía **no** incluye `Outlets` (solo `ThrowIfBeyondTheMap` las concatena aparte): CA-HID040-7 está entero por hacer.
- `CpuWaterSolver` solo pasa las entradas a `ActiveChunks.Refresh` en el subpaso 0 (`index == 0 ? WaterSources.Chunks(…) : []`). Los trozos de salida tienen que entrar **en cada** pasada de activación (cada `ActivationPeriodSubsteps`), no solo en la primera; el caso de CA-HID040-7 debe cubrir un paso con más subpasos que el periodo.
- Una pasada a mitad de paso puede apagar un trozo cuyas dos copias (`_current`, `_next`) difieren: al conservar el agua (CA-HID040-3) hay que igualarlas desde `_current`, y poner a cero `_moves`, caudal y resto. Hoy `ClearCell` borra el agua.
- `FinishStep` resume con `WaterChunkSummarizer.Summarize(_active, _current)`: la caché del resumen de los trozos apagados (CA-HID040-4) toca ese fichero. Tras `Load`, `ActiveChunks.ActivateAll` hace que la primera pasada los apague, y ahí se rellena la caché.
- Los procesos de 015 (`WaterProcesses`) no cambian.

## Fuera de alcance
- Infiltración y evaporación de las películas (018, 020, 032). GPU (029b). El subpaso local por trozo (H1b de la revisión).

## Archivos
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/SurfaceFlux.cs
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterSources.cs
- src/Simulation/Water/WaterChunkSummarizer.cs
- src/Simulation/Water/ActiveChunks.cs (solo si las salidas no se pueden pasar como entradas en cada pasada)
- tests/Simulation.Tests/Water/FilmActivationTests.cs (nuevo)

6 archivos de 6 como mucho, sin contar el de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FilmActivationTests"` → 10 con error, 3 superados (los dos casos «activo» de CA-1 y CA-7, que hoy pasa porque el trozo con película sigue activo: queda de guarda).
```
ChunkHoldsWater_OnlyAboveTheSheetThatCarriesFlow(1, 4, False) / (2, 8, False): Assert.Equal() Expected: False Actual: True
DrainingSlope_…, DamBreakOnAStep_…(4|8), TakingFromAFilmOrAddingToIt_…: Assert.NotEmpty() Failure (ningún trozo quieto)
StillChunk_KeepsItsWaterAndHasNoFlow, Summary_CountsTheFilmsOfStillChunks, SavedAndLoaded_…: Assert.NotEmpty() Failure
OnlyFilmsLeft_NoChunkIsActiveBeyondTheOutlets: Assert.All() Failure: 8 out of 16 … chunk 0, 1, 4, 5, 8, 9, 12, 13
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 006.
- Conflictos: `CpuWaterSolver.cs` con 007, 032 y 041; no a la vez.
- Desbloquea: 043 y 042 (tocan `SurfaceFlux.cs`, `WaterState.cs` y `CpuWaterSolver.cs`: van después); 029b (mismo criterio de activación en GPU, incluidas las salidas); va antes de la 029. También 032 (rehace el resumen de los trozos apagados) y el criterio D19 de 018 y 020.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
