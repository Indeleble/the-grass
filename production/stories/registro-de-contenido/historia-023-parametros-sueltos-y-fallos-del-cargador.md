# Historia 023: Archivos de parámetros sueltos y fallos que quedan en el cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-023
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: todo `data/` se valida al arrancar y se convierte a estructuras tipadas, con todos los errores juntos.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo.
- Prohibido: ignorar un archivo en silencio.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC023-1: un archivo de parámetros sueltos (claves en la raíz, sin lista) se lee, se migra, se valida y se entrega tipado, y entra en el hash. — `Load_ParameterFile_GivesItsTypedValues`, `Load_ParameterFileOfAnEarlierSchemaVersion_IsMigrated`, `Load_ParameterOutOfItsSchema_IsAnErrorAlongWithThoseOfTheTables`, `Load_ParameterFile_EntersTheCompoundHash`, `Load_ChangedParameter_GivesAnotherHash` y los casos `LoadWithMods_*`
- [x] CA-RC023-2: un `.jsonc` de la carpeta que ningún cargador reclama da un error que lo nombra. — `Load_UnclaimedJsoncFiles_AreErrorsThatNameThemAlongWithTheOthers`, `Load_HiddenUnclaimedJsoncFile_IsAnError`
- [x] CA-RC023-3: un esquema con un `$ref` que no se puede resolver da un `ContentError` con el archivo del esquema, sin excepción. — `Load_SchemaWithAReferenceThatLeadsNowhere_IsAnErrorOfItsFile`, `Load_ReferenceThatNoDataReaches_IsAnErrorToo`, `Load_BrokenReferenceAndUnreadableData_ReportsBoth`, `Load_BrokenReferenceInAConditionalKeyword_IsAnErrorOfItsFile`, `Load_ReferenceUnderASubschemaWithItsOwnId_IsAnErrorOfItsFile`, `Load_ReferenceInASchemaWithAnId_IsFollowed`

## Notas de implementación
- Origen: revisión y cierre de la 011 (2026-12-05).

## Fuera de alcance
- Capas de mods (historia 021). Crear archivos en `data/`.

## Archivos
- src/Content/ContentLoader.cs
- src/Content/ParameterBinding.cs
- src/Content/SchemaValidator.cs
- src/Content/ErrorMessages.cs
- src/Content/ValidationPipeline.cs
- tests/Simulation.Tests/Datos/ParameterLoadingTests.cs
- tests/Simulation.Tests/Datos/MigratedFileErrorTests.cs (7.º archivo, permitido por el usuario el 2026-12-05)

## Bloqueo
- Resuelto (2026-12-05). `MigratedFileErrorTests.Load_ErrorInAMigratedFileOfTwoTables_SaysTheVersionItWasMigratedFrom` dejaba sin reclamar el `recursos/herramientas.jsonc` de su constructor, que ahora es un error (CA-RC023-2). Con permiso del usuario, el test lo borra antes de cargar (`cb9106f`); sus comprobaciones no cambian.

## Desviaciones
- `ValidationPipeline.cs` no estaba en la lista: sin tocarlo, un archivo sin lista falla por «falta la lista de entradas». `ContentLoaderTests.cs` no se ha tocado: los tests nuevos van todos en `ParameterLoadingTests.cs`.
- Soak: no aplica (no cambia `Simulation`); además está aplazado hasta que exista SimCli (decisión del usuario).
- Sin subagentes: implementada por la propia sesión (ahorro de tokens).
- El commit `8c9c906` corrige un test propio que esperaba mal el orden de los errores de esquema (van por nombre).
- `/story-readiness` no consta ejecutado.
- 7 archivos de código y tests en vez de 6: el 7.º, permitido por el usuario (2026-12-05).
- La historia cita el manifiesto 2026-12-04c y el vigente es 2026-12-05; sus cambios (ADR-0002 y ADR-0006) no tocan `Content`.

