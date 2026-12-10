# Historia 014: Exportar e importar la cola: las órdenes siguen en cola tras cargar

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/cadena-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 12; caso 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15d
**Requisitos**: TR-tiempo-014, TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1; ADR-0003 D11
**Resumen del ADR**: todo sistema con estado exporta e importa lo suyo con `StateVersion`; la importación valida y rechaza lo corrupto.
**Versión del ADR**: ADR-0012 2026-12-02; ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState` con `StateVersion` y test exportar → importar; `ImportState` valida y rechaza.
- Prohibido: exportar o importar estado ajeno; cargar a medias.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C014-1: GIVEN una cola con órdenes en cola (O1, O2), comandos de sistema pendientes y contadores WHEN se exporta e importa en un mundo nuevo THEN el hash del sistema coincide y hay 2 órdenes retirables.
- [x] CA-C014-2 (CA-15d, con dobles): GIVEN la partida cargada y otra que no se guardó WHEN avanzan los mismos pasos THEN O1 y O2 se aplican en el paso k + 1 en ese orden y el estado y el hash de la cola coinciden.
- [x] CA-C014-3 (parseo): `StateVersion` desconocida, secuencia pendiente mayor que el contador de su emisor o claves desordenadas → `InvalidDataException`, sin cambiar el mundo de destino.
- [x] CA-C014-4 (TD-158, añadido 2026-12-07): GIVEN una partida guardada con comandos y contadores de un mod WHEN se carga con otro conjunto de mods THEN los emisores se reconocen por su ID de texto: un mod ausente da el error ya previsto y ningún comando pasa a otro mod por el cambio de índices.
- [x] Determinismo: exportar dos veces el mismo estado da los mismos bytes.

## Notas de implementación
- `ISavableState` lo define `production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md`; esta historia lo implementa, no lo redefine.
- El buzón sin sellar forma parte de lo guardado (las órdenes en cola).

## Fuera de alcance
- Archivo, bloques y compresión (guardado-y-carga). El contador «N órdenes en cola» en pantalla (Presentación).

## Archivos
- src/Simulation/Commands/CommandQueueState.cs
- src/Simulation/Commands/PlayerCommandInbox.cs
- src/Simulation/Commands/CommandQueueSaving.cs (añadido: la parte guardada de `CommandQueue`)
- src/Simulation/Commands/CommandQueue.cs (añadido: los canales leen un comando guardado)
- src/Simulation/Commands/CommandSink.cs (añadido: recupera su contador)
- tests/Simulation.Tests/Commands/CommandQueueSaveTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde, más /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, con `ExportState`, `CaptureForSave`, `ImportState` y `RebuildDerived` como esqueleto,
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CommandQueueSaveTests"`
→ `Con error: 25, Superado: 0, Total: 25`: `System.NotImplementedException` en `CommandQueueState.ExportState`.
**Verde final** (lo rellena /dev-story): 2026-12-10, `dotnet test TheGrass.sln` → 4.400 de Simulation y 605 de Presentation, 0 fallos; build sin avisos; `dotnet format --verify-no-changes` limpio.
**Criterios → tests** (`Commands/CommandQueueSaveTests`): C014-1 `Import_IntoANewWorld_*`, `Import_IntoAWorldThatWasUsed_*`, `RoundTrip_*` · C014-2 `ApplyPending_AfterLoading*`, `Emit_AfterLoading_*` · C014-3 `ImportState_Of*`, `ImportState_WithoutASavedSystem_*` · C014-4 `Import_WithAModMore_*`, `ImportState_WithoutASavedMod_*` · Determinismo `ExportState_Twice_*` y el arnés.
Un test del rojo estaba mal (el rechazo de datos cortados pasaba por el ayudante que añade una marca detrás) y se corrigió en su propio commit antes de la implementación. `ApplyPending_AfterLoadingTimedCommands_*` es cobertura añadida en la revisión: pasó a la primera.

