# Historia 053: Contratos de `RequestSheet` y `Load` del solver, sin silencios (deuda TD-426)

> **Épica**: hidrología · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: TD-426 (revisión de código de hidrología 002-004, hallazgo 6), vigente en la rama `sesion/r697-acequia-002`: `CpuWaterSolver.RequestSheet` (`:187`) guarda un paso ya pasado y no lo captura nunca; `Load` (`:121-139`) pone `_pendingSubsteps = 0` y vacía `_summaries` aunque haya un paso a medias; `_summaries` solo se vacía al tomar o cargar.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0001, ADR-0029
> **Última actualización**: 2026-12-23 (r713: creada)

## Criterios de aceptación
- [ ] CA-H053-1: `RequestSheet(step)` con `step` anterior al último comenzado (`_step`) lanza `InvalidOperationException` en la gemela y en la GPU (hoy se ignora sin avisar). `step == _step` con el paso a medias sigue esperando a su fin; un paso futuro sigue admitido. Test antes: la aserción que falla es «no lanzó».
- [ ] CA-H053-2: `Load` con subpasos pendientes y el solver sano lanza `InvalidOperationException` (como `ExportState`, `ThrowIfMidStep`); tras un fallo (`_failed`) sigue permitido, es su vía de recuperación. `[PREGUNTA: aplicada la recomendada: rechazar y no descartar en silencio; antes de implementar, Grep de los llamadores de Load (WaterSimulation.Load, SessionWaterSettlement, WaterSaving) para confirmar que todos cargan en frontera de paso; si alguno no, parar y consultar]`
- [ ] CA-H053-3: los resúmenes no tomados no se acumulan sin límite: un test de larga duración (WaterSimulation con R pasos) comprueba que el número de resúmenes pendientes del solver nunca supera R + 1, con una propiedad interna `PendingSummaryCount` solo para tests, en `CpuWaterSolver`. Se limita a la gemela: en la GPU el equivalente es `ReadsOwed`, que no distingue resúmenes de láminas, y la paridad de lanzamientos ya cubre el contrato por CA-H053-1 y -2. Si no se cumple, el arreglo es de quien toma (`WaterSimulation`); entonces se anota y se consulta (fuera de los 5 archivos).
- [ ] CA-H053-4: el contrato queda en el comentario de `IWaterSolver` (por qué lanzan, no qué hacen).

## Archivos
Recuento contra `sesion/r697-acequia-002`: 3 de producción.
- src/Simulation/Water/CpuWaterSolver.cs
- src/WaterGpu/GpuWaterSolver.cs (la lámina vive en la clase de la 052 si ya está integrada; entonces es ese archivo)
- src/Simulation/Water/IWaterSolver.cs
Tests: `tests/Simulation.Tests/Water/` (gemela) y el arnés de `WaterGpu` (paridad de los dos lanzamientos).

## Fuera de alcance
- TD-450 (cota de `Load`): descartada, ver el registro de deuda.
- Cambiar quién toma los resúmenes.

## Deuda
- Cierra TD-426. `comprobar-deuda.ps1` con los archivos de arriba.

## Dependencias
- Depende de: 002 de obras-hidráulicas integrada, 052 (mismos archivos de la GPU).
- Conviene antes de la 010 de obras-hidráulicas (toca `CpuWaterSolver.cs`).
- Serie: 052 → 053 → obras-hidráulicas 011 → 012a (comparten `GpuWaterSolver.cs`; en serie, nunca en paralelo). La fila de la épica la escribe la principal al integrar.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Hash igual: solo lanza donde antes se ignoraba.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
