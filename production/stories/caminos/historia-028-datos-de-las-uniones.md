# Historia 028: Datos de las uniones

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r93-caminos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 1 («Límites de las uniones») y «Parámetros»; `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), «Parámetros» (`tolerancia_geometrica_m`)
**Pruebas**: `pruebas.md` de caminos (en borrador), CA-94, CA-95 (los usa la 005)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 (aprobado), D2, D4; ADR-0007 (aprobado)
**Resumen del ADR**: los límites de diseño de las uniones salen de `data/`, convertidos a enteros al cargar.
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema, unidades en los nombres, error que nombra archivo y clave.
- Prohibido: valores de diseño en el código.
- Límite: ninguno.
**Comprobado en el código (2026-12-13)**: `RoadJunctionBinding` y `junctions.jsonc` solo tienen `min_junction_distance_by_width`. `separacion_nodos_min_m` ya está en `limits.jsonc` (`min_node_spacing_m`). La tabla `road_junctions` ya está registrada en `BaseGameContent`, SimCli y los tests: no hay sitios nuevos de registro.

## Criterios de aceptación
- [ ] `junctions.jsonc` tiene, con los valores de la especificación aprobada:

| Clave | Valor | Rango del esquema (el de «Parámetros») |
|---|---|---|
| `junction_min_angle_deg` | 30 | 15–60 |
| `junction_narrow_min_angle_deg` | 20 | 15–60 |
| `narrow_road_max_width_m` | 3 | > 0 |
| `max_junction_branches` | 5 | 3–7, entero |
| `junction_corner_radius_m` | 2 | ≥ 1 |
| `max_junction_tangent_m` | 3 | 1–6 |
| `junction_ramp_m` | 8 | 2–20 |
| `geometric_tolerance_m` | 0,001 | 0,001–0,01 |

- [ ] `RoadJunctionParameters` los entrega tipados con los tipos de la geometría (`JunctionShape`, `JunctionAngleLimits` con `IntegerAngle`, máximo de ramas y rampa en milímetros); la curva de distancia no cambia.
- [ ] Entran todos en el hash del contenido: cambiar uno cambia el hash.
- [ ] Un archivo sin una de las claves, o con un valor fuera de rango, falla nombrando archivo y clave.

## Notas de implementación
- El extremo superior de `junction_corner_radius_m` es `radio_curva_min_m`, que vive por tipo de camino: el esquema no lo puede escribir y no se comprueba aquí. `[PREGUNTA: aplicada la recomendada: no comprobarlo]`
- `junction_narrow_min_angle_deg` y `narrow_road_max_width_m` no están en el glosario. `[PREGUNTA: aplicada la recomendada; van al glosario por la principal]`
- `geometric_tolerance_m` es de `herramientas-de-trazado`, que aún no tiene archivo de datos; va con las uniones, su primer lector. `[PREGUNTA: aplicada la recomendada; alternativa: un data/ propio del trazado]`
- Los tests existentes que escriben su propio `junctions.jsonc` (`DataFolderTests`, `RoadJunctionBindingTests`) necesitan las claves nuevas.
- `schema_version` sigue en 1: no hay archivos de mods ni guardados que migrar. `[PREGUNTA: aplicada la recomendada]`
- Cierra TD-307. TD-248 (revisión de balance de la curva) no se cierra: estos valores salen de la especificación aprobada sin cambios.

## Fuera de alcance
- Usar los límites en el evaluador (historia 005).

## Archivos
- data/logistics/roads/junctions.jsonc
- data/logistics/roads/junctions.schema.json
- src/Content/RoadJunctionBinding.cs
- tests/Simulation.Tests/Geometry/RoadJunctionBindingTests.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs

3 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadJunctionDataTests"` → 45 fallan, 0 pasan:
- `BaseData_Shape_HasTheApprovedValuesInMillimetres` — `System.NotImplementedException` en `RoadJunctionParameters.get_Shape()`.
- `Hash_OneLimitChanges_Changes(key: "narrow_road_max_width_m", …)` — `junctions.jsonc:1 [narrow_road_max_width_m] key not allowed`.
- `Load_MissingLimit_…` — `junctions.jsonc` no tiene la clave que el caso quita.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: nada pendiente.
- Desbloquea: historia 005 de esta épica.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo datos y su lectura.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
