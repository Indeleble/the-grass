# Historia 029d-1: Pasarela: su tipo de camino en `data/`

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: [029d](historia-029d-pasarela-reglas-y-obstaculos-del-plano.md), partida el 2026-12-25. **Comprobado**: `data/logistics/roads/types.jsonc` solo tiene `dirt_road`; `RoadFootbridgeRules` pide el id de un tipo que no existe.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0007, ADR-0016 (aprobados)

## Criterios de aceptación
- [ ] `types.jsonc` tiene un segundo tipo `footbridge`, marcado con `"footbridge": true`; `dirt_road` sigue siendo el primero.
- [ ] El tipo tipado dice si es pasarela y la marca entra en el hash de contenido.
- [ ] Cargar falla, con error en inglés, si hay más de un tipo marcado. Ninguno marcado sigue valiendo.

## [PREGUNTA: aplicada la recomendada]
El tipo `footbridge` copia los valores de `dirt_road` (la especificación dice que el tablero cuenta como camino de tierra en pendiente y factor). Sus horas y madera salen de `movement.jsonc`.

## Archivos (5)
`data/logistics/roads/types.jsonc`, `types.schema.json`, `src/Content/RoadTypeBinding.cs`, `RoadTypeValidator.cs`, `src/Simulation/Roads/RoadParameters.cs`.

## Fuera de alcance
Componer `RoadFootbridgeRules` en la partida (montaje 031a). La herramienta (herramientas 110).

## Dependencias
Ninguna. Cambia el hash de contenido.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
