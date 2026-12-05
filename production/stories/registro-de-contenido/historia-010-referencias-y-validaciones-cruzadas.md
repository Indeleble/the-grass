# Historia 010: Referencias entre tablas y validaciones cruzadas en orden

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-010
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (puestos contra atributos practicables)
**Pruebas**: criterios de ADR-0007 (Decisión 6, «Criterios de validación»)
**Requisitos**: TR-datos-003
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: tres pasos (esquema, referencias, cruzadas); cada validador cruzado declara las tablas que lee y corren en orden topológico.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar al arrancar en tres pasos, cruzadas en orden topológico.
- Prohibido: resolver por el orden de registro.
- Límite: ver historia 011.

## Criterios de aceptación
- [x] CA-RC010-1: GIVEN una referencia a un ID que no existe en la tabla destino THEN error con archivo, línea, clave e ID. (`Validate_ReferenceToAnAbsentId_NamesFileLineKeyAndId`, `…_ReferencesToExistingIds_GivesNoErrors`, `…_ReferenceThatAlmostMatches_IsAnError`, `…_BrokenReferencesInListsAndNestedObjects_AreAllReported`, `…_ReferenceInTheNamesOfAMap_IsChecked`, `…_ReferenceWithinTheSameTable_IsChecked`, `…_ReferenceWithAlternativeTargets_AcceptsAnIdOfAnyOfThem`)
- [x] CA-RC010-2: GIVEN validadores registrados en cualquier orden THEN corren en el mismo orden topológico, con desempate ordinal por su ID. (`Validate_ValidatorsRegisteredInAnyOrder_RunInTheSameTopologicalOrder`, `…_ValidatorFreedByAnother_TakesItsPlaceAmongThoseReady`, `…_ErrorsOfSeveralValidators_FollowTheRunningOrder`)
- [x] CA-RC010-3: GIVEN un ciclo entre validadores, o uno que declara una tabla inexistente THEN falla al arrancar nombrándolos. (`Validate_CycleOfValidators_FailsNamingOnlyThoseInIt`, `…_ValidatorAfterItself_IsACycle`, `…_ValidatorThatReadsAnUnknownTable_FailsNamingBoth`, `…_ValidatorAfterAnUnknownOne_FailsNamingBoth`, `…_RepeatedValidatorId_FailsNamingIt`, `…_MalformedReferenceMark_IsAnErrorOfTheSchema`)
- [x] CA-RC010-4: GIVEN errores de esquema en un archivo THEN no corren las referencias ni las cruzadas que leen esa tabla, y las demás sí. (`Validate_TableWithSchemaErrors_StopsWhatReadsItAndNothingElse`, `…_SchemaErrorsInTheTableThatRefers_LeaveItsReferencesUnchecked`, `…_TableWithABrokenReference_StopsTheCrossChecksThatReadIt`, `…_SchemaThatCannotBeRead_IsAnErrorOfItsTableOnly`)
- [x] Determinismo: mismo orden y mismos errores en cada ejecución. (`Validate_SameInputInAnotherOrder_GivesTheSameErrorsInTheSameOrder`)
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Un validador es código del sistema dueño; aquí solo el mecanismo, probado con validadores de prueba.
- CA-RC010-4: [decisión del usuario, 2026-12-03: confirmada la recomendada: saltar lo que depende de una tabla con errores; ADR-0007 no lo dice]

## Fuera de alcance
- Las validaciones de cada sistema (TR-nec-004, TR-atrib-004).

