# Historia 015: Órdenes del jugador, auditoría de comandos, guardado y mods

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-nucleo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 1, 14, 23, 25 y 27, caso 15
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-47, CA-60, CA-61 y CA-78
**Requisitos**: TR-nec-005, TR-nec-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado); ADR-0021 — ModApi y mods (estado: aprobado)
**Resumen del ADR**: el estado se guarda por `ISavableState` con los IDs de texto y se carga antes de aplicar datos nuevos; un mod añade datos y envía comandos, nunca escribe estado.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se guardan niveles, horas de agotamiento, plazas, servicio en curso, el horario, los umbrales y la jornada de la partida; los guardados mandan sobre los datos nuevos.
- Prohibido: órdenes del jugador de comer, beber, dormir, calentarse o fabricar recursos a mano.
- Límite: guardado O(colonos).

## Criterios de aceptación
- [x] CA-47 (reglas; la carga desde `data/` de un mod espera a la historia que cargue mods — `ANeedOfAModWithItsOwnResource_IsServedByTheSameRules`, `AFuelOfAMod_CoversWarmthWithItsPoints`): GIVEN un mod con una necesidad con nivel cuya fuente es un recurso suyo, un `alimento` adicional y un `combustible` de 12.000 puntos/unidad WHEN se cargan THEN el colono sirve la necesidad del mod con las mismas reglas y el combustible cubre el calor con sus puntos.
- [ ] CA-60 (sin verificar: no existe aún el dueño de las existencias que convierte la petición en comando): GIVEN un día completo con servicios de agua, comida y calor WHEN se audita THEN cada salida de recurso es un comando «consumido por una necesidad» con emisor `colonos/necesidades`, la ceniza entra como producida por un proceso que consume leña, y la suma de los cambios de existencias es igual a la de los comandos.
- [x] CA-61 (`TheOnlyOrderOfNeedsIsTheWorkdayOfABuilding`): GIVEN órdenes de jugador de mandar a un colono a comer, beber, dormir o calentarse, cambiar el horario por defecto, el de un colono o las plazas, o crear recursos a mano WHEN se envían THEN ninguna existe como orden de este sistema o todas se rechazan y el estado no cambia.
- [x] CA-78 (`ImportState_WithAScheduleThresholdsAndWorkdayChangedByAMod_TheSavedOnesRule`, `ImportState_WithAConfiguredWorkday_TheBuildingKeepsItsSchedule`): GIVEN una partida guardada con un horario, unos umbrales y una jornada WHEN se carga con un mod que cambió el horario o el número de colonos THEN mandan los valores guardados y los datos nuevos solo valen en partidas nuevas.
- [x] Round trip (`ImportState_OfASavedColony_GivesTheSameStateBytesAndHash`, `ImportState_ThenTheSameSteps_StaysEqualToTheGameThatNeverStopped`): guardar y cargar da el mismo hash del estado de necesidades.
- [x] Determinismo (`ExportState_OfTwoEqualGames_GivesTheSameBytes`): el guardado es canónico.
- [x] Rendimiento (`ExportState_GrowsLinearlyWithTheSettlers`): guardado O(colonos).

## Notas de implementación
- La necesidad de un mod se serializa con su ID de texto (TR-nec-006).
Todo valor nuevo va a `data/` (sin valores nuevos).

## Fuera de alcance
- Historia 016: soak de veinte años.

## Archivos
- src/Simulation/Settlers/Needs/NeedsSavableState.cs
- src/Simulation/Settlers/Needs/NeedsCommandAudit.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsSavableStateTests.cs

Con estado en el hash y sin guardar todavía (TD-318; añadidos el 2026-12-10):
- src/Simulation/Settlers/Needs/DeprivationDeath.cs
- src/Simulation/Settlers/Needs/ServiceDecision.cs
- src/Simulation/Settlers/Needs/ExhaustedRest.cs
- src/Simulation/Settlers/Needs/ShelterAssignment.cs
- src/Simulation/Settlers/Needs/SourceSelection.cs
- src/Simulation/Settlers/Needs/NeedLevels.cs
- src/Simulation/Settlers/Needs/WaterExtraction.cs
- src/Simulation/Settlers/Needs/NeedAlerts.cs

Son 10 archivos sin contar tests, por encima del límite de 6: antes de `/dev-story` hay que dividir la historia o pedir permiso al usuario.

**Cambiados (2026-12-11, con permiso del usuario para 10 en una sola historia):** los ocho anteriores, `NeedsSavableState.cs` y `SetWorkdayCommand.cs` (la jornada configurada vive en `DayScheduleBook` y no se guardaba). `NeedsCommandAudit.cs` no se ha creado: no hay nada que auditar hasta que exista el dueño de las existencias.

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] De las reglas de la partida solo se guardan umbrales, horario, jornada por defecto y su máximo; desgaste, puntos y duraciones siguen `data/`.
- [PREGUNTA: aplicada la recomendada] Una necesidad que un mod añade a una partida empezada nace en cada colono con el nivel inicial; una guardada que `data/` ya no tiene, o que cambia de tipo, hace fallar la carga.
- Los sistemas se construyen dentro de la sección (`StartNewGame` o `ImportState`): la composición del mundo debe cablearlos después.
- CA-60 queda sin verificar.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Settlers/Needs/` (10), `NeedsSavableStateTests.cs`
1. `NeedsSavableState.cs` junta la sección, las reglas guardadas y la lectura de filas (unas 330 líneas) — Consecuencia: cuesta más de leer — Propuesta: deuda (disparador: la siguiente historia que cambie el formato guardado de necesidades).
2. Un guardado con claves repetidas o una jornada imposible lanza `ArgumentException` en vez de `InvalidDataException` — Consecuencia: un fichero corrupto da un error menos claro al jugador — Propuesta: deuda (disparador: la historia que monte la carga completa de una partida).
3. CA-60 sin test — Consecuencia: nadie comprueba que lo consumido cuadra con las existencias — Propuesta: deuda (disparador: la historia que cree el dueño de las existencias).

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter NeedsSavableStateTests` → 15 tests, 13 con `System.NotImplementedException` y 2 en verde de caracterización (`TheOnlyOrderOfNeedsIsTheWorkdayOfABuilding`, CA-61, y `AFuelOfAMod_CoversWarmthWithItsPoints`, CA-47): el comportamiento ya existía.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Settlers.Needs"` → 389 pasan, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio. Soak aplazado (sin línea base).

## Dependencias
- Depende de: 001, 005, 006, 007; guardado-y-carga (épica)
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
