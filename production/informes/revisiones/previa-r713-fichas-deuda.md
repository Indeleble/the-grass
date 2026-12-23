# Previa de `sesion/r713-fichas-deuda` (r714, solo lectura)

Diff `main...sesion/r713-fichas-deuda`: 4 archivos de `production/` (fichas 052 y 053 de hidrología, registro de deuda, criterio nuevo en la 005 de obras-hidráulicas). Sin código. Contrastado con `C:\GameDev\The Grass\.claude\worktrees\r697-acequia-002`. Filtro sin modelo: no aplica (solo documentos).

Veredicto: APROBADA
Hallazgos abiertos: 0

## Verificado contra el código (correcto)
- TD-426: `CpuWaterSolver.RequestSheet` (`:187`) guarda un paso pasado sin capturarlo nunca; `Load` (`:121-139`) pone `_pendingSubsteps = 0` y vacía `_summaries`. La GPU repite el patrón (`GpuWaterSolver.cs:201`). Los números de línea de la ficha 053 coinciden.
- TD-450 (propuesta de descarte): `SessionWaterSettlement.Settle` y `WaterSaving.ImportState` cargan sobre un solver recién montado (`GameSession.cs:89,235`), y `LoadedBedEdits` reenvía las cotas. Nadie reutiliza un solver con otra partida. El descarte es razonable y está marcado como pendiente de OK de la principal.
- 005: `IsWellFormed` solo exige `LengthMm > 0` (`TerrainEditor.cs:170`) y `ChannelQuantisation.LengthCm` lanza si `(mm+5)/10 == 0`. El umbral de 5 mm es correcto. Recuento 4 + `TerrainEditor.cs` = 5, ya dicho en el criterio.
- Dependencias: 052 antes de 011 y 012a, y 053 después de 052, es coherente (011 toca `GpuWaterSolver.cs`). El 051 ya existe en main, así que 052 y 053 no chocan de número.

## Hallazgos
1. **Medio** — `historia-052…md` CA-H052-3: exige `GpuWaterSolver.cs` < 400 líneas, pero ahora tiene 459. Lo que sale es la lámina: campos `:41-42`, `RequestSheet`, `TryTakeSheet`, `WaitSheet` (`:201-226`), `CaptureSheet` y `Sheet` (`:332-346`) y los reinicios de `:380-383`. Son unas 45-55 líneas, y la delegación devuelve unas 10. Quedaría en torno a 420. Además, ningún `.editorconfig` ni documento fija un límite de 400 (la ficha lo admite con `[PREGUNTA]`). Escenario: la sesión implementa fielmente y no puede cumplir el criterio, o recorta de más para llegar. Corregir: criterio medible («la lámina fuera, sin cambiar nada más; el recuento baja en ≥ N líneas») o ampliar el alcance a otra extracción (p. ej. los resúmenes), contando archivos.
2. **Menor** — `historia-053…md` CA-H053-3: `PendingSummaryCount` hace falta en `CpuWaterSolver`, y en la GPU el equivalente es `ReadsOwed`, que no distingue resúmenes de láminas. La ficha no dice cómo se comprueba en la GPU ni qué archivo toca (`WaterSimulation.cs` queda fuera de los 3 de producción). Concretar el contador de la GPU o limitar el criterio a la gemela.
3. **Menor** — Índice de la épica `production/epics/hidrologia.md` sin filas 052 y 053 (la última es la 051, `:111`). `comprobar-epicas.ps1` lo avisará; lo escribe la principal al integrar. Además, 053 no dice si va antes o después de obras-hidráulicas 011 (mismo `GpuWaterSolver.cs`): añadir «en serie con 011/012a».

Sin más defectos: la 053 en 3 archivos de producción y la 052 en 2 cumplen ≤ 5.

## Repaso (f179db27)
1. Corregido: CA-H052-3 mide la bajada (>= 35 lineas), sin tope de 400.
2. Corregido: CA-H053-3 limitado a la gemela (`CpuWaterSolver`).
3. Serie 052 -> 053 -> 011 -> 012a anotada en ambas fichas; las filas de la epica las escribe la principal al integrar (descartado aqui por ese motivo).
