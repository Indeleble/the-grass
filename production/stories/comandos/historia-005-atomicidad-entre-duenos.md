# Historia 005: Atomicidad: un comando, una operación, aunque toque dos dueños

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-comandos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), regla 46; criterios de ADR-0003 (D6)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15f (a1) — rechazo sin cambio de estado
**Requisitos**: TR-trazado-011 (parte: comando atómico)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D6
**Resumen del ADR**: el manejador valida todo sin mutar y solo entonces aplica; la operación que toca dos dueños es del dueño de la operación, que recibe por constructor la interfaz estrecha de escritura del otro con el par `Can…`/`Apply…`; un plano de zonas o acequias es un comando que se acepta o rechaza entero.
**Versión del ADR**: 2026-12-08 (notas posteriores revisadas: ninguna cambia D6)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se aplica entero o nada; las interfaces de escritura entre dueños se inyectan solo en manejadores.
- Prohibido: aplicar un comando desde dentro de otro.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C005-1: GIVEN un comando falso «plantar» cuyo manejador consume del libro de existencias de otro dueño falso WHEN falla la comprobación propia o la del libro THEN ninguno de los dos estados cambia; WHEN pasan las dos THEN cambian los dos en la misma aplicación.
- [x] CA-C005-2: GIVEN un comando de tamaño variable (`ImmutableArray` de elementos) con un elemento inválido THEN se rechaza entero y no se aplica ningún elemento.
- [x] CA-C005-3: GIVEN un efecto sobre otro dueño que no hace falta en el mismo instante WHEN el manejador lo pide THEN sale como un comando nuevo de origen sistema que se aplica en el paso siguiente.
- [x] CA-C005-4 (tipo de valor): un comando con `ImmutableArray` en `default` es un error de forma al emitir (`ArgumentException`); un array vacío lo decide cada tipo. (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- Las interfaces estrechas llevan un marcador común para que la historia 006 las reconozca. (confirmado por el usuario, 2026-12-05: marcador `IOwnerWriteAccess`)
- Recursos como dueño único de las cantidades y el comando de zona por tramos de fila se implementan en las épicas de recursos y de zonas; aquí solo el patrón, con dobles.

## Fuera de alcance
- Historia 006: test de arquitectura. Historia 007: lotes de planos de edificios.

## Archivos
- src/Simulation/Commands/IOwnerWriteAccess.cs
- src/Simulation/Commands/CommandTypeRegistry.cs (en lugar de `CommandQueue.cs`, que no ha cambiado)
- tests/Simulation.Tests/Commands/CommandAtomicityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CommandAtomicityTests"` → 4 con error, 10 superados.
- `Emit_WithAnUnsetArray_ThrowsAndLeavesNothingQueuedNorSpendsASequence`, `Emit_WithAnUnsetArrayAfterASetOne_Throws`, `Submit_WithAnUnsetArray_ThrowsAndQueuesNothing`: `Assert.Throws() Failure: No exception was thrown` (se esperaba `ArgumentException`).
- `Emit_WithAnUnsetArray_NeverHandsItToTheShapeCheckOfTheType`: se esperaba `ArgumentException`, llegó `NullReferenceException` desde la comprobación de forma del tipo.
- Los tests de CA-C005-1 a 3 (y el del array vacío) pasan desde el principio: la cola de las historias 003 y 004 ya permite el patrón; fijan el comportamiento con dobles. Solo CA-C005-4 pide código nuevo, además del marcador (que entra como firma con el test).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 3868 y Presentation 598 superados, 0 con error; `dotnet build` con 0 advertencias; `dotnet format --verify-no-changes` sin cambios. Commits: test `4bba50ef` → feat `3650c0c7`. Sin refactor.
- CA-C005-1: `Plant_WhenItsOwnCheckOrTheLedgersFails_ChangesNeitherState`, `Plant_WhenBothChecksPass_ChangesBothStatesInTheSameApplication`
- CA-C005-2: `PlantPlan_WithOneInvalidElement_IsRejectedWholeAndAppliesNone`, `PlantPlan_WithSeedForOnlyPartOfIt_IsRejectedWholeAndAppliesNone`
- CA-C005-3: `Plant_EffectNotNeededAtOnce_LeavesAsASystemCommandAndAppliesInTheNextStep`
- CA-C005-4: `Emit_WithAnUnsetArray…` (3), `Submit_WithAnUnsetArray_ThrowsAndQueuesNothing`, `Emit_WithAnEmptyArray_IsLeftToTheType`

## Desviaciones y decisiones propias
- Implementada en la rama de la cadena `sesion/cadena-comandos`, sin subagentes (decisión del usuario, 2026-12-08). `/story-readiness` no se ha ejecutado.
- Soak aplazado: no existe SimCli (decisión del usuario).
- CA-23h: (c2) y (d) no caben en esta historia. (c2) necesita el doble de avisos (épica de avisos); (d) necesita repetir la partida desde el registro (comandos 008, y el hash del estado).
- Decidido (2026-12-08): la comprobación del array sin inicializar va en la comprobación de forma del registro de tipos (`CommandTypeRegistry`, reclamado aparte), no en la cola: así corre antes que la comprobación propia del tipo y vale para toda emisión.
- Decidido (2026-12-08): solo se miran los campos `ImmutableArray<T>` directos del comando; lo anidado queda para la comprobación del tipo.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: IOwnerWriteAccess.cs, CommandTypeRegistry.cs, CommandAtomicityTests.cs
(Hecha por la misma sesión que implementó, sin revisor con contexto limpio.)
1. Un `ImmutableArray` dentro de un elemento, o un `ImmutableArray<T>?`, no se comprueba — Consecuencia: el primer comando con arrays anidados dejaría pasar uno sin inicializar y reventaría en el manejador, con la cola inservible — Propuesta: deuda (disparador: el primer comando con arrays anidados, zonas o acequias)
2. Ningún test mide que emitir un comando con array no asigne memoria (el comentario lo afirma sin medición) — Consecuencia: volver a leer el campo por reflexión pasaría desapercibido — Propuesta: deuda (disparador: la historia del primer comando real con array)
3. `IOwnerWriteAccess` todavía no lo comprueba nadie — Consecuencia: una interfaz de escritura podría inyectarse fuera de un manejador — Propuesta: descartar aquí, es la historia comandos 006

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historia 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (ninguno aplazado) · **Evidencias**: `CommandAtomicityTests`; tras traer `main` (ciclo-de-vida 029), build con 0 advertencias, format sin cambios y `dotnet test TheGrass.sln` en verde (Simulation 3911, Presentation 605; la rama incluye ya comandos 009, 008 y 015, sin cerrar)
**Desviaciones** (aceptadas por el usuario, 2026-12-08):
- Soak aplazado: no existe SimCli.
- Implementada dentro de una cadena en la misma rama, con historias posteriores (009, 008 y 015) implementadas sin cerrar esta.
- CA-C005-1 a 3 pasaron desde el principio y fijan el comportamiento con dobles; solo CA-C005-4 pedía código.
- Incidencia de proceso: la sesión de desarrollo lanzó por error un proceso `python` vacío que se quedó colgado; se paró y no tocó ningún archivo.
- CA-23h (c2) y (d) siguen sin historia dueña (TD-181).

**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión, sin contexto limpio); sugerencias 1 y 2 → TD-253 y TD-254; la 3 no es deuda: es la historia comandos 006, que comprobará `IOwnerWriteAccess` · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Marcador `IOwnerWriteAccess` para las interfaces de escritura entre dueños (`src/Simulation/Commands/IOwnerWriteAccess.cs`) · se queda, 2026-12-05
- La comprobación del array sin inicializar va en `CommandTypeRegistry`, antes que la comprobación propia del tipo (`src/Simulation/Commands/CommandTypeRegistry.cs`) · se queda, 2026-12-08
- Solo se miran los campos `ImmutableArray<T>` directos del comando (mismo archivo) · se queda, 2026-12-08
