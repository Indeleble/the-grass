# Historia 009: Validación de cada capa, capa «Con error» y hash compuesto

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-009
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mod «Con error»
**Pruebas**: criterios de ADR-0007 (Decisión 5 y 10, pregunta 1, «Determinismo y mods»)
**Requisitos**: TR-datos-006, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada entrada de una capa se valida contra `$defs` antes de componer, con su archivo y línea; el resultado compuesto se revalida; datos base inválidos bloquean la partida y un mod inválido no se activa; el orden de carga entra en el hash.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: revalidar el resultado; errores con `archivo:línea [clave] motivo`.
- Prohibido: hash sobre el texto.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [x] CA-RC009-1: GIVEN una entrada de capa inválida THEN el error lleva el archivo y la línea de la capa, la capa queda «Con error» y no se aplica; las demás sí. (`TryBuild_LayerWithAnInvalidEntry_ReportsItsFileAndLine`, `…_AppliesNoneOfItAndAllTheOthers`, `TryBuild_LayerWithSeveralInvalidEntries_ReportsThemAll`, `TryBuild_InvalidPatch_ReportsItsLine`, `TryBuild_ValidPatch_IsApplied`, `TryBuild_NullOutsideAPatch_IsAnError`, `TryBuild_ChangeToAnUnknownTable_ReportsItsLine`, `TryBuild_LayerThatDependsOnARejectedOne_IsRejectedToo`, `TryBuild_LayerThatFailsInOneTable_IsNotAppliedToTheOthersEither`, `TryBuild_SchemaThatConstrainsTheHeader_StillTakesTheEntries`)
- [x] CA-RC009-2: GIVEN entradas válidas cuyo resultado compuesto no cumple el esquema THEN el error nombra el origen, sin línea. (`TryBuild_ValidPatchWithAnInvalidResult_NamesTheOriginWithoutALine`, `TryBuild_LayerThatOverflowsTheList_NamesTheOriginWithoutALine`, `TryBuild_LaterLayerOnABrokenEntry_BlamesOnlyTheOneThatBrokeIt`)
- [x] CA-RC009-3: GIVEN datos base inválidos THEN no se entrega `ContentSet`. (`TryBuild_InvalidBaseGame_GivesNoContent`)
- [x] CA-RC009-4: GIVEN las mismas capas en dos órdenes que dan distinto resultado, o el mismo resultado THEN el orden de carga entra en el hash compuesto y los dos hashes difieren. (`TryBuild_SameLayersInAnotherOrder_GivesAnotherHash`, `TryBuild_LayerWithErrors_StaysOutOfTheHash`, `Create_SameModelWithAnotherLoadOrder_GivesAnotherHash`)
- [x] Determinismo: mismo conjunto y orden, mismos errores y mismo hash. (`TryBuild_SameLayersTwice_GivesTheSameErrorsAndHash`)
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Cómo se enseña «Con error» al jugador es de la interfaz.
- Deuda asignada (triaje 2026-12-04): TD-092 (test de que los cambios de una misma capa se aplican en orden) y TD-093 (casos de RFC 7396: `null` dentro de una lista de un parche; `null` en `anadir` o `sustituir`), en `tests/Simulation.Tests/Datos/LayerComposerTests.cs`. Si con ello pasa de 6 archivos, la deuda sale a otra historia.

## Fuera de alcance
- Carpeta de mods y orden efectivo (ADR-0021 D4 y D5: historia 014, vertical slice).

## Archivos
- src/Content/LayerValidator.cs
- src/Content/ErrorMessages.cs
- src/Simulation/Content/ContentSet.cs
- tests/Simulation.Tests/Datos/LayerValidationTests.cs
- tests/Simulation.Tests/Datos/LayerComposerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Datos.Layer"`, con `LayerValidator.TryBuild` y `ContentSet.Create(tables, loadOrder)` solo como firmas. Fallan los 29 casos de `LayerValidationTests`; líneas que lo muestran:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.LayerValidator.TryBuild(...) in src\Content\LayerValidator.cs:line 34        (28)
   at TheGrass.Simulation.Content.ContentSet.Create(...) in src\Simulation\Content\ContentSet.cs:line 24   (1)
