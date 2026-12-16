# Historia 009: Asentamiento no explícito

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r64-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 16
**Pruebas**: `pruebas.md` (en borrador), CA-21d (parte de superficie); generación `pruebas.md`, CA-19a y CA-19b
**Requisitos**: TR-agua-010
**ADR**: ADR-0001 — Método del agua (aprobado), D12; ADR-0009 — Generación del mapa (aprobado), D13
**Resumen del ADR**: primero un método no explícito (priority-flood con llenado y desborde) y después unos días del solver.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el asentamiento es de hidrología; determinista.
- Prohibido: el agua asentada en el hash del valle.
- Límite: 0,6 s a 4 km (medido en el spike) dentro de los 50 s del asentamiento.

## Criterios de aceptación
- [x] En un mapa a mano, cada depresión recibe agua hasta su nivel de desborde según el caudal y la salida, y las celdas del cauce tienen la lámina de régimen con `n_manning_asentamiento`. — `The_channel_carries_the_inflow_at_its_regime_depth`, `A_hollow_of_the_channel_fills_to_its_spill_level_under_the_regime_sheet`, `The_start_pond_fills_up_to_the_lowest_point_of_its_rim`, `A_hollow_the_river_does_not_reach_stays_dry_and_so_does_the_dry_ground`
- [x] Todas las celdas del cauce y de la charca inicial tienen lámina ≥ `profundidad_visible_min_m` (CA-19a y CA-19b de generación). — `Every_cell_of_the_channel_and_of_the_start_pond_shows_water` (mapa a mano; en mapas generados lo comprueba la historia 021 de generación)
- [x] El resultado es un `WaterState` en unidades enteras, igual en dos ejecuciones. — `The_same_valley_settles_the_same_twice_and_its_ground_does_not_change`
- [x] El terreno y el mapa estático no cambian (CA-28 de generación). — el mismo test (la cota de entrada no cambia; el mapa estático no se recibe como algo escribible)

## Notas de implementación
- Referencia: `Depresiones.cs` de `prototypes/spike-agua-gpu-multirresolucion` o `spike-agua-fotogramas-optimizacion` (se reescribe).
- Recibe como argumentos el terreno, las celdas del cauce y de la charca, el caudal, `n_manning_asentamiento` y `profundidad_visible_min_m` (no depende de `MapGeneration`); los dos últimos salen de los datos de la historia 011.
- `[PREGUNTA: aplicada la recomendada]` La salida no explícita queda un 12–19 % por debajo en volumen y la completa la historia 010 con días del solver.

## Fuera de alcance
- 010: días del solver y convergencia. El suelo y el acuífero (017–023).

## Archivos
- src/Simulation/Water/DepressionFill.cs
- src/Simulation/Water/ChannelSteadyDepth.cs
- src/Simulation/Water/WaterSettlingStart.cs
- src/Simulation/Water/SurfaceFlux.cs (la raíz cúbica pasa a `internal`)
- src/Simulation/Water/CpuWaterSolver.cs (la conversión de cota a unidades pasa a `internal`)
- tests/Simulation.Tests/Water/WaterSettlingStartTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~WaterSettlingStartTests` con `WaterSettlingStart.Build` sin comportamiento: 8 fallan, 0 pasan.
```
System.NotImplementedException : The method or operation is not implemented.   (7 casos)
A_channel_that_does_not_reach_its_entry_from_its_exit_is_rejected: Expected: typeof(System.ArgumentException), Actual: typeof(System.NotImplementedException)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 7357 y Presentation 1119, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` limpio.

**Tiempo a 4 km** (test temporal en Release, no commiteado; valle sintético de 2000 × 2000 con cauce de 8 celdas): 0,44–0,48 s, 0,72 s la primera vez (JIT). Límite de la historia: 0,6 s.

## Decisiones y desviaciones
- `[PREGUNTA: aplicada la recomendada]` La lámina de régimen es **una sola para todo el río** (un tramo: anchura = área del cauce / su longitud; pendiente = desnivel entre entradas y salidas / longitud), Manning con sección rectangular. Los días del solver (010) corrigen las diferencias locales.
- `[PREGUNTA: aplicada la recomendada]` Solo reciben agua las depresiones que tocan el cauce o la charca; las demás empiezan secas (sin lluvia en el asentamiento no tienen aporte).
- `[PREGUNTA: aplicada la recomendada]` El único desagüe del llenado son las celdas de salida; el resto del borde es pared, como en la gemela.
- La charca queda a su nivel de desborde, no al nivel del río aunque esté conectada con él (parte del déficit que completa la 010).
- El mínimo visible se fuerza en toda celda de cauce y charca, también si la física daría menos (lo exige el criterio 2).
- Las dependencias (002 y 011) están `Implementada`, no `Hecha`. Permiso de `src/Simulation/Water/`: el encargo y el reclamo de la sesión.
- Sin soak (no lo pide el encargo; SimCli aún no asienta agua).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `DepressionFill.cs`, `ChannelSteadyDepth.cs`, `WaterSettlingStart.cs`, `SurfaceFlux.cs`, `CpuWaterSolver.cs`, `WaterSettlingStartTests.cs` (revisión de la propia sesión)
1. La lámina de régimen solo está probada en un cauce recto; en uno diagonal o con meandros la anchura sale de área / longitud del camino de 8 vecinos. — Consecuencia: el agua asentada podría quedar algo alta o baja en el valle generado y necesitar más días del solver. — Propuesta: medir en la historia 021 de generación (diferencia de volumen tras los días del solver).
2. El tiempo a 4 km está medido en un valle sintético, sin test que lo vigile. — Consecuencia: una regresión no se vería hasta medir la generación. — Propuesta: entra en la medida de la generación (CA-24).

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md
- Desbloquea: production/stories/generacion-del-mapa/historia-021-asentamiento-del-agua.md (con la 010)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
