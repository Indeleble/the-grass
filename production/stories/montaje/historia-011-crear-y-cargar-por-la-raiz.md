# Historia 011: Crear y cargar por la raíz; continuidad de hash con guardado en medio

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso — hecha la parte de carga; faltan CA-4 (crear), CA-5 y CA-7, que esperan a 015 y 023, y CA-6 falla (ver «Pendiente»)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r45-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado` e `inicio-y-fin` (aprobadas)
**Requisitos**: TR-guardado-002, TR-partida-002, TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D2, D6 (carga), D9, D10 historia 11 y criterios 4 y 5; ADR-0012 (aprobado), D2, D13, P7; ADR-0024 (aprobado), D1–D5
**Resumen del ADR**: crear = el orquestador de ADR-0024 llena el mundo montado por la raíz; cargar = `WorldLoader`/`SaveCoordinator.Restore` importan en un mundo recién montado, con el anfitrión de mods iniciado con el contador de pasos de la cabecera. La entrega (pausa a 1x, primera publicación completa con `StandAt`) es de ADR-0024 D5. La raíz conecta el registro de órdenes (015).
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0012 2026-12-02 · ADR-0024 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: D2; TD-359 (parte: `StandAt` al crear y cargar); comprueba A3 (versiones por trozo de `TerrainChangeRecorder`)
**Comprobado en el código (2026-12-12)**: `CreationOrchestrator` e `ICreationStep` no existen (estado-de-la-partida 004, Lista). `SaveCoordinator.Restore(StateSectionSet, SimulationWorld, ILoadContext)` existe. Nadie llama a `PublisherRegistry.StandAt`.

## Criterios de aceptación
- [x] CA-MON011-1 (criterio 4 de ADR-0029): GIVEN semilla fija, colonos creados por comando y un mod de prueba con estado (de `tests/TestMods`) THEN N días seguidos dan el mismo hash que N/2 + guardar + montar de nuevo con la raíz + cargar + N/2. → `SessionContinuityTests.SavedAndLoadedHalfway_GivesTheHashOfTheGameThatWasNeverSaved`
- [x] CA-MON011-2 (criterio 5): misma semilla y días dan el mismo hash con `InlineSimulationRunner` y con `ThreadedSimulationRunner`, con guardados y publicaciones entre pasos pedidos desde otro hilo durante la ejecución (por `RunBetweenSteps`, 005). → `RunnerEquivalenceTests`
- [x] CA-MON011-3: al cargar, el anfitrión de mods se inicia con el paso de la cabecera antes de construir el mundo (por el contador de la petición de 010a, CA-MON010a-9); un mod que cuenta pasos sigue contando sin salto. → `SessionContinuityTests.Load_StartsTheModsAtTheStepOfTheHeader` y el contador del mod en el test de CA-1
- [ ] CA-MON011-4: crear por el orquestador y cargar terminan con `StandAt` y una publicación completa igual a la de un mundo que llegó a ese paso sin guardar. → solo la carga: `SessionContinuityTests.Load_EndsWithTheFullPublicationOfAGameThatWasNeverSaved`. Crear espera a 023
- [ ] CA-MON011-5: el registro de órdenes tras cargar es igual al de antes de guardar (conectado con 015). → sin hacer: el registro de órdenes no está en el guardado (015, `Lista`)
- [ ] CA-MON011-6 (A3): un cambio de terreno antes de guardar: tras cargar, las versiones por trozo de `TerrainChangeRecorder` dan los mismos trozos «cambiados» que sin guardar. Si falla, se anota y se propone historia en la épica del terreno (no se arregla aquí). → **falla**: `SessionContinuityTests.Load_KeepsTheChunkVersionsOfAChangeOfTheTerrain` (en `Skip`): versión 1441 sin guardar, 0 tras cargar

- [ ] CA-MON011-7 (revisión de montaje, M-3): crear la partida por el orquestador y dar un paso da cero violaciones de `resources.audit`, también con existencias iniciales. Entran por `resources.enter` o, si el orquestador las pone directamente, se llama a `Restart` de la cuenta al terminar la creación (hoy solo se reabre al importar, `ResourceSites.cs:321`). → sin hacer: no hay orquestador (estado-de-la-partida 004 y 023)
- [x] CA-MON011-8 (revisión de la raíz, B-1): cargar monta la raíz con `SessionRequest.LoadsASave` (024), y las causas de muerte se resuelven a sus códigos (tabla `death_causes`, que hoy nadie registra en `ContentIdResolver`). → `SessionContinuityTests.Load_ResolvesTheCausesOfDeathToTheirCodes`
- [x] CA-MON011-9 (revisión de la raíz, B-2): el test de continuidad de CA-1 incluye una muerte, un nacimiento y un `needs.set_workday` **después** de cargar. → en el test de CA-1

## Notas de implementación
- El orquestador es de estado-de-la-partida 004 y la creación sobre la raíz, de 023; aquí se conectan la carga y la entrega.
- D15 (2026-12-12): **el montaje recibe el terreno ya hecho**. Al crear lo genera la creación (023); al cargar lo produce la carga antes de `Build`, regenerando el valle con la semilla de la cabecera (022; ADR-0012 D13), y `ImportState` aplica encima lo guardado.
- Revisión r36: `WorldLoader.Load` recibe hoy `Func<SimulationWorld>` y llama a la fábrica sin pasarle nada (`WorldLoader.cs:20-23`). Para montar con la raíz hace falta el paso de la cabecera (mods, CA-3) y la semilla y el tamaño (valle, D15). La fábrica pasa a recibir lo leído (`SaveHeader` o `SaveFile`). La instantánea del terreno de ADR-0012 D6 (valle que ya no se regenera igual) no es de esta historia.
- Revisión r36 (M-3, CA-7): si hay que llamar a `Restart` de la cuenta al terminar la creación, la llamada va en el orquestador (estado-de-la-partida 004) o en `GameSession`; si cae en un archivo del orquestador, se añade a la lista de archivos (quedan 4 de 6).
- Revisión r36 (CA-4): «publicación igual» se compara canal a canal (`TerrainPublisher`, `SettlerPublication`, `GameStateChannel`): mismas filas y mismas versiones por trozo.
- Revisión de montaje, M-2: los códecs de recursos escriben cada ID de texto en línea, no un ordinal sobre una lista delante (ADR-0012 D1), y ante un ID desconocido lanzan por el primero, sin alias ni lista de ausentes (D11). `[PREGUNTA: aplicada la recomendada: no se cambia el formato aquí (nota ADR-0012 2026-12-03: sin compatibilidad hasta el vertical slice); queda en deuda TD-430]`.

## Fuera de alcance
- `Game` (013). Fundadores (ADR-0024, espera a D7).

## Archivos
- src/Simulation/Session/SessionLoad.cs (nuevo)
- src/Simulation/Session/GameSession.cs (`Deliver`)
- src/Simulation/Saving/WorldLoader.cs (la fábrica del mundo recibe lo leído)
- src/Simulation/Saving/ContentIdResolver.cs (`RegisterCodes`)
- tests: `Session/SessionContinuityTests.cs`, `Session/RunnerEquivalenceTests.cs` (nuevos); la firma nueva de `WorldLoader` en `Guardado/AtomicLoadTests`, `CorruptionTests`, `FinishedGameSaveTests`, `TableLoadTests`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde; los de hilos con tiempo máximo.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionContinuityTests|FullyQualifiedName~RunnerEquivalenceTests"`):
`Con error: 5, Superado: 1, Omitido: 1`. Los cinco de `SessionContinuityTests` fallan con `System.NotImplementedException` (`SessionLoad.Load` sin implementar). El superado es CA-MON011-2: comprueba los ejecutores que ya existían (005) sobre la raíz, así que no tiene fallo previo.
**Verde final**: `dotnet test TheGrass.sln`: Simulation 6978 pasan, 2 omitidos (uno es CA-MON011-6), 0 fallan; Presentation 1119 pasan. Después se ampliaron las aserciones de CA-4: `SessionContinuityTests` y `RunnerEquivalenceTests`, 6 pasan, 1 omitido. Build sin avisos y `dotnet format --verify-no-changes` sin cambios. Sin soak (no hay SimCli que monte por la raíz).

