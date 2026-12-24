# Historia 032b: Tormenta, factor y sumas de percolación en la gemela

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r767-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
Parte de la [032](historia-032-humedad-en-el-paso-de-la-gemela.md).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F2 a F4
**Pruebas**: `pruebas.md` (en borrador), CA-43 (dentro del paso)
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D4, D6, D9, D10
**Resumen del ADR**: la tormenta infiltra en su primer paso y vierte la lluvia pendiente por la entrada de lluvia; la percolación se escala por tramo y se suma por trozo.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] ADR-0013 D4: en el primer paso de una tormenta, la gemela hace la pasada de infiltración de la tormenta (018) y vierte la lluvia pendiente dentro de la entrada de lluvia, sin pasada aparte; balance exacto con lámina, W, restos y pendiente. Un trozo inactivo que recibe lluvia vertida se activa (revisión de la 018).
- [ ] ADR-0013 D6 y D9: la percolación de cada celda se escala por el factor de su tramo que llega en la entrada del paso (sin factor recibido, 1); las capas derivadas llegan por trozos sucios en la entrada del paso.
- [ ] ADR-0013 D2 y D10: las sumas de percolación por trozo (múltiplos de 4.096 f) se acumulan en el solver como estado y se leen por un miembro de `IWaterSolver` con implementación por defecto, para no tocar los demás solvers en esta historia.
- [ ] `IWaterSolver` declara con un miembro por defecto si el solver ejecuta la humedad: `false` por defecto (también el de GPU, hasta la 039c) y `true` en `CpuWaterSolver`. La 033a lo lee para montar o no el suelo.
- [ ] D19 (2026-12-12): en un subpaso de humedad, infiltración y evaporación recorren también los trozos que la superficie no calcula (040), y el resumen de esos trozos se rehace con el agua que queda. Igual bit a bit que calculando todos.
- [ ] Todo lo anterior da el mismo resultado con 1 y con 16 hilos y con el paso repartido.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: la pasada de infiltración de la tormenta (una vez por tormenta) ≤ 40 ms a 4 km, 16 hilos, máquina de referencia de agua-nucleo §10, y un subpaso con trozos sin calcular dentro de los 40 ms de la 032a. Valor propuesto para data/water/core/core.jsonc como twin_storm_infiltration_budget_ms = 40; se mide y se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- Sustituir `StormRain.At` en la entrada de la partida: va con el montaje (033a). Cierre del día (033a). Hash y guardado (033b). Foto de H (034a, 034b). GPU (039a a 039c).

## Archivos
- src/Simulation/Water/SoilStep.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterStepInput.cs
- Test: tests/Simulation.Tests/Water/SoilStormAndPercolationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SoilStepTests|FullyQualifiedName~SoilStormAndPerc"` con solo las firmas: 15 fallan, 13 pasan (12 de la 032a y el de D19, que la 032a ya cumplía). Algunas aserciones:
- `Storm_KeepsTheBalanceExact`: `Assert.Equal() Failure: Expected: 520240496640, Actual: 332335677440`.
- `Storm_WakesTheStillChunksItRainsOn`: `Assert.NotEmpty() Failure: Collection was empty`.
- `Percolation_IsScaledByTheFactorOfItsReach`: `Expected: [6384, 6384, 0, …], Actual: [0, 0, 0, …]`.
- `EditedLayers_ReachTheSubstepWithTheirDirtyChunks`: `Assert.Equal() Failure: Collections differ` (la gemela leía las capas del llamante sin que se le enviaran).
- `Substep_RunsInfiltrationBucketAndLateral_…` (032a, con la referencia a mano en múltiplos de 4.096 f): `Expected: [468611072, …], Actual: [468610810, …]`.

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 014, 032a.
- Desbloquea: 033a, 034a, 035.

## Criterio añadido por la revisión r354 (2026-12-19, m3)
- [ ] CA-H032b-R1: cada celda se limita con el hueco de todo su tramo (`SoilBucket.cs:104`, `BucketConditions.AquiferRoom`), así que N celdas pueden percolar N veces ese hueco; `Aquifer.CloseDay` (`:88-91`) lo conserva descargando el exceso al cauce al día siguiente. Esta historia decide por escrito: repartir el hueco entre las celdas del tramo, o aceptar el atajo y documentarlo en la ficha con su efecto; con test de conservación en cualquiera de los dos casos. `[PREGUNTA: aplicada la recomendada]` (2026-12-24) Aceptar el atajo y documentarlo: repartir el hueco obliga a tocar `SoilBucket.cs`, un sexto archivo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
