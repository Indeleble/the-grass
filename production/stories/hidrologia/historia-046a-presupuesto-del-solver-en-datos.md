# Historia 046a: El presupuesto de GPU del solver por fotograma, en datos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/hidrologia-046a-presupuesto-del-solver
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la [046](historia-046-repartir-el-paso-del-agua-en-subpasos.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Requisitos visuales
**Diseño técnico**: `docs/20-arquitectura/agua-nucleo.md` (borrador), §10 (4 ms de GPU por fotograma)
**Requisitos**: TR-agua-009, TR-agua-013
**ADR**: ADR-0001 (aprobado), D6, D14; ADR-0007 (aprobado)
**Resumen de los ADR**: el presupuesto por fotograma es un dato y no cambia el resultado de la simulación.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas)
**Decisiones**: D123 (`production/informes/decisiones-2026-12-12.md`): tope propio de 1,2 ms para el refresco y la superficie, dentro de los 4 ms del agua.
**Ensamblado**: Content
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-HID046-7: `solver_gpu_budget_ms_per_frame` se lee de `data/game/water_view/water_view.jsonc` con su esquema, valor 2,8, y un test comprueba que ese valor más 1,2 no pasa de `gpu_budget_ms_per_frame`. `[PREGUNTA: aplicada la recomendada: 2,8 ms para el solver, lo que queda de los 4 ms tras el tope de 1,2 de D123; en datos de presentación, fuera del hash, porque no cambia el resultado]`
- [ ] Un valor ausente o no positivo se rechaza al validar `data/`, nombrando la clave.

## Fuera de alcance
- Usar el valor: la bomba de subpasos es de la 046b. El presupuesto de tormenta.

## Archivos
- src/Content/WaterViewBinding.cs
- data/game/water_view/water_view.jsonc
- data/game/water_view/water_view.schema.json
- Test: los tests del binding de `water_view`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: validación del contenido en verde, con su test del binding.
**Fallo inicial** (commit `42b9d2ac`, `test(hidrologia-046a)`; firma del campo compilando con valor 0): `BaseData_WaterView_HasTheStartingValues` — `Assert.Equal` falla: esperado `SolverGpuBudgetMsPerFrame = 2,8`, real `0`; `BaseData_SolverBudget_PlusTheRefreshCap_FitsTheBudgetOfTheWater` y los demás casos de `Load_*` fallan con `solver_gpu_budget_ms_per_frame ... key not allowed` (esquema sin la clave).
**Verde final** (commit `205fe5ef`): `WaterViewDataTests` 28/28; rápidas 8613/8613; lentas de `Content` 381/381 y `Session` 30/30; `SimCli` lentas 27/27.

## Decisiones y notas
- Clave nueva `solver_gpu_budget_ms_per_frame` en `water_view` (no existía con otro nombre; `gpu_budget_ms_per_frame` y `storm_gpu_budget_ms_per_frame` son de `data/water/core/`). Obligatoria; `exclusiveMinimum 0`, `maximum 33`.
- `schema_version` sigue en 1: solo se añade una clave y se actualiza el archivo base, sin migración.
- `[PREGUNTA: aplicada la recomendada: el tope de 1,2 ms de D123 no es un dato propio; el test lo lleva como constante del diseño, con su porqué. Si el usuario lo quiere en datos, es otra historia]`
- Datos de presentación: fuera del hash del contenido.

## Revisión de código
Una pasada (2026-12-19), tras `comprobar-premisas.ps1` (sin hallazgos), batería rápida (8613 en verde) y `dotnet format --verify-no-changes` (limpio). Veredicto: **aprobado**.
- Arquitectura: el valor vive en `data/` y se lee en `Content`; sin Godot; presentación fuera del hash. Sin números de diseño en el código.
- Test: el 1,2 ms de D123 es una constante del test con su porqué (decisión de diseño, no dato). Refactor de la búsqueda de la tabla de `water core` en commit aparte.
- Menor, sin acción: el esquema fija `maximum 33` (un fotograma a 30 Hz) como cota técnica, no de diseño.

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 046b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA (026) o de datos (046a), bateria 2026-12-19-bateria-b PASS; hash del dia 1 sin cambios.
