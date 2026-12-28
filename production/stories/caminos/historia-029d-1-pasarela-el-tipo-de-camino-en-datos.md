# Historia 029d-1: Pasarela: su tipo de camino en `data/`

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1072-pasarela-tipo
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

## Notas (comprobado contra `63ec7d7e`, r796)
- `footbridge` es un booleano opcional del esquema (falso si falta). En `RoadType` es `IsFootbridge { get; init; }` sin `required`, para no romper los tests que construyen tipos; entra en `WriteCanonical`.
- La regla «a lo sumo uno» va en `RoadTypeValidator`, con un test por caso (ninguno, uno, dos).
- `SessionRoadNetworkTests.cs:26` usa `Assert.Single(rules.Types)`: se actualiza. Las herramientas y la generación usan `Types[0]` / `dirt_road`, que no cambia (los ids siguen el orden de la tabla).
- Hasta montaje 031a `BuildRoadHandler` admitiría el tipo 1 como camino normal; ninguna herramienta lo envía.
- El soak o el punto del día 1 12:00 se comprueban: cambia `data/`.

## Fuera de alcance
Componer `RoadFootbridgeRules` en la partida (montaje 031a). La herramienta (herramientas 110).

## Dependencias
Ninguna. Cambia el hash de contenido.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (solo con la firma `RoadType.IsFootbridge`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadTypeFootbridgeTests"`
```
Load_TwoTypesMarked_IsRejectedNamingTheSecondOne: Assert.Contains() Failure: Sub-string not found
BaseData_Footbridge_IsTheSecondTypeAndMarked: KeyNotFoundException : Unknown content id 'footbridge'.
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
