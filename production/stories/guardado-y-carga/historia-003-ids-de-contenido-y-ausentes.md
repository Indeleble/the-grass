# Historia 003: Listas de IDs de texto, alias y política de ID ausente

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25; `partida/opciones-y-mods` (aprobada), regla 20
**Pruebas**: criterios de ADR-0012 (validación 10)
**Requisitos**: TR-guardado-003
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D1, D11; ADR-0007 (aprobado); ADR-0006 (D8, aprobado)
**Resumen del ADR**: el contenido se guarda como posición ordinal en una lista de IDs de texto; al cargar, cada ID existe, tiene alias de migración o la carga se rechaza con la lista de ausentes.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ID ausente: alias o rechazo con la lista; contenido como ordinal sobre lista de IDs.
- Prohibido: sustituir un ID ausente; guardar enteros de carga.
- Límite: la resolución es una vez al cargar.

## Criterios de aceptación
- [x] CA-GUA003-1: GIVEN una lista guardada y un registro con los mismos IDs en otro orden de carga THEN `ResolveContentIds` devuelve los enteros de esta ejecución. — `Resolve_GivesTheLoadIntegersOfThisRun` (sobre `ContentIdResolver.Resolve`; el `ILoadContext` que lo llama es de la historia 004)
- [x] CA-GUA003-2: GIVEN un ID renombrado con alias THEN se resuelve al nuevo; un ciclo de alias falla al arrancar con `InvalidOperationException` (confirmado por el usuario, 2026-12-05). — `Resolve_FollowsAnAliasToTheNewId`, `Resolve_FollowsAChainOfAliases`, `Aliases_RejectACycle`
- [x] CA-GUA003-3: GIVEN varios IDs ausentes en varias tablas THEN la carga se rechaza antes de entrar con todos ellos y el sistema que usa cada uno (resultado de rechazo, no excepción suelta). — `Missing_NamesEveryAbsentIdAndTheSystemThatUsesIt` (la lista `Missing`; rechazar la carga con ella es de la historia 005)
- [x] CA-GUA003-4: GIVEN un ID nuevo que el guardado no conoce THEN no es un problema. — `Resolve_IgnoresContentTheSaveDoesNotKnow`
- [x] CA-GUA003-5: una posición ordinal fuera de la lista o un ID repetido en la lista guardada son corrupción: `InvalidDataException`. — `Resolve_RejectsACorruptList`, `LoadIdAt_RejectsAPositionOutsideTheList`
- [x] Determinismo: la lista se escribe en orden ordinal. — `Write_PutsTheIdsOnceEachInOrdinalOrder`
- [x] Rendimiento: sin impacto por paso. — solo se ejecuta al cargar

## Notas de implementación
- Un lector común aplica la política: ningún sistema la reimplementa. La tabla de alias es dato (migración de ADR-0007); aquí con datos de prueba.

## Fuera de alcance
- Diálogo de mods y regla 20: historia 014.

## Archivos
- src/Simulation/Saving/ContentIdList.cs
- src/Simulation/Saving/ContentIdResolver.cs
- src/Simulation/Saving/ContentAliasTable.cs
- tests/Simulation.Tests/Guardado/ContentIdResolutionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ContentIdResolutionTests"` → `Con error: 19, Superado: 0, Total: 19`. Motivo: `System.NotImplementedException` en las firmas de `ContentAliasTable`, `ContentIdList` y `ContentIdResolver` (los `Assert.Throws` esperaban `InvalidOperationException` / `InvalidDataException`).
**Verde final** (lo rellena /dev-story):
Build sin warnings, `dotnet format --verify-no-changes` OK, `dotnet test TheGrass.sln`: Presentation 627/627; Simulation 5343/5344. El fallo es `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo, ajeno; máquina cargada con las sesiones en paralelo), que pasa ejecutado solo. Soak aplazado (no existe SimCli). Sin refactor.

## Decisiones propias
1. [PREGUNTA: aplicada la recomendada] Una lista guardada desordenada, y no solo con IDs repetidos, es corrupta (ningún guardado la escribe).
2. [PREGUNTA: aplicada la recomendada] Un alias repetido para el mismo ID antiguo, o a sí mismo, falla al arrancar como un ciclo. Los alias encadenan, y un ID que existe gana a su alias.
3. [PREGUNTA: aplicada la recomendada] Una tabla que esta ejecución no tiene hace ausentes todos sus IDs (rechazo, no excepción).
4. Un ID ausente recibe `ContentRefColumn.None` y se anota en `Missing`, para poder reunirlos todos antes de rechazar.

## Revisión de código
Fecha: 2026-12-11 (autorrevisión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ContentAliasTable.cs`, `ContentIdList.cs`, `ContentIdResolver.cs`, `ContentIdResolutionTests.cs`
1. Un `ImportState` que exija referencia puede lanzar `InvalidDataException` al recibir `None` de un ID ausente, antes de reunirlos todos — Consecuencia: el jugador vería «dañado» en vez de la lista de ausentes — Propuesta: deuda (disparador: historia 005, que debe mirar `Missing` también cuando la importación lanza).
2. `ContentRefColumn.Write` (Entities) escribe la lista por su cuenta en lugar de usar `ContentIdList.Write` (fuera de lo reclamado) — Consecuencia: si cambia un formato y no el otro, la carga rechaza guardados válidos — Propuesta: deuda (disparador: próximo cambio en `ContentRefColumn`).

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md; production/stories/registro-de-contenido/historia-007-migracion-en-memoria.md
- Desbloquea: historias 004 y 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 7 de 7 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `ContentIdResolutionTests`; test `978b5270` antes que feat `f4935c0b`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-370, TD-371

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
