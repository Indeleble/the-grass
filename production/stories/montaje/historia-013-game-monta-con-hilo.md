# Historia 013: `Game` monta la partida con el ejecutor con hilo

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso (desbloqueada: montaje 023 ya está implementada)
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
- [ ] CA-MON013-1: al arrancar el juego se carga `data/` con `BaseGameContent.Load`, se crea la partida con la creación de 023, en un hilo de fondo (ADR-0024 D3), y se crea `ThreadedSimulationRunner`; el juego queda en pausa a 1x tras la primera publicación completa (ADR-0024 D5). Captura con godot-mcp-runtime y revisión del usuario.
- [ ] CA-MON013-2 (criterio 6): con un horario por defecto que no cae en límites de franja, el juego no arranca la partida y muestra/registra el mismo error que SimCli.
- [ ] CA-MON013-3: el test de arquitectura de 010b se amplía: `src/Game` no construye `CommandQueue`, `SimulationStep` ni `SimulationWorld`.
- [ ] CA-MON013-4: al salir, el ejecutor se libera sin colgarse (`Dispose` en `_ExitTree`), comprobado en la salida de depuración.
- [ ] CA-MON013-5: ninguna llamada de `Game` a `SaveCoordinator`, `PublishBetweenSteps` o `StandAt` sin pasar por `RunBetweenSteps` (test de arquitectura o revisión).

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
- src/Game/SessionHost.cs (nuevo)
- src/Game/project.godot
- tests/Simulation.Tests/Architecture/SingleCompositionRootTests.cs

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

## Dependencias
- Depende de: 004, 005, 010a, 010b (amplía su test de arquitectura), 023.
- Desbloquea: la épica de Presentación que dibuje la partida.
- En paralelo con: 011, 014 (no con 010b: ver arriba).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
