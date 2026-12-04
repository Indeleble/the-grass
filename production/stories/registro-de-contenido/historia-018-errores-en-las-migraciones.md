# Historia 018: Errores en las migraciones

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-contenido-018
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 (migración y errores)
**Requisitos**: TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: los archivos se migran en memoria y los errores salen con `archivo:línea [clave] motivo`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo de datos es un `ContentError` con su archivo.
- Prohibido: excepciones sin archivo por un archivo mal formado.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC018-1 (TD-072): GIVEN un paso de migración que lanza sobre un archivo mal formado THEN `TryMigrate` devuelve un `ContentError` con el archivo y la versión de partida, sin propagar la excepción. (Decisión del usuario, 2026-12-04: recomendada.)
- [ ] CA-RC018-2 (TD-074): `Register` rechaza un `fromVersion` menor que 1 o mayor o igual que la versión actual.
- [ ] TD-077: `Register` documenta que la relectura del árbol migrado no repite el control de número demasiado grande.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04.

## Fuera de alcance
- TD-073 (decir desde qué versión se migró en los demás errores): historia 011.

## Archivos
- src/Content/SchemaMigrations.cs
- tests/Simulation.Tests/Datos/SchemaMigrationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaMigrationTests" --logger "console;verbosity=minimal"`
- `Register_StepThatCouldNeverRun_IsRejected` (0, -1, 3, 4, `int.MinValue`, `int.MaxValue`): `Assert.Throws() Failure: No exception was thrown · Expected: typeof(System.ArgumentOutOfRangeException)`
- `TryMigrate_StepThatThrows_FailsNamingFileAndStartingVersion` (1, 2): `System.InvalidOperationException : boom`
- `TryMigrate_StepOverAMalformedFile_ReturnsAnErrorWithTheFile` (4 archivos) y `TryMigrate_StepThatWritesAValueWithoutJsonForm_ReturnsAnErrorWithTheFile`: la excepción sale de `TryMigrate`
- Resumen: `Con error: 13, Superado: 26, Total: 39`. `Register_StepBelowTheCurrentVersion_IsAccepted` (1, 2) ya pasaba: guarda la frontera aceptada.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-007-migracion-en-memoria.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