## Decisiones propias
- `SessionLoad.Load` impone sobre la petición del anfitrión la semilla, el retraso del agua y el paso de la cabecera (`SessionLoad.OfTheSave`).
- La entrega pide una publicación completa poniendo el interés de la vista (`GameSession.Deliver`); la vista lo sustituye después con el suyo.
- Los códigos de sustrato salen de la lista del terreno recibido; los de causa de muerte, de `DeathCauses` (`SessionLoad.Register`).
- Los fallos de mods (`ModFailures`) no se guardan: tras cargar la lista empieza vacía.

## Pendiente
- CA-4 (crear), CA-5 y CA-7: dependen de 023 (bloqueada por estado-de-la-partida 004) y de 015. Propuesta: partir en una historia 011b con esos tres.
- CA-6 (A3): `TerrainChangeRecorder` no guarda sus versiones por trozo. Propuesta: historia en la épica del terreno; al hacerla se quita el `Skip`.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS sobre lo implementado (la historia no está completa) · Archivos: SessionLoad, GameSession, WorldLoader, ContentIdResolver. La hizo la misma sesión que implementó.
1. La carga no compara `Header.Mods` con los mods de la petición — Consecuencia: un mod distinto da «dañado» o carga sin aviso si no tiene estado — Propuesta: deuda (disparador: pantalla de cargar, ADR-0012 D13).
2. De los valores guardados que mandan sobre `data/` solo se aplica R; `WorldStepSeconds` y `SubstepsPerNaturalDay` salen del contenido — Consecuencia: si cambian en `data/`, un guardado anterior sigue con los nuevos — Propuesta: deuda (disparador: compatibilidad de guardados, vertical slice).
3. No se comprueban la versión del generador, el hash del valle ni las versiones de azar de la cabecera — Consecuencia: un generador cambiado da un valle distinto bajo el guardado — Propuesta: con 022 (ADR-0012 D13).

## Dependencias
- Depende de: 005, 010a, 015, 022, 023, 024, 025, 026.
- Conflictos: `WorldLoader.cs` con 015 (va antes) y `GameSession.cs` con 010b, 013, 014 y 018 a 020; no a la vez.
- Desbloquea: 017.
- En paralelo con: 010b, 013, 014.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La línea base nace en 017.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
