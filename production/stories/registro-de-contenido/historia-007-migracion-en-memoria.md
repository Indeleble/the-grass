# Historia 007: Migración de esquema en memoria

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-contenido-007
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), compatibilidad con datos
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 (Decisión 4, «Criterios de validación»: v1→v2)
**Requisitos**: TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: pasos de `version_esquema` n a n+1 sobre el árbol, antes de validar; los archivos no se reescriben.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: migrar en memoria, sin reescribir archivos; validar al arrancar con todos los errores de un archivo en una pasada, `archivo:línea [clave] motivo`; `Content` es el único que lee `data/`.
- Prohibido: reescribir archivos; lógica o expresiones en `data/`; hash sobre el texto de los archivos.
- Límite: ver historia 011.

## Criterios de aceptación
- [x] CA-RC007-1: GIVEN un archivo de prueba v1 y su equivalente v2 THEN, tras migrar, los dos dan el mismo árbol y el mismo hash del modelo. — `TryMigrate_Version1File_GivesTheSameTreeAsItsVersion2Equivalent`, `..._GivesTheSameModelHashAsItsVersion2Equivalent`
- [x] CA-RC007-2: GIVEN pasos 1→2 y 2→3 THEN se aplican en orden; el archivo en disco no cambia. — `TryMigrate_TwoSteps_AppliesThoseTheFileLacksInVersionOrder`, `TryMigrate_EachStep_SeesTheVersionLeftByThePreviousOne`, `TryMigrate_StepsThatChangeTheTree_LeaveTheDocumentReadFromTheFileUntouched` (la migración recibe el documento ya leído, sin ruta ni flujo: no puede escribir)
- [x] CA-RC007-3: GIVEN una versión sin paso de migración o mayor que la conocida THEN error con archivo, versión leída y versión esperada. — `TryMigrate_VersionThatCannotReachTheCurrentOne_FailsNamingFileAndBothVersions`, `TryMigrate_GapAfterTheFirstStep_FailsWithoutApplyingAny`
- [x] Determinismo: mismo árbol de entrada, mismo árbol de salida. — `TryMigrate_SameInputTwice_GivesTheSameTree`
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Árbol `JsonNode`; el paso lo registra el dueño del esquema.
- De la revisión de la 004 (TD-027): `JsoncDocument.LineOf` (`src/Content/JsoncReader.cs`) lanza `KeyNotFoundException` con los nodos que la migración añada o mueva; hay que tenerlo en cuenta antes de validar el árbol migrado.

## Fuera de alcance
- Migración de guardados (ADR-0012).

## Archivos
- src/Content/SchemaMigrations.cs (nuevo)
- src/Content/JsoncReader.cs (`JsoncDocument.Rewrite`: copia cambiada que conserva las líneas)
- src/Content/SchemaValidator.cs (lectura de `version_esquema` compartida)
- src/Content/ErrorMessages.cs (dos motivos de versión)
- tests/Simulation.Tests/Datos/SchemaMigrationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaMigrationTests" --logger "console;verbosity=minimal"` (con `SchemaMigrations` solo en firmas)

```
TryMigrate_Version1File_GivesTheSameModelHashAsItsVersion2Equivalent [FAIL]
TryMigrate_TwoSteps_AppliesThoseTheFileLacksInVersionOrder(fileVersion: 1, expected: "1>2 2>3") [FAIL]
TryMigrate_VersionThatCannotReachTheCurrentOne_FailsNamingFileAndBothVersions(fileVersion: 4, ...) [FAIL]
Validate_MigratedTreeWithAddedAndMovedNodes_ReportsEveryErrorWithALine [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Content.SchemaMigrations..ctor(Int32 currentVersion) in src\Content\SchemaMigrations.cs:line 10
Con error:    22, Superado:     0, Omitido:     0, Total:    22
```
**Verde final** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 1221 pasan, 0 fallan. `dotnet build` con 0 advertencias; `dotnet format TheGrass.sln --verify-no-changes` sin cambios.

