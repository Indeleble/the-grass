# Historia 029f: La lámina pedida entra en el hash al publicarse

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r124-gpu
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
- [x] CA-HID029f-1 (D70): entre p y p + R el hash lleva el paso pedido, no la lámina; el hash de cada paso es el mismo llegue la lámina enseguida o no llegue hasta que se espera.
- [x] CA-HID029f-2 (D70): en p + R la publicación toma la lámina llegada o la espera con `IWaterSolver.WaitSheet(paso)`; con la lámina retrasada se publica la misma lámina que con la puntual.
- [x] CA-HID029f-3 (D70): al guardar con una lámina pedida y no publicada, el guardado la espera y la guarda junto al paso pedido; cargado ese guardado, la partida publica en p + R la misma lámina y da los mismos hashes que la que siguió sin guardar.
- [x] CA-HID029f-4: la gemela entrega con `WaitSheet` la lámina del paso pedido una vez terminado; si no se pidió ese paso o no ha terminado, lanza.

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
- Test: tests/Simulation.Tests/Water/WaterSheetArrivalTests.cs (nuevo), WaterProcessesTests.cs, WaterContractsTests.cs, WaterSimulationDelayTests.cs, CpuWaterSolverFlowTests.cs, WaterSavingTests.cs; tests/Simulation.Tests/Session/SessionFixture.cs (firma)

## Evidencias
**Tipo**: Lógica · **Exigido**: tests unitarios.
**Fallo inicial** (2026-12-14):
- `ccf620ce`, `WaterSheetArrivalTests` (CA-1 a CA-3): 3 de 3 fallan por lo esperado: `Assert.Equal() Failure: Values differ` (hash con la lámina puntual frente a la retrasada; hash del guardado cargado) y `InvalidOperationException: The sheet of step 2 has not arrived at step 5.`
- `bd98d13b`, CA-4 y contrato: no compila, `CS1061: 'CpuWaterSolver' does not contain a definition for 'WaitSheet'`.
- Cambio obligatorio de la revisión (versión de la sección): `SectionOfAnotherVersion_FailsNamingTheWater(2)` y `Section_RoundTrips…` fallan con la versión 1.
**Verde final** (`17453bca`): rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: 7328 + 1303, 0 fallos; `dotnet format --verify-no-changes` limpio. Lentas de `Water` sobre `32851db1`: 21 de 21 (9 min 17 s); el cambio posterior (`17453bca`) solo sube la versión de la sección y lo cubren las rápidas.

## Desviaciones
- **Sin soak** (instrucción del prompt). Cambia el hash de la gemela: entre p y p + R ya no lleva la lámina. Si hay hashes de referencia de SimCli o de soak, la principal los regenera al integrar.
- **Archivos**: 6 de `src` (el prompt preveía 4). `WaterSimulation.cs` (pasa `WaitSheet` al solver) y `WaterSaving.cs` (el guardado añade la lámina) estaban libres y se reclamaron en la sesión, junto con `tests/Simulation.Tests/Session/SessionFixture.cs` (firma nueva del puerto).
- **El guardado ya no es byte a byte el hash** (lo admite `ISavableState`): la sección lleva tras los bytes del hash la lámina pedida y esperada. Versión de la sección 1 → 2, sin migración. `[PREGUNTA: aplicada la recomendada: no se conservan guardados de la versión 1, todavía no hay partidas que conservar]`

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED (tras un cambio obligatorio ya arreglado) · Archivos: IWaterSolver, CpuWaterSolver, WaterSimulation, WaterPublication, WaterSaving, GpuWaterSolver
1. El formato de la sección cambiaba y `StateVersion` seguía en 1, en contra del contrato de `ISavableState`: un guardado antiguo se habría leído desalineado. Consecuencia: carga errónea sin diagnóstico. Propuesta: arreglado en `884f0bfd` (test) y `17453bca` (versión 2).
- ADRs: ADR-0002 D3 (publicar en p + R, esperar antes que publicar otra cosa), ADR-0001 D5 y ADR-0012 D2/D9 (copia en el límite de paso, bloqueante como `Export`): COMPLIANT. Arquitectura: sin Godot en `Simulation`, sin orden de diccionario nuevo. TDD: test antes de implementación en los tres pares.

## Dependencias
- Depende de: historia-029b-solver-de-gpu-nucleo.md
- Desbloquea: historia-029c-solver-de-gpu-lecturas.md (CA-HID029c-5)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Desviación: sin soak, por el prompt.)
- [x] Si cambia lo visible: no cambia.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
