# Historia 025: Deuda de la validación de capas y las cantidades

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-deuda
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mod «Con error»
**Pruebas**: criterios de ADR-0007 (Decisión 5) y ADR-0004 D4
**Requisitos**: TR-datos-006, TR-datos-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: cada capa se valida antes y después de componer; las cantidades se convierten desde el texto sin pasar por `double`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: errores con archivo, clave y motivo.
- Prohibido: rechazar un parche o un juego base válidos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-106: un `parchear` válido no queda «Con error» en un esquema cuyas entradas usan `if`/`then`, `oneOf`, `dependentRequired` o `minProperties`. — `TryBuild_ValidPatchUnderRulesOfTheWholeEntry_IsApplied`, `TryBuild_InvalidPatchUnderRulesOfTheWholeEntry_ReportsOnlyWhatIsWrong`, `TryBuild_ValidPatchNextToAnInvalidEntry_IsNotReported`, `TryBuild_PatchUnderRulesOfTheWholeEntryNextToAnAbsentId_NamesTheAbsentId`
- [x] TD-107: un esquema de otra forma da un `ContentError` útil, y los obligatorios de la raíz escritos con `allOf` o `if` no rechazan el juego base. — `TryBuild_SchemaOfAnotherShape_GivesAnErrorThatNamesTheTable`, `TryBuild_EntryThatIsNoObject_ReportsItsLine`, `TryBuild_RootRulesAboutTheRestOfTheFile_StillTakeTheBaseGame`, `TryBuild_ListRuleUnderAllOfAtTheRoot_IsStillEnforced`, `TryBuild_SchemaWithAnExpressionThatDoesNotCompile_GivesNoLine`, `TryBuild_SchemaWithAnId_TakesTheBaseGame`
- [x] TD-055: el agua se puede leer y las listas de cantidades se convierten, según ADR-0004 y ADR-0007. — `TryWater_CubicMetres_*`, `TryAmount_ElementOfAList_TakesTheUnitOfTheList`, `TryVolume_ElementThatIsNoExactAmount_FailsWithFileLineAndKey`, `TryDuration_NameWithoutTheUnit_Throws`

## Notas de implementación
- Origen: revisiones de la 009 y la 006; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).
- Si ADR-0007 no fija cómo se nombra un campo de agua o una lista, aplicar la recomendada y marcar `[PREGUNTA]`.

## Fuera de alcance
- Capas de mods en el cargador (historia 021).

## Archivos
- src/Content/LayerValidator.cs
- src/Content/LayerTableSchema.cs (nuevo: separado de `LayerValidator`)
- src/Content/SchemaValidator.cs
- src/Content/QuantityConverter.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/LayerValidationTests.cs
- tests/Simulation.Tests/Datos/QuantityConverterTests.cs

Son 7: pasar de 6 tiene permiso retroactivo del usuario (2026-12-05); al encargarse el desarrollo no lo había dado (error de la sesión principal).

