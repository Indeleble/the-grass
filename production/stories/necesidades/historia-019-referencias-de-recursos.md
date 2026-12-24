# Historia 019: Las necesidades validan los recursos que citan

> **Épica**: necesidades · **Estado**: Bloqueada (por la 018, tanda A5, sin integrar; comparten `NeedsRules.cs`) · **Capa**: Núcleo · **Tipo**: Datos · **Estimación**: S
> **Origen**: tanda A6 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-279, TD-293, TD-407
> **Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), pruebas CA-01, CA-26 y CA-62 · **ADR**: ADR-0007 (aprobado)
> **Cambia la simulación**: no (rechaza datos erróneos al arrancar).

## Defecto comprobado en el código
`data/settlers/needs/needs.schema.json:32`: `$defs.resource_id` no tiene `x-ref`, así que `fuels[].resource` y `ash_resource` no se comprueban contra el catálogo. `Content/NeedsRules.cs` no comprueba que la etiqueta de `source.name` exista ni que todo recurso `fuel` tenga entrada en `fuels`.

## Criterios de aceptación
- [ ] CA-H019-1: un ID de combustible o de ceniza mal escrito rechaza la carga. Hoy falla: carga (`needs.schema.json:32`).
- [ ] CA-H019-2: una `source.name` de tipo `resource_tag` que no está en `resource_tags` rechaza la carga. Hoy falla.
- [ ] CA-H019-3 (CA-26h): un recurso con etiqueta `fuel` sin entrada en `fuels` rechaza la carga. Hoy falla.
- [ ] CA-H019-4 (CA-01 y CA-62, parte de datos): leña 6000 puntos/m³ y alimentos con etiqueta `food_item`. Deja fuera de alcance la parte de almacenamiento de CA-62, que aún no es comprobable.

## Riesgo
Con `x-ref`, un test que cargue necesidades sin la tabla de recursos dará `NoSuchTable` (`ReferenceValidator.MarkFault`): se ajusta el test, no la regla.

## Archivos (2)
`data/settlers/needs/needs.schema.json`, `src/Content/NeedsRules.cs`. `needs.jsonc` no cambia.

## Dependencias
018 integrada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
