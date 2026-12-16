# Historia 046a: El presupuesto de GPU del solver por fotograma, en datos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 046b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
