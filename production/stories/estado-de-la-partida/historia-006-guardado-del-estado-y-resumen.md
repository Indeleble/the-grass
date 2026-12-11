# Historia 006: Resumen del final como dato y su guardado

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1-estado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), reglas 12 y 13; caso 12
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-30 (parte de estado)
**Requisitos**: TR-guardado-005, TR-partida-004
**ADR**: ADR-0012 — Guardado y carga (D1, D4, aprobado); ADR-0010 (D11, aprobado)
**Resumen del ADR**: el estado Terminada y su resumen se exportan como los demás; el resumen es un objeto inmutable construido una vez.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: exportar → importar → mismo hash.
- Prohibido: recalcular el resumen al cargar.
- Límite: —

## Criterios de aceptación
- [x] CA-30 (estado): GIVEN una partida Terminada exportada WHEN se importa THEN es Terminada con el mismo resumen.
- [x] CA-EST006-2: el resumen contiene semilla, tamaño, fecha de extinción, días vividos, máxima población, nacidos, fallecidos y último colono con su edad; sin puntuación.
- [x] CA-EST006-3: cuentas negativas, nombre vacío o resumen en un estado no Terminada al importar lanzan `InvalidDataException`; `default` del resumen no es válido (confirmado por el usuario, 2026-12-05).
- [x] Determinismo: entra en el hash.
- [x] Rendimiento: sin impacto.

## Notas de implementación
- Los datos llegan de un productor falso: los reales son de ciclo de vida (historia 008). La marca en la cabecera es de guardado-y-carga 013.

## Fuera de alcance
- Panel de final.

## Archivos
- src/Simulation/GameStatus/GameSummary.cs
- src/Simulation/GameStatus/GameStateMachine.cs
- tests/Simulation.Tests/Partida/FinishedGameStateTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Partida/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Partida"` (2026-12-11), con solo las firmas: 37 fallan y 16 pasan (los de la 001 que no tocan Terminada). Fallan `FinishedGameStateTests` y los casos de Terminada de la 001 con `System.NotImplementedException` en `Summary`/`TryFinish` o con la aserción del criterio.
**Verde final** (lo rellena /dev-story):
2026-12-11: `dotnet build` sin warnings, `dotnet format --verify-no-changes` correcto, tests de `Partida/` 53 de 53. Suite completa al cerrar la cadena: 627 de `Presentation.Tests` y 5377 de `Simulation.Tests` pasan; falla 1, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (39 s con el equipo cargado por varias sesiones; ajeno, pasa en solitario).

**Criterios**: CA-30 `ExportAndImport_GivesAFinishedGameWithTheSameSummary` · CA-EST006-2 `Summary_HasNoScoreAndOnlyTheAgreedFacts` · CA-EST006-3 `Summary_RejectsNegativeCountsAndEmptyNames`, `ImportState_ACorruptSummary_ThrowsAndChangesNothing`, `ImportState_ASummaryOutsideAFinishedGame_Throws`, `ImportState_AFinishedGameWithoutSummary_Throws`, `NoSummaryUntilTheGameIsFinished` · Determinismo `Summary_EntersTheHash`.

**Desviaciones y decisiones**:
- Soak aplazado (no existe SimCli).
- `[PREGUNTA: aplicada la recomendada]` A Terminada solo se llega con su resumen (`TryFinish`); `TryChangeTo(Finished)` devuelve falso. Así no existe una Terminada sin resumen, tampoco al cargar. Obligó a ajustar el ayudante de `GameStateMachineTests` (001), en el commit de tests.
- El nombre del último colono es texto ya resuelto, no la posición en las listas de `data/` (`NameRef`): lo pide el criterio «nombre vacío». La historia 008 tendrá que resolverlo.
- `StateVersion` sigue en 1: todavía no existe ningún guardado escrito con el formato de la 001.
- La fecha se guarda completa (`WorldDate`: año, estación, día y segundo del día).

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión · Veredicto: APPROVED · Archivos: `GameSummary.cs`, `GameStateMachine.cs`, `FinishedGameStateTests.cs`
Sin cambios obligatorios ni sugerencias: C# puro, resumen inmutable validado al construirlo y al cargar, carga atómica, test (4b1a0121) anterior a la implementación. `GameSummary.Write` y `Read` repiten el orden de campos, como en el resto de estados guardados.

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md
- Desbloquea: historias 007 y 008; guardado-y-carga 013

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `FinishedGameStateTests`; test `4b1a0121` antes que feat `3f226e88`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
