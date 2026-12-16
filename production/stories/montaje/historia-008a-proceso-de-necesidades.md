# Historia 008a: `needs.step` como proceso de la fase 2

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r33-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), orden del paso: desgaste, decisión de servicio, servicio, descanso por agotamiento, muerte por privación y avisos
**Requisitos**: TR-ciclo-005, TR-nec-004
**ADR**: ADR-0029 (aprobado), D4 y D10 historia 8 (partida en 008a y 008b, riesgo previsto en el ADR); ADR-0028 (aprobado), orden `work.assign` → `needs.step` → `settler_transport.step`; ADR-0002 (aprobado), D2 y D4
**Resumen del ADR**: todo lo que corre en un paso es un `IStepProcess`; `needs.step` (fase 2) encadena las piezas de necesidades en el orden de la especificación. Las reglas que dependen de sistemas sin código (frío en casa, declive) no se montan (D7).
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0028 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C5 (parte por paso); TD-285, TD-232 (ampliada, parte de necesidades)
**Comprobado en el código (2026-12-12)**: piezas sueltas con `Run`/`Observe` por colono: `NeedsWear`, `ServiceDecision.Run(SettlerId, int, in SettlerDay, ReadOnlySpan<Ratio>)`, `NeedService`, `ExhaustedRest`, `DeprivationDeath.Run(SettlerId, ReadOnlySpan<Ratio>, ICommandSink)`, `NeedAlerts.Observe(SettlerId, ReadOnlySpan<Ratio>)`; `NeedsParts` agrupa las que tienen estado (`NeedsSavableState.cs:17`). Ninguna es `IStepProcess`. `WarmthWear` y `NightFire` piden `IHomeColdSource`.

## Criterios de aceptación
- [x] CA-MON008a-1: `needs.step` es un `IStepProcess` de la fase 2 que, por cada colono vivo en orden de id, ejecuta desgaste → decisión de servicio → servicio → descanso por agotamiento → muerte por privación → avisos, una vez por paso. — `Descriptor_IsAPerStepProcessAfterWorkAssign`, `Run_OneStep_WearsEveryLivingSettlerOnce`, `Run_With…`, `Run_OnceTheFoodIsReserved_…`, `Run_AsleepAtHome_…`
- [x] CA-MON008a-2: GIVEN un colono sin fuentes (puertos neutros de 009 o dobles «sin nada») THEN sus niveles bajan por paso como en la especificación y muere por privación el día que dicta su umbral (emite `lifecycle.die` con la causa de privación). — `WithoutAnySource_TheSettlerDiesOfThirstWhenTheHoursSay`
- [x] CA-MON008a-3: GIVEN un colono que muere en el paso k THEN desde k+1 ninguna pieza lo procesa ni guarda contadores suyos en el hash (TD-285). — `AfterADeath_NoPieceStepsItOrKeepsAnythingOfIt`
- [x] CA-MON008a-4: sin `IHomeColdSource`, el proceso se monta sin la regla del frío en casa ni el fuego nocturno, y el resto se comporta igual (D7). — `WithoutAColdAtHome_TheWarmthDoesNotWear`
- [x] CA-MON008a-5: el descriptor declara `after: ["work.assign"]` [PREGUNTA: aplicada la recomendada: se declara la arista de ADR-0028 y 009 registra `work.assign` neutro, misma regla que D5]; la arista hacia `settler_transport.step` no se declara hasta que exista. — `Descriptor_…`, `Schedule_WithWorkAssign_RunsItBeforeTheNeeds`
- [x] Determinismo: 100 pasos con 10 colonos dan el mismo hash con dos órdenes de alta distintos. — `AHundredSteps_WithThePeopleEnteredInAnotherOrder_GiveTheSameHash` (ver Decisiones)

## Notas de implementación
- Un solo archivo nuevo de proceso que recibe `NeedsParts` y las piezas sin estado; no cambia la lógica de las piezas.
- Si una pieza necesita la fecha o la hora del día, sale de `StepContext`.

## Fuera de alcance
- `needs.shelter` y el cambio de jornada (008b). Puente con recursos (012). Fundadores (ADR-0024).

## Archivos
- src/Simulation/Settlers/Needs/NeedsStepProcess.cs (nuevo)
- tests/Simulation.Tests/Settlers/Needs/NeedsStepProcessTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedsStepProcessTests"` con solo las firmas: todos los tests fallan con `System.NotImplementedException` en `NeedsStepProcess.get_Descriptor` o `NeedsStepProcess.Run`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 6905 pasan, 1 omitido, 0 fallan; Presentation 1119 pasan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK (una sola batería para 007 y 008a). Soak: no ejecutado, sin línea base hasta 017 (desviación anotada).

## Decisiones
- En el código, la decisión de servicio va **antes** que el desgaste: el desgaste necesita saber si el colono duerme en este paso (F1) y la decisión no escribe niveles y lee los del inicio del paso (CA-19). El resultado es el mismo que «desgaste → decisión» con los niveles del inicio.
- Duerme quien tiene la actividad `Sleep` y ha llegado al hogar; entonces no baja el descanso y lo recupera (CA-15 a CA-18).
- El proceso recibe `Func<NeedsParts>`: las piezas solo existen tras `StartNewGame` o una carga, después de montar la raíz (010a pasa `() => state.Parts`).
- Sin sistema de trabajo, todos siguen el horario sin puesto. No hay parámetro de frío: entrará con clima y edificios, y necesitará guardar el pendiente del fuego nocturno.
- `[PREGUNTA: aplicada la recomendada]` «Dos órdenes de alta»: los ids son el orden de alta; el test invierte el alta de niveles y de procesos, con los mismos ids.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `NeedsStepProcess.cs` y sus tests
1. `WaterExtraction.DepositDay` y `Receive` siguen sin llamador, y ninguna historia de montaje nombra `DepositDay` — Consecuencia: cuando haya agua real, la bebida no volvería al valle (pilar 3) — Propuesta: deuda (disparador: montaje 018, agua en la raíz).

## Dependencias
- Depende de: 006.
- Desbloquea: 010a, 012.
- En paralelo con: 004, 007, 015.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
