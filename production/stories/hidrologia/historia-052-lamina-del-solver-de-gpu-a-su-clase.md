# Historia 052: La lámina del solver de GPU pasa a su propia clase (deuda TD-487)

> **Épica**: hidrología · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica (refactor sin cambio de comportamiento) · **Estimación**: S
> **Origen**: TD-487 (`production/informes/deuda-tecnica.md`). Su disparador («la próxima historia que lo toque») se cumple: la 002 de obras-hidráulicas (ya en `main`) toca `GpuWaterSolver.cs` (469 líneas en `af97825f`, r789) y la 011 de obras-hidráulicas lo vuelve a tocar.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0001, ADR-0029
> **Última actualización**: 2026-12-23 (r713: creada)

## Criterios de aceptación
- [ ] CA-H052-1: el estado de la lámina de `GpuWaterSolver` (`_requestedSheet`, `_sheetStep`, `_sheetReads`, `CaptureSheet`, `Sheet(...)`, `RequestSheet`, `TryTakeSheet`, `WaitSheet`) vive en una clase interna nueva de `src/WaterGpu/`; `GpuWaterSolver` solo delega. La API pública no cambia.
- [ ] CA-H052-2: ningún comportamiento cambia: los tests de lámina, de paridad con la gemela y el arnés `WaterGpu.Harness` pasan sin tocar sus aserciones; el hash de la partida no cambia.
- [ ] CA-H052-3: la lámina sale entera de `GpuWaterSolver.cs` (campos `_requestedSheet` y `_sheetStep`/`_sheetReads`, `RequestSheet`, `TryTakeSheet`, `WaitSheet`, `CaptureSheet`, `Sheet` y sus reinicios) sin cambiar nada más, y el recuento de líneas del archivo baja en al menos 35 (469 en `af97825f`; se espera en torno a 430). La clase nueva expone también lo que `GpuWaterSolver` usa de `_sheetReads` fuera de la lámina: `Owed` (`ReadsOwed`, TD-514) y `Dispose`. No se fija un límite absoluto: ningún `.editorconfig` ni documento lo escribe. `[PREGUNTA: aplicada la recomendada: medir la bajada, no un tope de 400; una extracción mayor (p. ej. los resúmenes) sería otra historia]`
- [ ] Test primero: uno de caracterización que falle por una aserción real (p. ej. el contrato de `RequestSheet` en el paso en curso y en el terminado sobre la clase nueva, con la clase nueva como firma vacía) antes de mover el código.

## Archivos
Recontados contra `af97825f` (r789; la 002 de obras-hidráulicas ya está integrada): 2 de producción. El test de la clase nueva necesita GPU: va en `tests/WaterGpu.Harness` (`dotnet test` no lo cubre).
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterSheetReads.cs (nuevo; nombre orientativo)
Tests: `tests/Simulation.Tests/Water/` o `tests/WaterGpu.Harness/` (los de lámina existentes; uno nuevo de la clase).

## Fuera de alcance
- Cualquier cambio de la lámina (formato, estados publicados): historia 038.
- TD-426 (contratos de `RequestSheet` y `Load`): historia 053.

## Deuda
- Cierra TD-487. `comprobar-deuda.ps1` con los archivos de arriba.

## Dependencias
- Depende de: 002 de obras-hidráulicas integrada (cumplido). **Debe ir antes de la 011 de obras-hidráulicas** (que toca `GpuWaterSolver.cs`) y de la 012a.
- Desbloquea: 053; obras-hidráulicas 011.
- Serie: 052 → 053 → obras-hidráulicas 011 → 012a (todas tocan `GpuWaterSolver.cs`; en serie, nunca en paralelo). La fila de la épica la escribe la principal al integrar.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Hash igual por construcción: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