**Corregido en /revisar-codigo:** un número escrito por un paso no tenía texto y `QuantityConverter` lo rechazaba. Fallo inicial de `TryMigrate_NumbersWrittenByAStep_ConvertToExactAmounts`: `recursos.jsonc:1 [masa_kg] debe ser un número`. El árbol migrado se vuelve a leer desde su texto.

**TD-027** (resuelta aquí): el árbol migrado lleva un índice de líneas reconstruido, así que `LineOf` tiene línea para todos sus nodos. Un nodo movido conserva la suya; uno nuevo toma la de lo que había con su nombre en el mismo objeto o, si no, la del nodo que lo contiene. Tests: `Validate_MigratedTreeWithAddedAndMovedNodes_ReportsEveryErrorWithALine`, `LineOf_NodesOfAMigratedTree_FollowTheNodeOrItsHolder`, `LineOf_ValueRewrittenUnderTheSameName_KeepsItsLine`.

**Desviaciones**
- /soak-test aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada. La historia no cambia `Simulation`.
- /story-readiness: sin constancia de ejecución.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c, con las reglas de la capa Content (opción a). La del ADR coincide.
- Sin subagentes: implementó la propia sesión con los pasos de la skill (`.claude/rules/sesiones.md`, ahorro de tokens). El test de la línea de un valor reescrito entró en un segundo commit `test`, antes de la implementación.

**Decisiones propias** `[decisión del usuario, 2026-12-04: confirmada la recomendada: se quedan todas]`
- Un `SchemaMigrations` por esquema, con la versión actual; el dueño registra cada paso como `Action<JsonObject>` (`SchemaMigrations.cs`).
- La cabecera `version_esquema` la sube la migración tras cada paso, no el paso.
- La cadena de pasos se comprueba entera antes de ejecutar ninguno.
- Un archivo sin versión entera legible (o cuya raíz no es un objeto) pasa sin migrar: lo reporta la validación por esquema.
- Motivos: ««version_esquema» N es posterior a la conocida: se espera la M» y «no hay migración desde «version_esquema» N: se espera la M» (`ErrorMessages.cs`).
- Reglas de líneas del árbol migrado (ver TD-027, `JsoncReader.cs`); en las listas la posición no cuenta.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-002-hash-del-contenido.md; production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 5 (aplazado: rendimiento, a la historia 011) · **Desviaciones**: /soak-test aplazado hasta que exista SimCli (aceptada por el usuario); sin constancia de /story-readiness; avisos de la revisión anotados como TD-072 a TD-077; TD-027 cerrada · **Evidencias**: `tests/Simulation.Tests/Datos/SchemaMigrationTests.cs`; build con 0 advertencias, 1273 de 1273 tests y formato sin cambios tras traer `main`; sin soak ni captura (nada visible)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (el fallo que impedía aprobar, corregido en 839ecec y 0d2569e) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Un `SchemaMigrations` por esquema, con la versión actual; el dueño registra cada paso como `Action<JsonObject>` (`SchemaMigrations.cs`) · se queda, 2026-12-04
- La cabecera `version_esquema` la sube la migración tras cada paso, no el paso (`SchemaMigrations.cs`) · se queda, 2026-12-04
- La cadena de pasos se comprueba entera antes de ejecutar ninguno (`SchemaMigrations.cs`) · se queda, 2026-12-04
- Un archivo sin versión entera legible, o cuya raíz no es un objeto, pasa sin migrar y lo reporta la validación (`SchemaMigrations.cs`) · se queda, 2026-12-04
- Textos de los dos motivos de versión (`ErrorMessages.cs`) · se queda, 2026-12-04
- Reglas de líneas del árbol migrado; en las listas la posición no cuenta (`JsoncReader.cs`) · se queda, 2026-12-04
