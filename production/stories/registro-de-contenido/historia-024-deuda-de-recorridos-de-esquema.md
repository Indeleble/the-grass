# Historia 024: Deuda de los recorridos de esquema

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-deuda
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 (referencias, dueño y unidades)
**Requisitos**: TR-datos-003, TR-datos-005
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: unidades, dueño de cada parámetro y referencias se comprueban sobre los esquemas.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ninguna marca se queda sin verificar en silencio.
- Prohibido: rechazar datos válidos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-108: `x-ref` y `x-cita` se verifican también en `contains`, `unevaluatedItems`, `unevaluatedProperties` y `propertyNames`; y un número sin `x-clase` dentro de un bloque fuera de `$defs` se señala. — `Check_CitationInsideAListOrAMap_IsVerified`, `Check_TextThatNoCitationMarkReaches_Passes`, `Validate_ReferenceInsideAListOrAMap_IsChecked`, `Validate_ReferenceInTheNamesOfAMap_IsChecked`, `Check_NumberInABlockOutsideDefs_IsReported`, `Check_RecursiveBlockOutsideDefs_IsWalkedOnce`
- [x] TD-109: una marca `x-ref` o `x-cita` dentro de una rama alternativa o condicional solo se aplica si la rama vale para el dato. — `Check_CitationMarkOfABranchThatTheValueDoesNotNeed_IsNotApplied`, `Check_CitationMarkOfABranchThatTheValueNeeds_IsApplied`, `Validate_ReferenceOfAnAlternative_IsNotAskedOfAValueOfAnother`, `Validate_ReferenceOfADiscriminatedBranch_FollowsTheBranchThatHolds`, `Check_BranchThatRefersWithinItsFile_IsJudged`, `Check_BranchThatOnlyRefersToItself_DoesNotHang`

## Notas de implementación
- Origen: revisiones de la 019 y la 010; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- `LayerValidator` (historia 025).

## Archivos
- src/Content/SchemaTree.cs
- src/Content/DataDescription.cs (nuevo)
- src/Content/ValueReading.cs (nuevo)
- src/Content/BranchJudge.cs (nuevo)
- src/Content/ParameterOwnership.cs
- src/Content/ReferenceValidator.cs
- tests/Simulation.Tests/Datos/ParameterOwnershipTests.cs
- tests/Simulation.Tests/Datos/SchemaConventionsTests.cs
- tests/Simulation.Tests/Datos/ValidationPipelineTests.cs

Son 9 entre código y tests: pasar de 6 tiene permiso retroactivo del usuario (2026-12-05); al encargarse el desarrollo no lo había dado (error de la sesión principal). `SchemaConventions.cs` no ha cambiado: los bloques sueltos se resuelven en `SchemaTree.Written()`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Datos"` → 22 fallan, 501 pasan. Compila; todos fallan en la aserción del criterio:
- TD-108: `Check_CitationInsideAListOrAMap_IsVerified`, `Validate_ReferenceInsideAListOrAMap_IsChecked`, `Check_NumberInABlockOutsideDefs_IsReported`, `Check_RecursiveBlockOutsideDefs_IsWalkedOnce` → `Expected: [".. la clave citada «x.y» no existe"] / Actual: []`.
- TD-109: `Validate_ReferenceOfAnAlternative_IsNotAskedOfAValueOfAnother("ninguno")` → `Expected: 0 / Actual: 1`; `Validate_ReferenceOfADiscriminatedBranch_FollowsTheBranchThatHolds` y `Check_CitationMarkOfABranchThatTheValueDoesNotNeed_IsNotApplied`, igual.
- Los casos de frontera que hoy ya pasan (lo que ninguna marca alcanza, la marca que la rama sí exige) quedan como guardas.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 2105 + 55 pasan, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` sin cambios.
- Los tests `Check_BranchThatRefersWithinItsFile_IsJudged` y `Check_BranchThatOnlyRefersToItself_DoesNotHang` entraron con la implementación (guardas de `BranchJudge`).
- Revisión (subesquemas booleanos): test antes (`c3b3384`, 4 fallan: se rechazaba un texto válido y se perdía la marca de `prefixItems.1`), arreglo después (`80060ba`).

## Desviaciones y decisiones
- La dependencia con la 020 se dio por cumplida sin estar cerrada: permiso retroactivo del usuario (2026-12-05); al encargarse el desarrollo no lo había dado (error de la sesión principal). Rama: la de la sesión. Soak: no aplica. SimCli y captura: no aplican.
- (Confirmada por el usuario, 2026-12-05) En `anyOf`/`oneOf`, una rama que vale para el dato, lo describe y no lleva ninguna marca (`x-ref` ni `x-cita`) lo acepta tal cual: las marcas de las otras ramas del grupo no se exigen. Sin esto, el ejemplo de TD-109 (`{x-ref}` o `{const: "ninguno"}`) seguiría fallando, porque «ninguno» también vale para la rama marcada. Una rama que no dice nada del campo (p. ej. solo `required`) no lo exime.
- (Confirmada por el usuario, 2026-12-05) En `contains`, la marca se exige a **cada** elemento que cumple el subesquema, no a «al menos uno».
- (Confirmada por el usuario, 2026-12-05) Si la biblioteca no puede juzgar una rama (p. ej. `$ref` roto), sus marcas se verifican como antes y no eximen a nadie.
- (Confirmada por el usuario, 2026-12-05) Un bloque fuera de `$defs` se recorre cuando algún `$ref` lleva a él; uno que nadie referencia no se recorre (ningún dato pasa por él).
- `if` elige `then` o `else` según se cumpla; `then` y `else` sin `if` no se aplican a los datos (JSON Schema los ignora). `dependentSchemas` se aplica si el objeto tiene la clave.
- Si ninguna rama de un grupo vale, no se exige ninguna de sus marcas: el dato ya incumple su esquema.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-020-limpieza-de-contenido.md
- Desbloquea: los primeros esquemas reales de `data/`

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 2 de 2 (aplazados: ninguno) · **Desviaciones**: 9 archivos y dependencia con la 020 sin cerrar (permiso retroactivo del usuario, 2026-12-05); sin `/story-readiness` (aceptado); dos tests de `BranchJudge` entraron con la implementación (aceptado) · **Evidencias**: build 0 advertencias, `dotnet test TheGrass.sln` 2143 + 55 en verde (rama completa), formato sin cambios, `test` (`50d8733`) antes que `feat` (`870dd3f`), tests de cada criterio en `tests/Simulation.Tests/Datos/`; soak no aplica
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sesión de desarrollo), sin cambios obligatorios; la sugerencia 4 (coste de juzgar ramas sin medir) la anota la sesión principal en la historia 022; las demás, descartadas · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · Fusión en `main`: todavía no (usuario)

## Decisiones fuera del diseño
Detalle en «Desviaciones y decisiones».
- Una rama de `anyOf`/`oneOf` que vale, describe el campo y no lleva marcas exime de las marcas del grupo (`src/Content`) · se queda, 2026-12-05
- En `contains`, la marca se exige a cada elemento que cumple el subesquema · se queda, 2026-12-05
- Las marcas de una rama que la biblioteca no puede juzgar se verifican y no eximen · se queda, 2026-12-05
- Un bloque fuera de `$defs` solo se recorre si algún `$ref` lleva a él · se queda, 2026-12-05
- `if` elige `then`/`else`; sin `if` no se aplican; `dependentSchemas`, si el objeto tiene la clave · se queda, 2026-12-05
- Si ninguna rama de un grupo vale, no se exige ninguna de sus marcas · se queda, 2026-12-05
