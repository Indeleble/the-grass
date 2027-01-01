# Historia 029d-1: Pasarela: su tipo de camino en `data/`

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: [029d](historia-029d-pasarela-reglas-y-obstaculos-del-plano.md), partida el 2026-12-25. **Comprobado**: `data/logistics/roads/types.jsonc` solo tiene `dirt_road`; `RoadFootbridgeRules` pide el id de un tipo que no existe.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0007, ADR-0016 (aprobados)

## Criterios de aceptación
- [x] `types.jsonc` tiene un segundo tipo `footbridge`, marcado con `"footbridge": true`; `dirt_road` sigue siendo el primero. — `BaseData_DirtRoad_IsStillTheFirstTypeAndNotAFootbridge`, `BaseData_Footbridge_IsTheSecondTypeAndMarked`, `BaseData_Footbridge_CopiesTheValuesOfTheDirtRoad`
- [x] El tipo tipado dice si es pasarela y la marca entra en el hash de contenido. — `ContentHash_TheFootbridgeMark_ChangesIt`
- [x] Cargar falla, con error en inglés, si hay más de un tipo marcado. Ninguno marcado sigue valiendo. — `Load_TwoTypesMarked_IsRejectedNamingTheSecondOne`, `Load_NoTypeMarked_Passes`, `Load_OneTypeMarked_Passes`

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
**Verde final** (junto con 029c-1): rápidas, Presentation 3482 de 3482 y Simulation 11077 con 1 omitida. Lentas en Release: `Roads` 27, `Content` 381, `Session` 36 y `SimCli` 27. Build sin warnings y `dotnet format` sin cambios. SimCli con río, semilla 1: día 1 12:00 `d0dd847bbbbb5eac` (el esperado), 24:00 `52eada2e84f6e527`, `data_hash` `6ea6364deddd…`.
**Verde tras los arreglos de la revisión** (029d-1 y 029c-1): rápidas, Presentation 3482 de 3482 y Simulation 11079 con 1 omitida; lentas en Release de `Roads`, `Session`, `Content` y `SimCli`, 471 de 471; día 1 12:00 `d0dd847bbbbb5eac`.

## Desviaciones y decisiones
- El error de «dos tipos marcados» apunta al segundo y nombra los dos.
- `dirt_road` y `footbridge` comparten valores; lo comprueba un test, así que separarlos exigirá cambiarlo.
- H1 de la revisión previa: `roads.build` rechaza con `UnknownType` un tipo marcado mientras no haya `RoadFootbridgeRules` (montaje 031a la abre sola al darlas). La marca llega a las reglas por `RoadTypeLimits.IsFootbridge`: tres archivos más (`RoadPlan.cs`, `BuildRoadHandler.cs`, `SessionRoadRules.cs`), ocho en total, sobre el tope de 6, por el arreglo que propone la revisión. Test: `Build_OfAFootbridgeWithoutItsRules_IsRejectedAsUnknownTypeAndChangesNothing`; antes del arreglo, `Expected: ReasonCode { Id = 2 }, Actual: ReasonCode { Id = 0 }`.
- Deuda: del resto de TD-502 quedan la rasante fija (010d-1) y la reserva de madera (010d-2).

## Revisión de código
Fecha: 2026-12-28 · Autorrevisión de la sesión (pendiente la independiente) · Veredicto: APPROVED · Archivos: los cinco de arriba
Sin hallazgos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