## Decisiones y desviaciones
- La dependencia con la 024 se dio por cumplida sin estar cerrada: permiso retroactivo del usuario (2026-12-05); al encargarse el desarrollo no lo había dado (error de la sesión principal). Rama: la de la sesión.
- (Confirmada por el usuario, 2026-12-05) Un `parchear` se sigue validando solo antes de componer; si parece incumplir algo y el resultado compuesto no falla en esa clave, no cuenta. Efecto: un valor malo que otro cambio de la misma capa corrige después ya no deja la capa «Con error».
- (Confirmada por el usuario, 2026-12-05) De la raíz del esquema, las capas solo juzgan lo que dice de la lista; `if`/`then`/`else`, `anyOf`, `oneOf`, `not` y `dependentSchemas` de la raíz (también tras `allOf` o `$ref`) no se aplican a las capas.
- (Confirmada por el usuario, 2026-12-05) Un esquema inservible rechaza el juego base (los esquemas son suyos); el error nombra la tabla, no el archivo, que `LayeredTable` no conoce.
- (Confirmada por el usuario, 2026-12-05) El agua se escribe en `_l` o en `_m3`. Un elemento de una lista (o de listas anidadas) lleva la unidad del nombre de la lista y se pide por su puntero; no hay método que devuelva la lista entera.
- Soak: no aplica.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~LayerValidationTests|FullyQualifiedName~QuantityConverterTests"` → 31 fallan, 114 pasan. Motivos:
```
TryBuild_ValidPatchUnderRulesOfTheWholeEntry_IsApplied (4 casos): Assert.Empty() Failure: Collection was not empty
TryBuild_InvalidPatchUnderRulesOfTheWholeEntry_ReportsOnlyWhatIsWrong: Assert.Single() Failure: The collection contained 2 items
TryBuild_ValidPatchNextToAnInvalidEntry_IsNotReported: Assert.Equal() Failure: Collections differ at index 0
TryBuild_PatchUnderRulesOfTheWholeEntryNextToAnAbsentId_NamesTheAbsentId: Assert.Contains() Failure
TryBuild_SchemaOfAnotherShape_GivesAnErrorThatNamesTheTable: NullReferenceException / InvalidOperationException / JsonReaderException / 2 errores sin la tabla
TryBuild_EntryThatIsNoObject_ReportsItsLine: InvalidOperationException : The node must be of type 'JsonObject'
TryBuild_RootRulesAboutTheRestOfTheFile_StillTakeTheBaseGame (9 casos): el juego base queda rechazado
TryWater_CubicMetres_*, TryAmount_ElementOfAList_*, TryVolume_ElementThatIsNoExactAmount_*: ArgumentException : The field ... is not written in a unit of this magnitude
```
Guardas que ya pasaban: regla de la lista bajo `allOf` en la raíz y nombres sin unidad dentro de listas y mapas.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 2198 pasan (2143 Simulation, 55 Presentation), 0 fallan · `dotnet build` 0 advertencias · `dotnet format --verify-no-changes` sin cambios. Incluye un arreglo de la revisión (test antes que `fix`): el error de un esquema reescrito daba una línea falsa.
**Revisión de código** (2026-12-05): APPROVED WITH SUGGESTIONS.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-024-deuda-de-recorridos-de-esquema.md
- Desbloquea: los primeros esquemas reales de `data/`

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: 7 archivos y dependencia con la 024 sin cerrar (permiso retroactivo del usuario, 2026-12-05); sin `/story-readiness` (aceptado) · **Evidencias**: build 0 advertencias, `dotnet test TheGrass.sln` 2143 + 55 en verde, formato sin cambios, `test` (`bda40d1`) antes que `feat` (`63a28f5`) y `test` (`e0858b6`) antes que `fix` (`351791a`), tests de cada criterio en `tests/Simulation.Tests/Datos/`; soak no aplica
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sesión de desarrollo), sin cambios obligatorios; la sugerencia 1 (reglas condicionales de la raíz sobre la lista) la anota la sesión principal como deuda; la 3 (el error de esquema no nombra el archivo), en la historia 021; la 2, descartada · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · Fusión en `main`: todavía no (usuario)

## Decisiones fuera del diseño
Detalle en «Decisiones y desviaciones».
- Un `parchear` que parece incumplir antes de componer no cuenta si el resultado compuesto no falla en esa clave (`src/Content/LayerValidator.cs`) · se queda, 2026-12-05
- Las reglas condicionales y alternativas de la raíz del esquema no se aplican a las capas (`src/Content/LayerTableSchema.cs`) · se queda, 2026-12-05
- Un esquema inservible rechaza el juego base; el error nombra la tabla, no el archivo · se queda, 2026-12-05
- El agua se escribe en `_l` o `_m3`; un elemento de lista lleva la unidad de la lista y se pide por puntero (`src/Content/QuantityConverter.cs`) · se queda, 2026-12-05
