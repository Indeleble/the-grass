# Historia 010b: SimCli monta con la raíz, con semilla, azar y cabecera completa

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin sin ventana)
> **Sesión**: **admin** (toca `tools/SimCli`)
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal; `.claude/rules/tests.md` (SimCli escribe hash del estado, de `data/` y mods)
**Requisitos**: TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D1, D7 (cabecera con sistemas ausentes) y D10 historia 10 (parte SimCli); criterio 1
**Resumen del ADR**: SimCli llama a la lista del juego base y a la raíz y elige el ejecutor en línea; no construye nada más. Escribe en su cabecera los sistemas ausentes y los mods cargados.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: tools/SimCli
**APIs de Godot**: Ninguna
**Resuelve**: C1 (parte SimCli), M2; criterio 1 de ADR-0029
**Comprobado en el código (2026-12-12)**: `Program.Run` construye `CommandTypeRegistry`, `CommandQueue`, `SimulationStep` y `SimulationWorld` (`Program.cs:65-70`); `--seed` no alimenta nada; `RunReport.cs:25` escribe siempre «none» como mods.

## Criterios de aceptación
- [x] CA-MON010b-1: `Program.cs` solo llama a `BaseGameContent.Load` y a la creación de 023 (que monta con `GameSession.Build`) y crea `InlineSimulationRunner`; no genera terreno ni construye colas, registros, pasos o mundos. — `SimCli_LoadsTheContentCreatesTheGameAndRunsItInline`
- [x] CA-MON010b-2 (criterio 1 de ADR-0029): test de arquitectura que comprueba que `CommandQueue`, `SimulationStep` y `SimulationWorld` solo se construyen en `src/Simulation/Session/` dentro de `src` y `tools` (los tests quedan fuera). — `QueueStepAndWorld_AreBuiltOnlyInTheSessionFolder`
- [x] CA-MON010b-3: `--seed` llega a la raíz: `--seed 1 --days 3` dos veces da el mismo hash; `--seed 2`, otro. — `Run_ThreeDays_HashesTheSameWithOneSeedAndOtherwiseWithAnother`
- [x] CA-MON010b-4: la cabecera escribe hash de `data/`, semilla, mods cargados (de la raíz) y la lista de sistemas ausentes en orden fijo. — `Header_WithModsAndAbsentSystems_…, Run_OneDay_WritesTheAbsentSystems…`
- [x] CA-MON010b-5: los fallos de mods del destino de D6 salen en el informe. Como SimCli corre con cero mods en el MVP, se prueba sobre `RunReport` con un destino de fallos con dos entradas (mod y día, en orden de llegada); con cero fallos la línea dice «none». — `ModFailures_WithTwo_…, ModFailures_WithNone_SaysNone`
- [x] CA-MON010b-6 (revisión r36): `--seed 1` y `--seed 2` dan hashes distintos (lo que 010a no puede exigir sin terreno distinto); el test de arquitectura de CA-2 falla hoy por `tools/SimCli/Program.cs:62-63` (fallo inicial esperado). — `Run_ThreeDays_…, QueueStepAndWorld_…`
- [x] CA-MON010b-7 (revisión de la raíz, I-2): `GameSession` expone las violaciones de conservación (`ConservationViolations`, como `ModFailures`) y el informe de SimCli las escribe; con ninguna, «none». — `SessionReportTests.ConservationViolations_*, RunReportTests.Violations_*`

## Notas de implementación
- D16 (2026-12-12): **sin generación provisional**. SimCli crea la partida por el orquestador (023); no hay otro camino de terreno (anula la recomendada de la revisión r36, D-2).
- El texto de `--seed` es la semilla de la creación; el tamaño del mapa sale de `data/`.

## Fuera de alcance
- Guardar desde SimCli (guardado-y-carga 015). Línea base (017).

