# Historia 023: Crear una partida: el orquestador sobre la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r61-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (aprobado), reglas 4 y 9
**Requisitos**: TR-partida-002, TR-tiempo-006
**ADR**: ADR-0024 (aprobado), D1, D2, D5, D6; ADR-0029 (aprobado), D1, D2, D7
**Resumen del ADR**: el orquestador recorre cinco fases en orden fijo y rechaza una lista incompleta; los actos son comandos aplicados sin dar un paso; los puertos sin sistema tienen un neutro anotado.
**Versión del ADR**: ADR-0024 2026-12-03 · ADR-0029 2026-12-12
**Decisiones**: D15 y D16 del 2026-12-12 (sin generación provisional: SimCli y el juego crean por el orquestador).
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12)**: `CreationOrchestrator`, `ICreationStep` y `CreationRequest` no existen (estado-de-la-partida 002, 004 y 005, `Lista`). La raíz necesita el terreno para montar el mundo (D15) y los pasos de campamento y fundadores necesitan la cola de ese mundo: la 004, tal como está escrita, no prevé dónde se monta. **(r53)** La 004 ya lo prevé (CA-EST004-7: función de montaje llamada tras `generacion`; los pasos posteriores leen el mundo montado del contexto). `CreationRequest` y `CreationValidator` ya existen (002 implementada; `data/game/setup/` autorizada en D22).

## Criterios de aceptación
- [x] CA-MON023-1: una sola llamada (contenido, semilla como texto y tamaño) devuelve el mundo creado por el orquestador, con las cinco fases en orden, el paso 0, En pausa a 1x y la cola vacía. — `OneCall_GivesAGameInProgressAtStepZeroWithAnEmptyQueue`, `Steps_AreOnePerPhaseInOrder_…` (la pausa a 1x la pone el anfitrión)
- [x] CA-MON023-2: la generación es la real (022); el mundo se monta con `GameSession.Build` sobre su terreno, una sola vez, antes del asentamiento. — `TheWorld_IsMountedOnceOnTheGeneratedTerrain`; el orden, `CreationOrderTests` (estado-de-la-partida 004)
- [x] CA-MON023-3: asentamiento, campamento y fundadores son neutros `Absent…` en un solo archivo, sin estado y sin emitir comandos, y aparecen en `AbsentSystems`. — `NeutralSteps_EndWellWithoutUsingTheContext`, `AbsentSystems_ListsTheThreeStepsWithNoSystem`, `AbsentTypes_HaveNoStateNoHashAndNoInputs`
- [x] CA-MON023-4: misma semilla, tamaño y datos dan el mismo hash; otra semilla, otro. — `SameRequest_SameHash_AndAnotherSeed_Another`
- [x] CA-MON023-5: una semilla vacía o un tamaño no válido se rechazan con su código y no se monta ningún mundo. — `ABlankSeed_…`, `ASizeThatIsNotOffered_…`
- [x] CA-MON023-6: crear y dar un paso no da violaciones de `resources.audit`. — `ACreatedGame_RunsAStepWithoutViolationsOfTheAudit`

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: la 004 recibe una función que monta el mundo a partir del terreno, llamada tras `generacion`; el orden de fases de ADR-0024 D1 no cambia]`
- `[PREGUNTA: aplicada la recomendada: los tres pasos sin sistema son neutros; no son la «generación provisional» que D16 descarta, porque el terreno es el real]`. El real de asentamiento llega con generación 021 e hidrología 009 y 010; fundadores espera a lo que dice ADR-0029 D7. Cada uno borra su neutro.
- El ejecutor, la publicación completa y `StandAt` los conectan 011 y los puntos de entrada.

## Fuera de alcance
- Cargar (011). SimCli (010b) y `Game` (013). Progreso publicado y descarte de la partida anterior (estado-de-la-partida 005).

## Archivos
- src/Simulation/Session/SessionCreation.cs (nuevo)
- src/Simulation/Session/SessionCreationSteps.cs (nuevo)
- src/Simulation/Session/AbsentCreationSteps.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs
- tests/Simulation.Tests/Session/SessionCreationTests.cs (nuevo)
- tests/Simulation.Tests/Session/AbsentPortsTests.cs y GameSessionTests.cs (listas doradas de neutros y sistemas ausentes)

`GameSession.cs`, previsto, no hizo falta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SessionCreationTests|FullyQualifiedName~AbsentPortsTests|FullyQualifiedName~GameSessionTests.AbsentSystems"` con solo firmas: 13 fallan, 16 pasan. Los de `SessionCreationTests` por `System.NotImplementedException` en `SessionCreation.Create` y `SessionCreation.Steps`; `AbsentSystems_WithTheDefaults_ListsEverySystemWithANeutral` y `AbsentSystems_ListsEveryNeutralThatIsMounted` por `Assert.Equal() Failure: Expected: "campsite", Actual: "health"`.
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings, `dotnet format --verify-no-changes` correcto. `dotnet test TheGrass.sln`: en `Simulation.Tests` 7320 pasan y 1 falla de 7321 (las marcadas `Omitidas` no se ejecutan). El fallo es `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo: 42,7 s con la máquina cargada), ajeno a esta historia (D28); ejecutado solo, pasa.

**Desviaciones:** sin /soak-test (no hay línea base hasta la 017). La dependencia montaje 022 y estado-de-la-partida 004 se han usado según están en `main`.

**Decisiones propias:** nombres `SessionCreation`, `NewGameRequest` y `NewGameResult`; el anfitrión entrega mods, puertos y R del agua en la petición (`Simulation` no lee ese registro); IDs de sistema ausente `settlement`, `campsite` y `founders`, fijos en `SessionPorts.AbsentSystems`.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SessionCreation, SessionCreationSteps, AbsentCreationSteps, SessionPorts
Revisión hecha por la misma sesión. Sin cambios obligatorios.
1. Una creación que falle por algo que no sea el rechazo de la petición devuelve `Session` nula con `ReasonCode.None`; hoy no puede pasar (los neutros no emiten comandos) — Consecuencia: el anfitrión no sabrá por qué falló — Propuesta: deuda (disparador: estado-de-la-partida 005).
2. `settlement`, `campsite` y `founders` están fijos en `SessionPorts.AbsentSystems`; nada falla si quien sustituya un paso neutro no borra su entrada — Consecuencia: `AbsentSystems` mentiría — Propuesta: deuda (disparador: el primer paso real, generación 021).

## Dependencias
- Depende de: montaje 010a, 022; estado-de-la-partida 002 (implementada) y 004. La 005 (fallo, progreso, descarte) puede ir antes o después: si va antes, esta historia pasa la acción de descarte vacía.
- Desbloquea: 010b, 011, 013.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
