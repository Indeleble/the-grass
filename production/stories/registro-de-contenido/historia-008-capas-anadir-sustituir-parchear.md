# Historia 008: Capas de datos: `anadir`, `sustituir` y `parchear`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-008
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: criterios de ADR-0007 (Decisión 5, pregunta 2)
**Requisitos**: TR-datos-006
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: juego base y después cada capa en orden; `anadir`, `sustituir` (entera) y `parchear` (RFC 7396, las listas se sustituyen enteras); gana el último y cada entrada guarda su origen.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: capas con las tres operaciones; cada entrada guarda su origen.
- Prohibido: resolver por el orden de un contenedor; lógica en `data/`.
- Límite: 500 ms por mod (a confirmar; se mide en la historia 011).

## Criterios de aceptación
- [x] CA-RC008-1: GIVEN base y una capa que añade `x`, sustituye `y` y parchea `z` THEN el resultado es el esperado y `x`, `y`, `z` tienen como origen la capa. (`TryCompose_LayerThatAddsReplacesAndPatches_GivesTheComposedEntries`, `…_GivesEachEntryTheLastLayerThatTouchedIt`)
- [x] CA-RC008-2: GIVEN un parche con una lista y con un valor `null` THEN la lista se sustituye entera y `null` elimina la clave (RFC 7396). (`TryCompose_PatchWithAList_ReplacesTheWholeList`, `TryCompose_PatchWithNull_RemovesTheKeyIfItIsThere`, `TryCompose_PatchWithAnObject_MergesItKeyByKey`, `TryCompose_Replace_KeepsNothingOfTheOldEntry`)
- [x] CA-RC008-3: GIVEN `anadir` de un ID existente, o `sustituir` o `parchear` de un ID ausente THEN error con el ID y la capa. (`TryCompose_OperationThatDoesNotFitTheId_FailsNamingTheIdAndTheLayer`, `TryCompose_SeveralBadChanges_ReportsThemAllInOrderAndGivesNoEntries`, `TryCompose_ChangeWithoutATextId_FailsNamingTheLayer`)
- [x] CA-RC008-4: GIVEN dos capas que parchean la misma clave THEN gana la última del orden recibido. (`TryCompose_TwoLayersPatchingTheSameKey_TheLastOneReceivedWins`)
- [x] Determinismo: mismas capas en el mismo orden, mismo resultado. (`TryCompose_SameLayersTwice_GivesTheSameResult`, `TryCompose_EntriesDeclaredOutOfOrder_GivesThemInOrdinalOrderOfId`)
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Las capas entran en memoria como parámetro: sin carpeta de mods ni orden efectivo (ADR-0021 D5, historia 014, vertical slice). Se prueban sin mods reales (ADR-0021 D12: es lo que entra en el MVP).
- CA-RC008-3: [decisión del usuario, 2026-12-03: confirmada la recomendada: esas tres combinaciones son error; ADR-0007 no las describe]
- `anadir_a` y `quitar_de` no entran en el MVP (ADR-0021 D12): historia 016.

## Fuera de alcance
- Historia 009: revalidación y hash compuesto.

## Archivos
- src/Content/ContentLayer.cs
- src/Content/LayerComposer.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/LayerComposerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~LayerComposerTests"`, con `LayerComposer.TryCompose` solo como firma. Los 24 tests de `LayerComposerTests` fallan; líneas que lo muestran:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.LayerComposer.TryCompose(...) in src\Content\LayerComposer.cs:line 14
Con error! - Con error:    24, Superado:     0, Omitido:     0, Total:    24
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1297 superados, 0 fallan. `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios. Sin refactor.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04): desviación aceptada.
- Implementada por la propia sesión, sin `godot-csharp-specialist` (`.claude/rules/sesiones.md`, ahorro de tokens).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c: los cambios intermedios (ADR-0001, ADR-0004, ADR-0020) no tocan las reglas de `Content`. ADR-0007 sin cambio de versión.
- «Pruebas» citaba CA-01 de `tiempo/pruebas.md`, que trata de la duración del día y no de capas; al cierre se sustituyó por los criterios de ADR-0007 (decisión del usuario, 2026-12-04). La especificación no se toca.
- `src/Content/ErrorMessages.cs` no figuraba en «Archivos» al crear la historia; se añadió, dentro del límite: aceptado (usuario, 2026-12-04).
- `/story-readiness` no consta ejecutado.

## Decisiones propias
- `LayerComposer` compone una tabla por llamada; el juego base es la primera capa de la lista (`ContentLayer.cs`, `LayerComposer.cs`).
- El destino de cada cambio es el `id` de su propia entrada, así un parche no puede renombrarla; sin `id` de texto no vacío es un error con clave `$`.
- Error de composición: `File` = origen de la capa, `Line` = null, `Key` = ID; el motivo nombra la operación y la capa (`ErrorMessages.cs`).
- Se recogen todos los cambios que no encajan; con alguno, no se devuelve ninguna entrada.
- Los cambios de una misma capa se aplican en orden, así que una capa puede parchear lo que ella misma acaba de añadir.
- El origen de una entrada es la última capa que la tocó.
- Las entradas salen en orden ordinal de ID y las capas recibidas no se modifican.
- El formato del ID (`a-z`, `0-9`, `_`) no se comprueba aquí: ya lo hacen el esquema y `ContentTable`.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md; production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md
- Desbloquea: historias 009 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (aplazados: rendimiento, a la historia 011) · **Desviaciones**: soak aplazado hasta que exista SimCli; línea «Pruebas» sustituida; `ErrorMessages.cs` añadido a «Archivos» · **Evidencias**: `LayerComposerTests`; tras `git merge main`, build sin warnings, 1356 tests en verde y `dotnet format --verify-no-changes` sin cambios; test (`9e006ac`) antes que implementación (`048d475`); sin soak
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (avisos: TD-091 a TD-095) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las ocho de «Decisiones propias» · se quedan, 2026-12-04 (usuario, recomendada)
