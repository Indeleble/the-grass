# Historia 019: Huecos en las comprobaciones de esquemas

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-019
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 (unidades, `_mundo` y dueño)
**Requisitos**: TR-datos-001, TR-datos-004, TR-datos-005
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: unidad en el nombre del campo, flujos en unidades naturales, un solo dueño por parámetro, comprobado sobre los esquemas.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo.
- Prohibido: que un campo escape a las comprobaciones en silencio.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC019-1 (TD-040): GIVEN un campo con `x-flujo: true` y `x-clase: mundo` THEN se señala como error (ADR-0007: los flujos van en unidades naturales). — `Check_FlowOfWorldClass_IsReported`, `Check_NaturalFlowOrWorldAmount_Passes`
- [x] CA-RC019-2 (TD-054): un nombre de flujo como `caudal_m3_h` o `velocidad_m_s` no se acepta como duración. — `TryDuration_FieldNamedAsAFlow_Throws`, `TryDuration_FieldNamedAsATime_Converts`
- [x] CA-RC019-3 (TD-037): un número declarado solo en `dependentSchemas`, `contains`, `unevaluatedProperties` o `propertyNames` se comprueba. — `Check_NumericFieldWithoutClass_IsReported`, `Check_NestedNumericField_IsNamedByItsPath`
- [x] CA-RC019-4 (TD-036): `x-cita` en algo que no sea `string` se rechaza. — `Check_CitationMarkOnSomethingThatIsNotText_IsRejected`, `Check_CitationMarkOnText_Passes`
- [x] CA-RC019-5 (TD-039): una expresión no válida en `patternProperties` da un `ContentError`, sin excepción. — `Check_InvalidPatternInPatternProperties_GivesAnErrorInsteadOfThrowing`, `Check_InvalidPatternInADefinition_IsReported`, `Validate_InvalidPatternInPatternProperties_GivesAnErrorOfTheSchemaInsteadOfThrowing`, `Validate_InvalidExpressionElsewhereInTheSchema_GivesAnErrorOfTheSchemaInsteadOfThrowing`, `Validate_InvalidPatternOfAnUnnamedSchema_NamesItAsTheFileRefersToIt`
- [x] CA-RC019-6 (TD-035): una rama que refina un campo ya clasificado sin repetir `x-clase` no se señala como falta. — `Check_BranchRefiningAClassifiedField_Passes`, `Check_FieldClassifiedByAPartThatAlwaysApplies_Passes`, `Check_BranchFieldNotClassifiedAround_IsReported`, `Check_BranchRefiningWithAnotherClass_IsReported`

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04.
- Permiso del usuario (2026-12-05): la historia puede tocar hasta 8 archivos entre código y tests, incluido `src/Content/ErrorMessages.cs`. TD-035 y TD-054 se quedan.
- En `ErrorMessages.cs` solo se añaden textos nuevos, sin reordenar: la rama de registro-de-contenido 009 también añade textos.
- Permiso del usuario (2026-12-05): se añaden `src/Content/SchemaValidator.cs` y su test para arreglar dos sugerencias de la revisión.