## Decisiones propias
- Los parámetros sueltos se declaran con `ParameterBinding.Of` y se entregan como una tabla de una sola entrada cuyo ID de texto es su nombre; entran en el hash como cualquier tabla (`ParameterBinding.cs`).
- Las capas de mods no cambian archivos de parámetros: un cambio dirigido a uno deja el mod «Con error» («la tabla «x» no existe»); los validadores cruzados que los leen juzgan a cada mod con los del juego base (`ContentLoader.cs`, `ParameterBinding.cs`). (El usuario lo deja para más adelante, 2026-12-05: hoy no pueden; pregunta abierta en la historia 014)
- Ningún `x-ref` puede nombrar un archivo de parámetros; los suyos sí se comprueban (`ValidationPipeline.cs`). (confirmado por el usuario, 2026-12-05)
- «La carpeta que ningún cargador reclama» es toda la carpeta de contenido, con subcarpetas, archivos ocultos y la extensión en cualquier caja; los errores van al final, por ruta (`ContentLoader.cs`). Los datos de presentación (012) tendrán que enlazarse en el mismo cargador o ir en otra carpeta. (Usuario, 2026-12-05: sigue siendo error, pero se ignorarán los archivos ocultos y los que empiezan por punto: cambio pendiente)
- Un `$ref` solo vale como `#` + puntero a un objeto del mismo archivo, la regla que ya aplica `SchemaConventions`; se comprueba aunque ningún dato llegue a él, también dentro de `if` y `not` (`SchemaValidator.cs`). (El usuario ha decidido permitir `$ref` entre archivos, 2026-12-05: historia nueva)
- Los fallos de un esquema se dicen también cuando su archivo de datos no se puede leer (`ValidationPipeline.cs`).
- Bajo un subesquema con `$id` propio (el `$id` de la raíz no cuenta) no se admite ningún `$ref`, tampoco los que la librería sabría resolver desde ese `$id`, como `#` (`SchemaValidator.cs`). (confirmado por el usuario, 2026-12-05)
- Las marcas de esta sección quedan resueltas por el usuario (2026-12-05); la historia se cerró con lo aplicado.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ParameterLoadingTests"` (23 casos, con solo las firmas):

```
Load_ParameterFile_EntersTheCompoundHash [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
Load_SchemaWithAReferenceThatLeadsNowhere_IsAnErrorOfItsFile(reference: "#/$defs/ausente") [FAIL]
  Expected: typeof(TheGrass.Content.ContentLoadException)
  Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 23, Superado: 0, Omitido: 0, Total: 23
```
`$ref` bajo un `$id` propio (test en `9c232cd`, antes del arreglo `d5c95cd`):

```
Load_ReferenceUnderASubschemaWithItsOwnId_IsAnErrorOfItsFile [FAIL] (2 casos)
  Expected: typeof(TheGrass.Content.ContentLoadException)
  Actual:   typeof(Json.Schema.RefResolutionException)
  Could not resolve 'https://example.invalid/extra#/$defs/paso'
Con error! - Con error: 2, Superado: 1, Omitido: 0, Total: 3
```

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 2392 pasan (55 de presentación y 2337 de simulación), 0 fallan. `dotnet build --no-incremental` sin warnings y `dotnet format --verify-no-changes` correcto.

**Revisión de código** (2026-12-05, en la sesión de desarrollo): primera pasada CHANGES REQUIRED, solo por el test en rojo; detalles triviales arreglados en `7af523a` y `2d264f3`. Segunda pasada, sobre el diff posterior: APPROVED WITH SUGGESTIONS (hecha por la propia sesión, sin subagentes).

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: production/stories/bucle-y-hash/historia-004-datos-de-tiempo-del-mundo.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS)

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: las de «Desviaciones», ninguna bloqueante (COMPLETE WITH NOTES) · **Evidencias**: 2392 tests en verde; soak N/A; capturas N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias» · aplicadas; las que estaban marcadas, resueltas por el usuario (2026-12-05), según se anota en cada una
