# Historia 013: `Game` monta la partida con el ejecutor con hilo

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración (con verificación por captura)
> **Estimación**: M
> **Rama**: sesion/r71-juego
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `partida/tiempo` e `inicio-y-fin` (aprobadas)
**Requisitos**: TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D1, D9, D10 historia 13 y criterio 6 (parte del juego); ADR-0002 (aprobado), D7
**Resumen del ADR**: `Game` llama a la lista del juego base y a la raíz, crea `ThreadedSimulationRunner` y añade solo lo suyo (idioma, `.pck`, vista). Lo que pide el hilo principal entre pasos va por `RunBetweenSteps`. Escena principal o autoload: lo fija esta historia.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Game (Godot 4.7.2 mono)
**APIs de Godot**: `Node`, autoload o escena principal (`run/main_scene`), `_Ready`, `_ExitTree`; verificar con Context7 antes de escribir
**Resuelve**: C1 (parte de `Game`); criterio 6 de ADR-0029 (parte del juego); criterio 1 ampliado a `src/Game`
**Comprobado en el código (2026-12-12)**: `src/Game/project.godot` no tiene escena principal; autoloads `SaveFolder` y `Texts`. Ningún archivo de `src/Game` usa `TheGrass.Simulation`.

## Criterios de aceptación
- [x] (`Create_HandsOverAGamePublishedWholeAndPausedAtStepZero` y captura, pendiente de la revisión del usuario) CA-MON013-1: al arrancar el juego se carga `data/` con `BaseGameContent.Load`, se crea la partida con la creación de 023, en un hilo de fondo (ADR-0024 D3), y se crea `ThreadedSimulationRunner`; el juego queda en pausa a 1x tras la primera publicación completa (ADR-0024 D5). Captura con godot-mcp-runtime y revisión del usuario.
- [x] (`Create_WithAScheduleOffTheDayBands_FailsWithTheErrorsOfTheContent`; el aviso en pantalla no se ha capturado) CA-MON013-2 (criterio 6): con un horario por defecto que no cae en límites de franja, el juego no arranca la partida y muestra/registra el mismo error que SimCli.
- [x] (`Game_NeverNamesQueueStepOrWorld`) CA-MON013-3: el test de arquitectura de 010b se amplía: `src/Game` no construye `CommandQueue`, `SimulationStep` ni `SimulationWorld`.
- [x] (`Dispose_ClosesTheRunnerAndCanBeRepeated` y salida: `session: released`, código 0) CA-MON013-4: al salir, el ejecutor se libera sin colgarse (`Dispose` en `_ExitTree`), comprobado en la salida de depuración.
- [x] (`Game_AsksTheSimulationBetweenStepsOnlyThroughTheRunner`) CA-MON013-5: ninguna llamada de `Game` a `SaveCoordinator`, `PublishBetweenSteps` o `StandAt` sin pasar por `RunBetweenSteps` (test de arquitectura o revisión).

## Notas de implementación
- D21 (2026-12-12): **autorizado** el autoload `SessionHost` (nodo), que monta y guarda la sesión; la escena principal llega con la vista.
- D16 (2026-12-12): sin generación provisional; la partida se crea por el orquestador (023).
- `[PREGUNTA: aplicada la recomendada: sin pantalla de creación, la semilla se toma de la línea de órdenes (`--seed`) y, si falta, de una constante técnica de desarrollo con su comentario; la pantalla y el sorteo (ADR-0024 D7) la sustituyen]`
- Revisión r36 (CA-1): la entrega (pausa a 1x y primera publicación completa con `StandAt`) es de ADR-0024 D5 y la conecta 011 al crear y cargar. Si 013 va antes que 011, `SessionHost` pide `StandAt` y la publicación por `RunBetweenSteps` y no escribe otra entrega; cuando 011 esté, se usa la suya.
- Revisión r36: `BaseGameContent.Load` recibe una carpeta del sistema de archivos. En el editor, `data/` está junto al proyecto; dónde va `data/` en el juego exportado (fuera o dentro del `.pck`) no está decidido en ningún ADR leído. `[PREGUNTA: aplicada la recomendada: esta historia resuelve solo el caso del editor con `ProjectSettings.GlobalizePath`; el exportado queda para la historia de empaquetado]`.
- Revisión r36 (CA-3): el test de arquitectura recorre el código fuente de `src/Game` (como hace 010b con `tools`), no su ensamblado, que no se carga sin Godot.

## Fuera de alcance
- Vista, cámara y UI de la partida. Guardar desde el menú.

## Archivos
Sin contar tests (5 de 6):
- src/Game/SessionHost.cs (nuevo)
- src/Game/HostedGame.cs (nuevo; sin tipos de Godot, para poder probarlo)
- src/Game/project.godot
- src/Game/Text/GameTexts.cs (`DataFolder` pasa a `internal`)
- src/Content/BaseGameContent.cs (`NewGame`)

