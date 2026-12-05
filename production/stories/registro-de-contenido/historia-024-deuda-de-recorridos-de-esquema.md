# Historia 024: Deuda de los recorridos de esquema

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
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
- [ ] TD-108: `x-ref` y `x-cita` se verifican también en `contains`, `unevaluatedItems`, `unevaluatedProperties` y `propertyNames`; y un número sin `x-clase` dentro de un bloque fuera de `$defs` se señala.
- [ ] TD-109: una marca `x-ref` o `x-cita` dentro de una rama alternativa o condicional solo se aplica si la rama vale para el dato.

## Notas de implementación
- Origen: revisiones de la 019 y la 010; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- `LayerValidator` (historia 025).

## Archivos
- src/Content/SchemaTree.cs
- src/Content/ParameterOwnership.cs
- src/Content/ReferenceValidator.cs
- src/Content/SchemaConventions.cs
- tests/Simulation.Tests/Datos/ParameterOwnershipTests.cs
- tests/Simulation.Tests/Datos/ValidationPipelineTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Datos"` → 22 fallan, 501 pasan. Compila; todos fallan en la aserción del criterio:
- TD-108: `Check_CitationInsideAListOrAMap_IsVerified`, `Validate_ReferenceInsideAListOrAMap_IsChecked`, `Check_NumberInABlockOutsideDefs_IsReported`, `Check_RecursiveBlockOutsideDefs_IsWalkedOnce` → `Expected: [".. la clave citada «x.y» no existe"] / Actual: []`.
- TD-109: `Validate_ReferenceOfAnAlternative_IsNotAskedOfAValueOfAnother("ninguno")` → `Expected: 0 / Actual: 1`; `Validate_ReferenceOfADiscriminatedBranch_FollowsTheBranchThatHolds` y `Check_CitationMarkOfABranchThatTheValueDoesNotNeed_IsNotApplied`, igual.
- Los casos de frontera que hoy ya pasan (lo que ninguna marca alcanza, la marca que la rama sí exige) quedan como guardas.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-020-limpieza-de-contenido.md
- Desbloquea: los primeros esquemas reales de `data/`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