## Fuera de alcance
- TD-055 (agua y listas de cantidades): espera a los primeros esquemas con cantidades.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/SchemaTree.cs
- src/Content/ParameterOwnership.cs
- src/Content/QuantityConverter.cs
- src/Content/ErrorMessages.cs
- src/Content/SchemaValidator.cs
- tests/Simulation.Tests/Datos/SchemaValidatorTests.cs
- tests/Simulation.Tests/Datos/SchemaConventionsTests.cs
- tests/Simulation.Tests/Datos/ParameterOwnershipTests.cs
- tests/Simulation.Tests/Datos/QuantityConverterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaConventionsTests|FullyQualifiedName~ParameterOwnershipTests|FullyQualifiedName~QuantityConverterTests"`
```
CA-RC019-1  Check_FlowOfWorldClass_IsReported [FAIL] (6 casos)
CA-RC019-2  TryDuration_FieldNamedAsAFlow_Throws(field: "velocidad_m_s") [FAIL]  Assert.Throws() Failure: No exception was thrown (7 casos)
            TryVolume_FieldNamedAsAQuotient_Throws [FAIL]
CA-RC019-3  Check_NumericFieldWithoutClass_IsReported / Check_NestedNumericField_IsNamedByItsPath [FAIL]  Actual: [] (8 casos)
CA-RC019-4  Check_CitationMarkOnSomethingThatIsNotText_IsRejected [FAIL]  Actual: [] (8 casos)
CA-RC019-5  Check_InvalidPatternInPatternProperties_GivesAnErrorInsteadOfThrowing [FAIL]
            System.Text.RegularExpressions.RegexParseException : Invalid pattern '(' at offset 1. Not enough )'s.
            Check_InvalidPatternInADefinition_IsReported [FAIL]  Actual: []
CA-RC019-6  Check_BranchRefiningAClassifiedField_Passes / Check_FieldClassifiedByAPartThatAlwaysApplies_Passes /
            Check_BranchRefiningWithAnotherClass_IsReported [FAIL]
Con error! - Con error: 44, Superado: 111, Total: 155
```
**Fallo inicial de los arreglos tras la revisión** (test `500cbbd` antes de `5a3cd5c`):
```
Validate_InvalidPattern… / Validate_InvalidExpressionElsewhere… [FAIL] (6 casos)
            System.Text.RegularExpressions.RegexParseException : Invalid pattern '(' at offset 1. Not enough )'s.
TryDuration_FieldNamedAsAFlow_Throws: calor_desgaste_por_grado_h, tasa_acarreo_t_h, tasa_acarreo_t_h_mundo,
            produccion_ud_h, consumo_ud_s [FAIL]  Assert.Throws() Failure: No exception was thrown
Con error! - Con error: 11, Superado: 100, Total: 111 (SchemaValidatorTests y QuantityConverterTests)
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1646 pasan, 0 fallan (con `main` fusionado) · `dotnet build` sin warnings · `dotnet format --verify-no-changes` correcto.
Revisión (`revisar-codigo`): APPROVED WITH SUGGESTIONS; corregidos en ella `unevaluatedItems` y las marcas `x-cita`/`x-flujo` no booleanas (test `7b642f5` antes de `f137dd0`). Las dos sugerencias restantes que se pidieron arreglar, en `5a3cd5c` (diff nuevo repasado por la propia sesión con los criterios de la skill: sin cambios obligatorios).

## Desviaciones
- Implementada por la propia sesión, sin subagente (ahorro de tokens). `/story-readiness` no consta ejecutado.
- Soak: no aplica (no cambia `Simulation`).
- `Check_FlowOfWorldClass_IsReported` se relajó en el commit `86667eb`: con la marca y la clase en dos partes que se aplican siempre, hay un error en cada sitio.
- 10 archivos de código y tests, con permiso del usuario (8, más `SchemaValidator.cs` y su test).
- `LayerValidator` (fuera de las rutas) no pasa a `SchemaValidator` el archivo del esquema: en una tabla con capas, el error de expresión no válida nombra la tabla.
- Una tasa cuyo nombre no lleva el numerador (p. ej. `desgaste_h`, en puntos/h) no se distingue por el nombre de una duración. El usuario ha decidido una marca obligatoria en el esquema para tasa o duración (2026-12-05): historia nueva.

## Decisiones propias
- Un nombre es un cociente, y no se lee como cantidad, si justo antes de la unidad hay otro símbolo: `m, m2, m3, mm, cm, km, l, g, kg, j, kj, w, kw`. Vale para todas las magnitudes (`densidad_kg_m3` tampoco es un volumen). Sigue siendo `ArgumentException`.
- Una rama hereda `x-clase` y `x-flujo` solo de lo que se aplica siempre a su alrededor (lo propio del esquema que la contiene, `$ref` y `allOf`); lo que clasifica una condición no cubre a otra.
- `dependentSchemas` cuenta como rama; `contains`, `unevaluatedItems`, `unevaluatedProperties` y `propertyNames`, como contenido del campo.
- `x-cita` exige `"type": "string"` (no `["string","null"]` ni `anyOf` con `null`: la marca va en la alternativa de texto).
- La expresión no válida y la marca `x-cita` mal puesta las señala `ParameterOwnership`; `x-flujo` no booleano, `SchemaConventions`.
- (confirmado por el usuario, 2026-12-05) `SchemaValidator` recibe el nombre del esquema como parámetro opcional; sin él, el error nombra el `$schema` del archivo de datos.
- (confirmado por el usuario, 2026-12-05) Con una expresión que no compila no se valida el archivo: solo se devuelven los errores del esquema. Fuera de lo que recorre `SchemaTree` (`if`, `not`, `pattern`), un error con clave `$`, sin línea.
- (confirmado por el usuario, 2026-12-05) Se añaden `ud` y `grado` a los símbolos de cociente; `t` solo ante `_h` (`t_s` sigue siendo una duración).

## Dependencias
- Depende de: historias 005 y 006 de esta épica
- Desbloquea: production/stories/bucle-y-hash/historia-004-datos-de-tiempo-del-mundo.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: las de arriba; sin `/story-readiness` (aceptado por el usuario) · **Evidencias**: 1646 tests, build sin warnings y formato correcto; soak N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES
**Deuda**: resueltas TD-035, TD-036, TD-037, TD-039, TD-040 y TD-054; nueva TD-108.

## Decisiones fuera del diseño
- Cocientes, herencia en ramas, palabras clave nuevas y `x-cita` solo con `"type": "string"` (Decisiones propias) · se quedan, 2026-12-05
- `Check_FlowOfWorldClass_IsReported` admite un error en cada sitio · se queda, 2026-12-05; el error doble con la marca y la clase en dos partes, descartado
- Las tres de «Decisiones propias» con la recomendada aplicada · (confirmado por el usuario, 2026-12-05)
