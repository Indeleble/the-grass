# Historia 025: Deuda de la validación de capas y las cantidades

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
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
- [ ] TD-106: un `parchear` válido no queda «Con error» en un esquema cuyas entradas usan `if`/`then`, `oneOf`, `dependentRequired` o `minProperties`.
- [ ] TD-107: un esquema de otra forma da un `ContentError` útil, y los obligatorios de la raíz escritos con `allOf` o `if` no rechazan el juego base.
- [ ] TD-055: el agua se puede leer y las listas de cantidades se convierten, según ADR-0004 y ADR-0007.

## Notas de implementación
- Origen: revisiones de la 009 y la 006; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).
- Si ADR-0007 no fija cómo se nombra un campo de agua o una lista, aplicar la recomendada y marcar `[PREGUNTA]`.

## Fuera de alcance
- Capas de mods en el cargador (historia 021).

## Archivos
- src/Content/LayerValidator.cs
- src/Content/QuantityConverter.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/LayerValidationTests.cs
- tests/Simulation.Tests/Datos/QuantityConverterTests.cs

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-024-deuda-de-recorridos-de-esquema.md
- Desbloquea: los primeros esquemas reales de `data/`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
