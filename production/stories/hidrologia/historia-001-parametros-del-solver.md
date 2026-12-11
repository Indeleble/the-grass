# Historia 001: Parámetros del solver en datos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/hidrologia-001-parametros-del-solver
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna
- Desbloquea: production/stories/hidrologia/historia-003-planificador-de-subpasos.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