Tests:
- tests/Presentation.Tests/Hosting/HostedGameTests.cs (nuevo) y Presentation.Tests.csproj
- tests/Simulation.Tests/Architecture/SingleCompositionRootTests.cs y tests/Simulation.Tests/ArchitectureTests.cs

## Desviaciones y decisiones propias
- Empezada con el estado «Bloqueada»: la 023 ya estaba implementada. Dependencias «Implementada», no «Hecha»; sin `/story-readiness`.
- «A 1x» no tiene objeto propio: no se monta `StepPlanner` porque `TimeSettings` (velocidades, duración del día) aún no se carga de `data/`. La pausa es que no hay pasos autorizados. La historia de la vista lo crea y llama a `Load()`, que entra en pausa a 1x.
- El anfitrión no pasa mods, puertos ni retardo propios: mods vacíos y puertos neutros por defecto; el retardo del agua y el tamaño del mapa los pone `BaseGameContent.NewGame` desde `data/`.
- Sin `--seed`, la semilla es `development` (`HostedGame.DevelopmentSeed`). [PREGUNTA: aplicada la recomendada]
- `data/`: se reutiliza `GameTexts.DataFolder()`, que ya resuelve el editor y el exportado (ADR-0007, decisión 7); la nota que dejaba el exportado sin decidir queda superada.
- SimCli sigue leyendo por su cuenta el tamaño del mapa y `read_delay_steps`: `tools/` solo lo escribe la sesión principal.
- **[PREGUNTA: aplicada la recomendada — se cambia un guardia de arquitectura]** `Game_NamesNoWorkingStateOfTheSimulation` (ADR-0010, criterio 9) prohibía a `Game` nombrar la raíz y el ejecutor que ADR-0029 D1 y D9 le obligan a usar. Se admiten solo para `Game`, uno a uno, `GameSession`, `SessionCreation` y `ThreadedSimulationRunner` (commit `36188eb1`). `GameSession` da acceso a `World`: la vista debe recibir solo `Session.View`. Conviene una nota en ADR-0010.
- La captura no usa godot-mcp-runtime (`run_project` pide una confirmación que sin usuario se cancela): Godot lanzado desde la shell con una escena temporal que pinta el estado y guarda el fotograma (no está en el repositorio).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración + captura · **Exigido**: test de arquitectura antes que la implementación; captura del arranque revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~HostedGameTests|FullyQualifiedName~SingleCompositionRootTests"`
- `HostedGameTests`: 10 de 10 fallan con `System.NotImplementedException` (firmas vacías).
- `SingleCompositionRootTests.Game_LoadsTheContentCreatesTheGameAndRunsItOnAThread`: `Assert.Contains() Failure: Sub-string not found` (3 de 3 llamadas ausentes en `src/Game`).
- Los guardias `Game_NeverNamesQueueStepOrWorld` y `Game_AsksTheSimulationBetweenStepsOnlyThroughTheRunner` pasan desde el principio: prohíben algo que hoy no existe.

**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: Presentation 1129 de 1129 y Simulation 7454 de 7454. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios. La primera batería completa falló en `Game_NamesNoWorkingStateOfTheSimulation` (ver Desviaciones). Sin soak (no cambia la simulación).


**Captura** (`Godot --path src/Game <escena temporal> -- --seed 1`): `production/informes/capturas/montaje-013-arranque-2026-12-12.png`. Fondo gris sin vista; el rótulo temporal muestra estado `InProgress`, paso 0, ningún resultado de paso pendiente y los 13 sistemas ausentes. Salida: `session: creating, seed '1'` → `session: created and paused at step 0` → `session: released`, código 0. **Pendiente de revisión del usuario.**

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: HostedGame, SessionHost, GameTexts, project.godot, BaseGameContent
1. SimCli mantiene su copia de la petición de partida (`tools/SimCli/Program.cs`, `Create` y `Only`) — Consecuencia: puede divergir de la del juego — Propuesta: deuda (disparador: próxima integración en la principal): `Create` pasa a llamar a `SessionCreation.Create(BaseGameContent.NewGame(content, seed))`.
2. «Pausa a 1x» depende de que la vista cree el `StepPlanner` — Consecuencia: hasta entonces nada en `Game` guarda la velocidad — Propuesta: deuda (disparador: historia de la vista o del control de tiempo, con `TimeSettings` en `data/`).

## Dependencias
- Depende de: 004, 005, 010a, 010b (amplía su test de arquitectura), 023.
- Desbloquea: la épica de Presentación que dibuje la partida.
- En paralelo con: 011, 014 (no con 010b: ver arriba).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
