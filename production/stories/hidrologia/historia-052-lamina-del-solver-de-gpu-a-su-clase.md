# Historia 052: La lámina del solver de GPU pasa a su propia clase (deuda TD-487)

> **Épica**: hidrología · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica (refactor sin cambio de comportamiento) · **Estimación**: S
> **Origen**: TD-487 (`production/informes/deuda-tecnica.md`). Su disparador («la próxima historia que lo toque») se cumple: la 002 de obras-hidráulicas (ya en `main`) toca `GpuWaterSolver.cs` (469 líneas en `af97825f`, r789) y la 011 de obras-hidráulicas lo vuelve a tocar.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0001, ADR-0029
> **Última actualización**: 2026-12-26 (r836: implementada) · **Rama**: sesion/r836-hidro-052

## Criterios de aceptación
- [x] CA-H052-1: el estado de la lámina de `GpuWaterSolver` (`_requestedSheet`, `_sheetStep`, `_sheetReads`, `CaptureSheet`, `Sheet(...)`, `RequestSheet`, `TryTakeSheet`, `WaitSheet`) vive en una clase interna nueva de `src/WaterGpu/`; `GpuWaterSolver` solo delega. La API pública no cambia.
- [x] CA-H052-2: ningún comportamiento cambia: pasan, sin tocar sus aserciones, los casos de lámina y de salida de `tests/WaterGpu.Harness` (`--case sheet,late-readback,owed-on-exit,save-gpu-load-cpu,summary-equals-twin,render-thread,invalid-in-game,surface-released`). El informe pega la salida. El hash de SimCli no prueba nada aquí: no usa la GPU.
- [x] CA-H052-3: en `GpuWaterSolver.cs` no queda ninguna aparición de `_requestedSheet`, `_sheetStep`, `_sheetReads`, `CaptureSheet` ni del decodificador `Sheet(long, byte[])` (Grep vacío); `RequestSheet`, `TryTakeSheet` y `WaitSheet` solo comprueban el fallo y delegan. La clase nueva expone también lo que `GpuWaterSolver` usa de `_sheetReads` fuera de la lámina: `Owed` (`ReadsOwed`, TD-514) y `Dispose`. El informe anota las líneas antes y después (469 en `af97825f`), sin mínimo. `[PREGUNTA: aplicada la recomendada: sin tope ni bajada mínima de líneas; una extracción mayor (p. ej. los resúmenes) sería otra historia]`
- [x] Test primero: caso nuevo del arnés `sheet-reads`: pedir la lámina del paso terminado la entrega ya; la del paso en curso, solo al acabar; tras reiniciar, ninguna. Con la clase nueva como firma vacía falla el primer supuesto.

## Archivos
Recontados contra `af97825f` (r789; la 002 de obras-hidráulicas ya está integrada): 2 de producción. El test de la clase nueva necesita GPU: va en `tests/WaterGpu.Harness` (`dotnet test` no lo cubre).
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterSheetReads.cs (nuevo)
- tests/WaterGpu.Harness/ReadbackCases.cs (caso `sheet-reads`)
Tests: `tests/Simulation.Tests/Water/` o `tests/WaterGpu.Harness/` (los de lámina existentes; uno nuevo de la clase).

## Fuera de alcance
- Cualquier cambio de la lámina (formato, estados publicados): historia 038.
- TD-426 (contratos de `RequestSheet` y `Load`): historia 053.

## Deuda
- Cierra TD-487. `comprobar-deuda.ps1` con los archivos de arriba.

## Dependencias
- Depende de: 002 de obras-hidráulicas integrada (cumplido). **Debe ir antes de la 011 de obras-hidráulicas** (que toca `GpuWaterSolver.cs`) y de la 012a.
- Desbloquea: 054; 053; obras-hidráulicas 011.
- Serie: 052 → 054 → 053 → obras-hidráulicas 011 → 012a (todas tocan `GpuWaterSolver.cs`; en serie, nunca en paralelo). La fila de la épica la escribe la principal al integrar.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case sheet-reads` (con ventana), `GpuWaterSheetReads` solo con firmas; falla el primer supuesto (pedir la lámina del paso terminado):
```
case sheet-reads: FAIL - NotImplementedException: TheGrass.WaterGpu.GpuWaterReadback 1
```
**Verde final** (lo rellena /dev-story): test `8ba3dbcf` → refactor `aa2d0cc7`.
`Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case sheet-reads,sheet,late-readback,owed-on-exit,save-gpu-load-cpu,summary-equals-twin,render-thread,invalid-in-game,surface-released` (con ventana, sin tocar aserciones):
```
case sheet-reads: PASS
case sheet: PASS
case late-readback: PASS
case owed-on-exit: PASS
case save-gpu-load-cpu: PASS
case summary-equals-twin: PASS
case render-thread: PASS
diagnostic: The water of step 1 is invalid: 1 cells whose inputs overflow int32. Load a state to go on.
case invalid-in-game: PASS
case surface-released: PASS
```
`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2492/2492; Simulation 9823 pasan, 1 omitida, 0 fallan. Build sin warnings y `dotnet format --verify-no-changes` OK. No cambia `src/Simulation` ni `data/`: sin lentas ni soak propio.

**Tras la revisión previa (H1, solo test)**: `sheet-reads` pide además una lámina a mitad de paso (`finishedStep: null`), que no se entrega, y reinicia con esa petición pendiente. El código ya era correcto, así que nace en verde; quitando `_requestedStep = null` de `GpuWaterSheetReads.Clear` (solo para comprobarlo, restaurado) falla:
```
case sheet-reads: FAIL - a sheet or a request survived starting over
```
Con la línea puesta: `--case sheet-reads,sheet,late-readback`, los tres `PASS`.

**Líneas de `GpuWaterSolver.cs`**: 469 antes, 439 después; `GpuWaterSheetReads.cs`, 90.

**Decisiones propias**: la clase se llama `GpuWaterSheetReads`; recibe los búferes (el búfer del agua alterna, no vale guardar su `Rid`); `Request` recibe el paso terminado o `null` a mitad de paso.

## Revisión de código
Autorrevisión, 2026-12-26 (falta la independiente antes de integrar) · Veredicto: APPROVED · Archivos: `src/WaterGpu/GpuWaterSolver.cs`, `src/WaterGpu/GpuWaterSheetReads.cs`, `tests/WaterGpu.Harness/ReadbackCases.cs`.
- Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; rápidas en verde.
- Misma secuencia que antes en pedir, copiar, entregar, reiniciar y liberar; la comprobación de fallo sigue en el solver. Sin cambio de API pública.
- `GpuWaterSolver.cs` sigue por encima de unas 300 líneas: ya lo estaba; sin bajada mínima (CA-H052-3).

**Deuda** (`comprobar-deuda.ps1 -Rama`): TD-487 cerrada por esta historia. TD-488 y TD-489 (mismo archivo) no se pagan aquí: cambian comportamiento y tienen historia 054 `Lista`, que va tras esta. TD-485 y TD-490 (carpeta): no las toca; su disparador (partida en marcha en `Game`) parece cumplido, porque `SessionHost` monta `GpuWaterPort`.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Hash igual por construcción: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
