# Historia 007: Migración de esquema en memoria

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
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
- [ ] CA-RC007-1: GIVEN un archivo de prueba v1 y su equivalente v2 THEN, tras migrar, los dos dan el mismo árbol y el mismo hash del modelo.
- [ ] CA-RC007-2: GIVEN pasos 1→2 y 2→3 THEN se aplican en orden; el archivo en disco no cambia.
- [ ] CA-RC007-3: GIVEN una versión sin paso de migración o mayor que la conocida THEN error con archivo, versión leída y versión esperada.
- [ ] Determinismo: mismo árbol de entrada, mismo árbol de salida.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Árbol `JsonNode`; el paso lo registra el dueño del esquema.
- De la revisión de la 004 (TD-027): `JsoncDocument.LineOf` (`src/Content/JsoncReader.cs`) lanza `KeyNotFoundException` con los nodos que la migración añada o mueva; hay que tenerlo en cuenta antes de validar el árbol migrado.

## Fuera de alcance
- Migración de guardados (ADR-0012).

## Archivos
- src/Content/SchemaMigrations.cs
- tests/Simulation.Tests/Datos/SchemaMigrationTests.cs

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

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-002-hash-del-contenido.md; production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