## Archivos
- src/Content/ICrossValidator.cs
- src/Content/ReferenceValidator.cs
- src/Content/ValidationPipeline.cs
- src/Content/ValidatorOrder.cs
- src/Content/ErrorMessages.cs
- src/Content/SchemaTree.cs
- src/Content/ParameterOwnership.cs
- tests/Simulation.Tests/Datos/ValidationPipelineTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Datos.ValidationPipelineTests"`, con `ValidationPipeline.Validate` solo como firma. Fallan los 31 casos; líneas que lo muestran:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.ValidationPipeline.Validate(...) in src\Content\ValidationPipeline.cs:line 24
Assert.Throws() Failure ... Expected: typeof(System.InvalidOperationException)  Actual: typeof(System.NotImplementedException)
Con error! - Con error:    31, Superado:     0, Omitido:     0, Total:    31
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1679 superados, 0 fallan. `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios.
En el commit `feat` se corrigió una expectativa del propio test (la clave de un error de esquema es `recetas.insumo`, como en `SchemaConventions`, no `insumo`).
Tras la revisión: `Validate_ReferenceInTheNamesOfAMap_IsChecked` (2 casos) falló antes de su arreglo con `Expected: ["5 recetas.pan.coste.trigo"]  Actual: []`.

## Desviaciones
- Ocho archivos entre código y tests, más de 6: permitido por el usuario (2026-12-05). Se añaden `ErrorMessages.cs` (textos), `SchemaTree.cs` y `ParameterOwnership.cs` (el recorrido de datos junto a su esquema y la comprobación de campo de texto, compartidos en refactors aparte) y `ValidatorOrder.cs` (refactor tras la revisión).
- Soak: no cambia `Simulation`; además está aplazado hasta que exista SimCli (decisión del usuario).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c: los cambios intermedios no tocan las reglas de `Content`. ADR-0007 sin cambio de versión.
- «Pruebas» citaba CA-35b de `tiempo/pruebas.md`, que trata del límite de `velocidades`; sustituida por los criterios de ADR-0007, como en las historias 008 y 009.
- Implementada y revisada por la propia sesión, sin subagentes (ahorro de tokens). `/story-readiness` no consta ejecutado.

## Decisiones propias
- Cómo se declara una referencia: marca `x-ref: "<tabla>"` en un campo de tipo `string` del esquema (también en `propertyNames`). [decisión del usuario, 2026-12-05: confirmada la recomendada: marca en el esquema, como x-cita; ADR-0007 no lo dice]
- El destino de una referencia son los `id` de la lista que el archivo de datos tiene bajo el nombre de su tabla (`ReferenceValidator.cs`).
- Varias marcas sobre un mismo valor (`anyOf`): basta que el ID exista en una de las tablas; si alguna de ellas tiene errores de esquema, no se comprueba.
- Una marca mal escrita, en un campo que no es texto o a una tabla inexistente es un error de esquema de su tabla, no una excepción.
- El orden entre validadores sale de `RunsAfter` (IDs); `Reads` limita lo que cada uno recibe. Un ID repetido o un `RunsAfter` inexistente también fallan al arrancar (como en ADR-0002 D4).
- Una tabla con una referencia rota tampoco se entrega a las cruzadas; sí sigue sirviendo de destino de otras referencias. [decisión del usuario, 2026-12-05: confirmada la recomendada: saltar lo que depende de una tabla con errores]
- Un validador que va detrás de otro saltado corre igualmente si sus tablas están sanas.
- Orden de los errores: esquema, referencias (los dos por nombre de tabla) y cruzadas en su orden de ejecución.
- Entrada: un `TableSource` por tabla (archivo de datos, nombre y texto de su esquema). El mecanismo trabaja sobre archivos, no sobre capas compuestas: unirlo a `LayerValidator` queda para la historia 011.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-004-validacion-por-esquema.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica: no cambia la simulación.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 5 de 5 de esta historia (el de rendimiento es de la 011) · **Desviaciones**: 8 archivos de código y tests, permitido por el usuario (2026-12-05) · **Evidencias**: build sin warnings, 1679 tests en verde, `dotnet format --verify-no-changes` sin cambios, test `e7a9e73` antes que `feat` `c8c0335` (y `3a3213b` antes que `fix` `631cb2e`); soak N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (en la sesión de desarrollo) · **Captura revisada por**: N/A
**Sugerencias de la revisión**: TD-109 (nueva) y TD-108 (ampliada); descartadas por el usuario la referencia opcional con `type: ["string","null"]` rechazada y `ValidationPipelineTests.cs` de más de 300 líneas.

## Decisiones fuera del diseño
- Todas las de «Decisiones propias» (`src/Content/ReferenceValidator.cs`, `ValidationPipeline.cs`, `ValidatorOrder.cs`), incluidas la marca `x-ref` y no entregar a las cruzadas una tabla con una referencia rota · se quedan, 2026-12-05