Con error! - Con error:    29, Superado:    29, Omitido:     0, Total:    58
```
Los 29 que pasan son `LayerComposerTests`, incluidos los 5 casos nuevos de TD-092 y TD-093: cubren comportamiento que ya existía (historia 008), así que no tienen fallo inicial.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1482 superados, 0 fallan. `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios. Sin refactor.
Tras la revisión: un test de cobertura (capa de dos tablas, sin fallo inicial porque el comportamiento ya estaba) y una corrección con su test antes (`TryBuild_SchemaThatConstrainsTheHeader_StillTakesTheEntries`: 2 fallan con `base.jsonc:2 [version_esquema] no cumple la regla «const» del esquema` y `valor menor que el mínimo`).

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Implementada y revisada por la propia sesión, sin subagentes (`.claude/rules/sesiones.md`, ahorro de tokens).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c: los cambios intermedios no tocan las reglas de `Content`. ADR-0007 sin cambio de versión.
- `ErrorMessages.cs` y `LayerComposerTests.cs` añadidos a «Archivos» (decisión del usuario y deuda TD-092/093). `LayerComposer.cs` figuraba y no ha hecho falta tocarlo. Cinco archivos entre código y tests.
- TD-092 y TD-093 cubiertas en `LayerComposerTests` (5 casos): pasan sin cambios de código.
- «Pruebas» citaba CA-35b de `tiempo/pruebas.md`, que trata del límite de `velocidades` y no de capas; al cierre se sustituyó por los criterios de ADR-0007 (decisión del usuario, 2026-12-05). La especificación no se toca.
- `/story-readiness` no consta ejecutado.

## Decisiones propias
- Entrada: `SourcedLayer` con `SourcedChange` (tabla, operación, archivo y puntero de la entrada); la primera capa es el juego base. Cómo escribe un mod sus operaciones en un archivo no se decide aquí (`LayerValidator.cs`).
- Cada tabla se describe con `LayeredTable`: nombre (el de la lista en su esquema), texto del esquema y función que construye la tabla tipada (`LayerValidator.cs`).
- Un `parchear` se valida como entrada parcial: los `null` fuera de listas no se validan y no se exigen las claves obligatorias, salvo el `id` y las de objetos dentro de listas (`LayerValidator.cs`).
- Las reglas de la lista entera (`minItems`, `maxItems`) solo se aplican al resultado compuesto; `required` de la raíz del archivo y lo que se exija a su cabecera no alcanzan a las capas.
- Las capas se aceptan de una en una: tras cada una se recompone y revalida, así el error es de la capa que rompe el resultado. Un estado que solo fuera válido con dos mods juntos se rechaza en el primero.
- Una capa entra entera, en todas sus tablas, o no entra. Si falla la validación por entrada, no se intenta componerla.
- Con el juego base inválido no se examinan los mods: solo se devuelve su error.
- Hash compuesto: SHA-256 de (hash del modelo, número y nombres de las capas aceptadas, base incluida). `ContentSet.Create(tables)` sigue dando el hash del modelo (`ContentSet.cs`).
- Un cambio a una tabla que no existe es error de la capa, con archivo y línea (`ErrorMessages.cs`).

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-002-hash-del-contenido.md; production/stories/registro-de-contenido/historia-004-validacion-por-esquema.md; production/stories/registro-de-contenido/historia-008-capas-anadir-sustituir-parchear.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: no existe SimCli; desviación aceptada.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS)

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 5 de 5 (aplazados: rendimiento, a la historia 011) · **Desviaciones**: soak no ejecutado (no existe SimCli), cierre aceptándolo; línea «Pruebas» sustituida; `ErrorMessages.cs` y `LayerComposerTests.cs` añadidos a «Archivos» · **Evidencias**: `LayerValidationTests`, `LayerComposerTests`; tras `git merge main`, build sin warnings, 1563 tests en verde y `dotnet format --verify-no-changes` sin cambios; test (`f6d12de`) antes que implementación (`b91a651`); sin soak
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, ejecutado en la sesión de desarrollo, sin cambios obligatorios. Sugerencias: dos a deuda (TD-106, TD-107), tres a las notas de la historia 011; descartadas la clave de error `recursos.0.id` en una entrada sin `id` y el tamaño de `LayerValidator.cs` · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las ocho de «Decisiones propias» · se quedan todas, 2026-12-05 (decisión del usuario: las recomendadas)
