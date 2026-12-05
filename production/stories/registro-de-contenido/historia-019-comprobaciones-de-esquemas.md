# Historia 019: Huecos en las comprobaciones de esquemas

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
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
- [ ] CA-RC019-1 (TD-040): GIVEN un campo con `x-flujo: true` y `x-clase: mundo` THEN se señala como error (ADR-0007: los flujos van en unidades naturales).
- [ ] CA-RC019-2 (TD-054): un nombre de flujo como `caudal_m3_h` o `velocidad_m_s` no se acepta como duración.
- [ ] CA-RC019-3 (TD-037): un número declarado solo en `dependentSchemas`, `contains`, `unevaluatedProperties` o `propertyNames` se comprueba.
- [ ] CA-RC019-4 (TD-036): `x-cita` en algo que no sea `string` se rechaza.
- [ ] CA-RC019-5 (TD-039): una expresión no válida en `patternProperties` da un `ContentError`, sin excepción.
- [ ] CA-RC019-6 (TD-035): una rama que refina un campo ya clasificado sin repetir `x-clase` no se señala como falta.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04.
- Permiso del usuario (2026-12-05): la historia puede tocar hasta 8 archivos entre código y tests, incluido `src/Content/ErrorMessages.cs`. TD-035 y TD-054 se quedan.
- En `ErrorMessages.cs` solo se añaden textos nuevos, sin reordenar: la rama de registro-de-contenido 009 también añade textos.

## Fuera de alcance
- TD-055 (agua y listas de cantidades): espera a los primeros esquemas con cantidades.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/SchemaTree.cs
- src/Content/ParameterOwnership.cs
- src/Content/QuantityConverter.cs
- src/Content/ErrorMessages.cs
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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 005 y 006 de esta épica
- Desbloquea: production/stories/bucle-y-hash/historia-004-datos-de-tiempo-del-mundo.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
