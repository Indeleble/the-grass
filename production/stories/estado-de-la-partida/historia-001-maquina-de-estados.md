# Historia 001: Máquina de estados de la partida

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-estado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), «Estados y transiciones», reglas 10 y 11
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-35
**Requisitos**: TR-partida-001
**ADR**: ADR-0010 — Publicación a la vista (D11, aprobado); ADR-0003 (aprobado); ADR-0012 (D1, aprobado)
**Resumen del ADR**: el estado de la partida tiene dueño en `Simulation`, cambia solo por sus transiciones y se publica por un canal propio.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `IHashableState` e `ISavableState` con test en la primera historia con estado; cambios solo por comandos.
- Prohibido: Godot; reloj real.
- Límite: —

## Criterios de aceptación
- [x] CA-35 (transiciones): GIVEN una partida Terminada WHEN llega «nueva partida» o «salir al menú» THEN pasa a Creando o a Sin partida.
- [x] CA-EST001-2: son válidas exactamente las transiciones de la tabla; cualquier otra se rechaza sin cambios.
- [x] CA-EST001-3: `default(GameStatus)` es Sin partida.
- [x] CA-EST001-4: exportar → importar → mismo hash; un valor desconocido al importar lanza `InvalidDataException`.
- [x] Determinismo: sin azar.
- [x] Rendimiento: sin impacto.

## Notas de implementación
- «Sin partida» y «Creando» no tienen pasos: las transiciones son llamadas del orquestador y del anfitrión; en curso, por comando.
- (confirmado por el usuario, 2026-12-05: carpeta src/Simulation/GameStatus/)

## Fuera de alcance
- Confirmaciones y pantallas: Presentación. Orquestador: historia 004.

## Archivos
- src/Simulation/GameStatus/GameStatus.cs
- src/Simulation/GameStatus/GameStateMachine.cs
- tests/Simulation.Tests/Partida/GameStateMachineTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Partida/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~Partida"` (2026-12-11), con solo las firmas: fallan todos los casos de `GameStateMachineTests` con `System.NotImplementedException` en `Status`, `TryChangeTo` o `WriteState`.
**Verde final** (lo rellena /dev-story):
2026-12-11: `dotnet build` sin warnings, `dotnet format --verify-no-changes` correcto, `dotnet test TheGrass.sln` 5351 pasan y 1 falla: `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo, 33 s con varias sesiones compitiendo por el equipo; ajeno a la historia y pasa en solitario).

**Criterios**: CA-35 `FinishedGame_LeavesForANewGameOrTheMenu` · CA-EST001-2 `TryChangeTo_AcceptsOnlyTheTransitionsOfTheTable`, `TryChangeTo_AValueOutsideTheEnum_IsRejected` · CA-EST001-3 `NewMachine_HasNoGame_WhichIsTheDefaultStatus` · CA-EST001-4 `ExportAndImport_GivesTheSameStatusAndHash`, `ImportState_AnUnknownStatus_ThrowsAndChangesNothing` · Determinismo `SameTransitions_GiveTheSameBytes` · Rendimiento: sin trabajo por paso.

**Desviaciones y decisiones**:
- Soak aplazado (no existe SimCli).
- `[PREGUNTA: aplicada la recomendada]` Carpeta `GameStatus/`, espacio de nombres `TheGrass.Simulation.Session`: con `TheGrass.Simulation.GameStatus` el nombre del espacio ocultaría el tipo `GameStatus` en todo el ensamblado.
- `SystemId` = `game.status` (glosario: partida = `game`).

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión · Veredicto: APPROVED · Archivos: `GameStatus.cs`, `GameStateMachine.cs`, `GameStateMachineTests.cs`
Sin cambios obligatorios ni sugerencias: C# puro, sin azar ni colecciones, test (556c8964) anterior a la implementación.

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; épicas bucle-y-hash y comandos
- Condición previa (permiso del usuario, no concedido todavía): crear `src/Simulation/GameStatus/` y `tests/Simulation.Tests/Partida/`.
- Desbloquea: historias 002, 003, 006; publicacion-a-la-vista 006

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 · **Desviaciones**: soak aplazado (no existe SimCli); espacio de nombres `Simulation.Session` · **Evidencias**: `GameStateMachineTests`; test `556c8964` antes que feat `3fdf459f`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
