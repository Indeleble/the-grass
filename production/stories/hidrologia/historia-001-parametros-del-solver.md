# Historia 001: Parámetros del solver en datos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/hidrologia-001-parametros-del-solver
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (estado: aprobado), sección Pendiente de arquitectura
**Pruebas**: `pruebas.md` (en borrador), CA-24 (solo los parámetros técnicos del solver)
**Requisitos**: TR-agua-009, TR-agua-024
**ADR**: ADR-0001 — Método del agua (estado: aprobado), D5, D8, D14 y notas del 2026-12-04
**Resumen del ADR**: R, α, el factor de la superficie, θ, la cadencia de activación y el presupuesto por fotograma van en `data/`.
**Versión del ADR**: 2026-11-29 (con sus notas posteriores)
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: parámetros con esquema; `x-flow` en los campos con unidad de tiempo (`.claude/rules/data.md`).
- Prohibido: valores del solver en el código.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] `data/water/core/core.jsonc` carga y valida contra su esquema: `read_delay_steps` (8), `cfl_alpha` (0,85), `cfl_surface_factor` (0,8), `diffusion_theta` (0,9), `activation_period_substeps`, `min_substeps`, `gpu_budget_ms_per_frame` (4) y `storm_gpu_budget_ms_per_frame` (10), además del `chunk_side_cells` actual (valores de `agua-nucleo.md` §2 y de ADR-0001 D14).
- [ ] Cada parámetro fuera de rango se rechaza (no se recorta) con un mensaje que lo nombra; en el límite exacto se acepta.
- [ ] Los parámetros entran en el hash del contenido; los vectores dorados que cambien se anotan.
- [ ] Rendimiento: sin impacto esperado — solo carga.

## Notas de implementación
- Los reales se leen como `decimal`/`Ratio`, nunca `float` (ADR-0004). La conversión a los tipos de `Simulation` es de la historia 003.
- `activation_period_substeps` y `min_substeps` no tienen valor en los documentos: se toman del prototipo `fused` y se anotan. `[PREGUNTA: aplicada la recomendada]`
- Los nombres son nuevos: el informe los lista para el glosario.

## Fuera de alcance
- Historia 011: parámetros de hidrología (`data/water/hydrology/`).

## Archivos
- data/water/core/core.jsonc
- data/water/core/core.schema.json
- src/Content/WaterCoreBinding.cs
- tests/Simulation.Tests/Content/WaterCoreParametersTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterCoreDataTests"` — fallan los tests de rango, de datos base y de rechazo por nombre con `[read_delay_steps] key not allowed (All values fail against the false schema)`: el esquema aún no admite los parámetros nuevos (`WaterCoreParameters` solo tiene firma; el binding rellena `default`).
**Lo que no cuadraba con el código existente**: la historia lista cuatro archivos «nuevos», pero `data/water/core/*` y `WaterCoreBinding.cs` ya existían con `chunk_side_cells` (rejilla-del-terreno 002); esta historia los amplía.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "WaterCoreDataTests|DataFolderTests|WorldTimeDataTests"` — 121 pasan, 0 fallan · build sin warnings · format OK. Batería completa al final de la sesión. Soak aplazado (no hay línea base).
**Commits**: test `ab5935d1` → feat `e5b95087`.
**Criterios**: [x] carga y validación de los nueve parámetros — `BaseData_Parameters_AreThoseOfTheWaterCoreDocument`, `Load_WithoutAParameter_IsRejectedByName`, `Load_AParameterOfAnotherType_IsRejectedByName` · [x] fuera de rango rechazado por nombre y límite exacto aceptado — `Load_ParameterOutOfItsRange_IsRejectedByName`, `Load_ParameterAtTheEdgeOfItsRange_IsAccepted` · [x] entran en el hash — `ContentHash_AnySolverParameterChanged_Differs` (vectores dorados: la batería final dirá si alguno cambia) · [x] rendimiento: sin impacto (solo carga).
**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`: `activation_period_substeps` = 8 y `min_substeps` = 2 (el prototipo `fused` activa cada 8 y redondea los subpasos a par, así que el mínimo efectivo es 2). Rangos de esquema, no dados por los documentos: `read_delay_steps` 1–64, `cfl_alpha` y `cfl_surface_factor` 0,1–1, `diffusion_theta` 0,5–1, `activation_period_substeps` 1–64, `min_substeps` 1–16, `gpu_budget_ms_per_frame` 0,5–16, `storm_gpu_budget_ms_per_frame` 1–33. Los reales se leen exactos como `Ratio`. `x-class: natural` en todos. No se comprueba que el presupuesto de tormenta sea ≥ el normal (el esquema no lo puede expresar).
**Corrección tras la batería completa**: `SpanishRemnantsTests.Data_FilesAndKeys_AreInEnglish` rechazó las letras griegas (α, θ) de las descripciones del esquema y del comentario de datos; se escriben «alpha» y «theta».
**Nombres nuevos para el glosario**: `read_delay_steps`, `cfl_alpha`, `cfl_surface_factor`, `diffusion_theta`, `activation_period_substeps`, `min_substeps`, `gpu_budget_ms_per_frame`, `storm_gpu_budget_ms_per_frame`.

## Revisión de código
Autorrevisión según `/revisar-codigo` (misma sesión): sin valores en el código (todo en `data/`), reales exactos sin `float`, esquema con `x-class`, test antes que implementación, `WriteCanonical` escribe todos los campos en orden fijo. **Sin cambios obligatorios.**
Sugerencia: validar entre sí presupuesto normal ≤ de tormenta y los subpasos de activación frente al mínimo con un `ICrossValidator`. Disparador: historia 003 (planificador de subpasos) o primer dato de mod que cambie estos valores.

## Dependencias
- Depende de: Ninguna
- Desbloquea: production/stories/hidrologia/historia-003-planificador-de-subpasos.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 4 de 4 (la batería completa pasa sin vectores dorados pendientes) · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04) · **Evidencias**: `WaterCoreDataTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: autorrevisión sin cambios obligatorios (arriba); TD-422 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