## Desviaciones
- `/soak-test` aplazado: no existe SimCli (decisión del usuario).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-08b (la vigente).
- Dependencias comandos 013 y guardado 002 en estado `Implementada`, no `Hecha` (cadena autorizada por el usuario, 2026-12-10). Misma rama: `sesion/cadena-guardado`.
- Tres archivos más que los de la lista; son 5 de código, dentro de 6.
- Implementada y revisada por la misma sesión, sin subagentes (petición del usuario).

## Decisiones propias
- Lo exportado es lo del hash y, detrás, las órdenes en cola (número y comandos). `StateVersion` = 1.
- Decidido (2026-12-10): un mod o sistema guardado que esta partida no tiene hace fallar `ImportState` con `InvalidDataException` que lo nombra (envuelve el `KeyNotFoundException` de `EmitterTable`); el bloqueo con diálogo de la regla 20 es de guardado-y-carga 014.
- Decidido (2026-12-10): no se añade al buzón una forma de listar los tiques de las órdenes cargadas (API pública que ningún ADR fija): hoy la presentación no puede retirarlas tras cargar. La añade la historia de presentación de la cola.
- Decidido (2026-12-10): un comando pendiente de origen jugador es dato corrupto: entre pasos no puede haber ninguno.
- La copia de `CaptureForSave` son los bytes ya escritos: la cola tiene pocos comandos.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `CommandQueueSaving.cs`, `CommandQueueState.cs`, `CommandQueue.cs`, `PlayerCommandInbox.cs`, `CommandSink.cs`
Build, formato y tests OK; ADR-0003 D11 y ADR-0012 D1 conformes; simulación sin Godot y determinista; TDD en orden. Sin cambios obligatorios. Aplicado durante la revisión: comentario de `_sinks` y test de comandos con instante.
1. Tras cargar nadie puede saber los tiques de las órdenes en cola — Consecuencia: el jugador no puede retirarlas (tiempo, regla 8) — Propuesta: deuda (disparador: primera historia de presentación de la cola o de CA-43c).
2. `CommandQueue` suma unas 520 líneas en dos archivos (umbral 300); la lectura de lo guardado podría ser una clase aparte — Consecuencia: cuesta más cambiarla — Propuesta: deuda (disparador: siguiente historia que toque la cola).
3. Siguen sin códec `CreateFounder`, `Die`, `GiveBirth` y `SetWorkday`, y un códec cuyo constructor lance algo que no sea `ArgumentException` o `InvalidDataException` rompería la carga (sugerencias 1 y 4 de comandos 013) — Consecuencia: un mundo con la cola y esos manejadores no se puede hashear ni guardar — Propuesta: deuda (disparador: bucle-y-hash 011).
La sugerencia 2 de comandos 013 (contador duplicado) queda resuelta: al cargar se restauran los dos.

## Dependencias
- Depende de: production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no cambia nada visible)
- [ ] /revisar-codigo aprobado. (no ejecutado: autorrevisión sin contexto limpio, APPROVED WITH SUGGESTIONS)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: `/soak-test` NOT ASSESSED (no existe SimCli, aceptada); sin `/revisar-codigo` (autorrevisión); 3 archivos más que los de la lista (5 de código); el test de comandos con instante (`ApplyPending_AfterLoadingTimedCommands_*`) no tuvo rojo; un test del rojo estaba mal y se corrigió en su commit; un `refactor` entre el rojo y el `feat` · **Evidencias**: `Commands/CommandQueueSaveTests`; en el cierre, build sin avisos, `dotnet test TheGrass.sln` 4.623 + 605 sin fallos y formato limpio
**Revisión**: autorrevisión, APPROVED WITH SUGGESTIONS (en deuda: TD-314, TD-315 y TD-316) · **Captura revisada por**: N/A
**Verdict**: COMPLETE WITH NOTES (cierre autorizado por el usuario el 2026-12-10)

## Decisiones fuera del diseño
- La falta de un mod o sistema guardado lanza `InvalidDataException` con su nombre (`CommandQueue.ImportState`) · se queda, 2026-12-10
- Un pendiente de origen jugador es dato corrupto (`CommandQueueSaving.cs`) · se queda, 2026-12-10
- Los tiques de las órdenes cargadas se dejan para la historia de presentación de la cola (`PlayerCommandInbox`) · se queda, 2026-12-10
