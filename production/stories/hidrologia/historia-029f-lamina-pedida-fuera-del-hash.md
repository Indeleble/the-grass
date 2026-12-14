# Historia 029f: La lámina pedida entra en el hash al publicarse

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r124-gpu (cadena con la 029c)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisión D70 del usuario (2026-12-14), sobre el bloqueo de CA-HID029c-5 y el hallazgo 3 de `production/informes/revisiones/codigo-2026-12-13.md`: el hash dependía de cuándo llegaba la lámina pedida, porque `WaterPublication.WriteState` escribía la lámina llegada entre p y p + R.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Requisitos**: TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D5 y D13; ADR-0002 — Bucle de simulación (aprobado), D3 (la lámina se publica en p + R, nunca «cuando llega») y D11 (hash); ADR-0012 — Guardado y carga (aprobado), D2
**Resumen del ADR**: lo que se publica, se publica en p + R, esperando si hace falta; el hash es determinista con cualquier solver.
**Versión del ADR**: ADR-0001 2026-11-29; ADR-0002 y ADR-0012 en su versión aprobada vigente
**Decisiones**: D70 del 2026-12-14
**Ensamblado**: Simulation (y WaterGpu, solo la firma nueva)

## Criterios de aceptación
- [ ] CA-HID029f-1 (D70): entre p y p + R el hash lleva el paso pedido, no la lámina; el hash de cada paso es el mismo llegue la lámina enseguida o no llegue hasta que se espera.
- [ ] CA-HID029f-2 (D70): en p + R la publicación toma la lámina llegada o la espera con `IWaterSolver.WaitSheet(paso)`; con la lámina retrasada se publica la misma lámina que con la puntual.
- [ ] CA-HID029f-3 (D70): al guardar con una lámina pedida y no publicada, el guardado la espera y la guarda junto al paso pedido; cargado ese guardado, la partida publica en p + R la misma lámina y da los mismos hashes que la que siguió sin guardar.
- [ ] CA-HID029f-4: la gemela entrega con `WaitSheet` la lámina del paso pedido una vez terminado; si no se pidió ese paso o no ha terminado, lanza.

## Notas de implementación
- El guardado deja de ser byte a byte el hash: lleva al final de la sección del agua la lámina esperada (opcional). Cambia el hash de la gemela y el formato de la sección (sin migración: no hay guardados que conservar).
- `GpuWaterSolver.WaitSheet` solo gana la firma; la lectura real es de la 029c (CA-HID029c-4).

## Fuera de alcance
- La lectura de la lámina en la GPU (029c).

## Archivos
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterPublication.cs
- src/Simulation/Water/WaterSaving.cs
- src/WaterGpu/GpuWaterSolver.cs
- Test: tests/Simulation.Tests/Water/WaterSheetArrivalTests.cs (nuevo), WaterProcessesTests.cs, WaterContractsTests.cs, WaterSimulationDelayTests.cs; tests/Simulation.Tests/Session/SessionFixture.cs (firma)

## Evidencias
**Tipo**: Lógica · **Exigido**: tests unitarios.
**Fallo inicial**:
**Verde final**:

## Dependencias
- Depende de: historia-029b-solver-de-gpu-nucleo.md
- Desbloquea: historia-029c-solver-de-gpu-lecturas.md (CA-HID029c-5)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