## Archivos
- tools/SimCli/Program.cs
- tools/SimCli/RunReport.cs
- src/Simulation/Session/GameSession.cs (violaciones de conservación)
- tests/Simulation.Tests/Architecture/SingleCompositionRootTests.cs (nuevo)
- tests/Simulation.Tests/Session/SessionReportTests.cs, SimCli/RunReportTests.cs (nuevos)
- tests/Simulation.Tests/SimCli/SimCliProcessTests.cs, Simulation.Tests.csproj (compila `RunReport.cs` enlazado)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; salida de SimCli `--seed 1 --days 3` dos veces con el mismo hash.
**Fallo inicial** (2026-12-12): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SingleCompositionRootTests|FullyQualifiedName~SessionReportTests|FullyQualifiedName~RunReportTests|FullyQualifiedName~Run_ThreeDays|FullyQualifiedName~Run_OneDay_WritesTheAbsent"`: 12 con error de 12.
- `RunReportTests` (5) y `ConservationViolations_*` (2): `System.NotImplementedException`.
- `QueueStepAndWorld_AreBuiltOnlyInTheSessionFolder`: `Assert.Empty() Failure` (SimCli).
- `SimCli_LoadsTheContentCreatesTheGameAndRunsItInline`: `Sub-string not found`.
- `Purposes_IncludeThoseOfHydrology`: propósito sin declarar.
- `Run_ThreeDays_HashesTheSameWithOneSeed…`: `Assert.NotEqual() Failure: Collections are equal` (semillas 1 y 2).
- `Run_OneDay_WritesTheAbsentSystems…`: `Item not found in collection`.
**Verde final** (2026-12-12): build sin warnings, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln`: Simulation 7372 de 7372 (26 min 38 s; 3 benchmarks omitidos), Presentation 1119 de 1119. La batería se compiló sobre `fabe1175`; tras integrarse después terraformación 002 e hidrología 009 se repitieron build y los 12 tests de esta historia, en verde.
`--seed 1 --days 1`, dos ejecuciones: `hash day=1 time=24:00 step=1080 total=5a31ba83a3ceff70`; `--seed 1 --days 3`, dos veces: día 3 `total=4c93c511afd949e3`.
Tiempos (partida de 4 km): Release, crear 3,9–4,3 s y un día 0,24 s; Debug, crear 10,7–12,1 s y un día 1,3 s.

## Decisiones y desviaciones
- En `main` (sesión admin), sin rama propia. Sin soak ni línea base (017, D18).
- `GameSession` expone además `Rejections`, y declara `HydrologyRollPurposes.TextIds` (pedido por hidrología 012; cabe en los archivos de la historia).
- SimCli lee de `data/` el tamaño del mapa y `read_delay_steps` para la petición de creación.
- Líneas nuevas: `absent_systems:`, `mod_failure:`, `conservation_violation:` (con `none`); `mods:` como `id@version` en orden ordinal; `timing` añade `create_ms`, y `total_ms` mide solo los días.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Program.cs, RunReport.cs, GameSession.cs, tests de la historia
1. El test de raíz única busca texto: no ve un `new(...)` asignado a un campo, una propiedad o un `return` — Consecuencia: podría colarse un segundo montaje sin que falle — Propuesta: deuda (disparador: montaje 013, `Game` monta).
2. Cada anfitrión saca de `data/` el tamaño del mapa y `read_delay_steps` para `NewGameRequest` — Consecuencia: `Game` repetirá el código y puede divergir de SimCli — Propuesta: deuda (disparador: montaje 013).
3. Cada ejecución de SimCli en los tests genera el mapa de 4 km en Debug (10–12 s) — Consecuencia: la batería se alarga (hoy 26 min 38 s) y crecerá con cada test de proceso — Propuesta: deuda (disparador: montaje 017, línea base del soak).

## Dependencias
- Depende de: 004, 010a, 023.
- Desbloquea: 017.
- En paralelo con: 011, 013, 014.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La línea base nace en 017.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
