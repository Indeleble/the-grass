# Historia 033: Claves de forma natural de ramblas y meandros en `data/`

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada (hasta que el usuario apruebe el cambio de especificación de `production/informes/decisiones/2026-12-19-formas-naturales-propuesta.md` y pase `/propagate-design-change`)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: (por asignar)
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-19

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado, 2026-12-12; regla 4 y Parámetros, **tras** la propagación de la propuesta)
**Pruebas**: `pruebas.md` de generación, F4 (validaciones) y los CA nuevos de la propuesta
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 (aprobado, 2026-12-01) D2, D14 (parámetros `tec_*` en datos); ADR-0005 (azar)
**Ensamblado**: Content, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Balance y forma en `data/`, con esquema validado; nada en el código.

Primera de la cadena: 030 y 031 leen estas claves. Se parte aquí porque añadir una clave toca 4-5 archivos y no cabía con la lógica.

## Alcance
Añadir y validar las 10 claves de la tabla (d) de la propuesta: `wadi_wander_wavelength_m`, `wadi_max_wander_m`, `wadi_max_turn_deg`, `wadi_head_width_m`, `wadi_head_depth_m`, `meander_radius_variation`, `meander_wander_wavelength_m`, `meander_min_width_m`, `tec_wadi_straight_mouth_m`, `tec_meander_aperture_spread_deg`. Sin subir `schema_version`. Ningún código de generación las usa todavía.

## Criterios de aceptación
- [ ] CA-H033-1: el archivo base carga y expone las 10 claves con los valores de la propuesta.
- [ ] CA-H033-2: cada clave fuera de su rango del esquema (p. ej. `wadi_max_turn_deg` = 61, `meander_radius_variation` = 0,6) se rechaza al arrancar con un diagnóstico que nombra la clave.
- [ ] CA-H033-3: validaciones cruzadas: `wadi_head_width_m` > `max_wadi_width_m`, `wadi_head_depth_m` > `wadi_depth_m`, `meander_min_width_m` > `meander_width_m` y 200° ± `tec_meander_aperture_spread_deg` o 150° ± dispersión fuera de (90°, 270°) se rechazan, cada una con su diagnóstico.
- [ ] CA-H033-4: el hash del valle de `valle-1` y `valle-2` no cambia (las claves aún no se usan); la huella de datos sí cambia (las claves entran en `MapGenerationData.Write`).

## Archivos de producción (contados contra el código del 2026-12-19: 5)
- `data/world/map_generation/map_generation.jsonc`, `data/world/map_generation/map_generation.schema.json`
- `src/Content/MapGenerationBinding.cs` (lectura, `:76-78`), `src/Content/MapGenerationRules.cs` (validaciones, junto a V18/V20 `:94-98`)
- `src/Simulation/MapGeneration/MapGenerationData.cs` (propiedades `required` y `Write`, `:128-165`)
- Tests: `tests/Simulation.Tests/Content/MapGenerationDataTests.cs`

## Fallo inicial esperado
`MapGenerationDataTests`: `Assert.Equal(60, data.Landforms.WadiMaxWanderM)` falla con la propiedad declarada y sin leer (vale 0); el caso de `wadi_head_width_m` = 9 no da diagnóstico (`Assert.Contains("wadi_head_width_m", errors)` falla).

## Hash y soak
Hash del valle: **no cambia**. Huella de datos: cambia (si algún test de `Guardado` la fija, se actualiza aquí). Soak: no hace falta (sin cambio de simulación).

## Preguntas
- `[PREGUNTA]` ¿Renombrar `meander_radius_m`/`meander_width_m` a `max_meander_*`? Recomendado no (pide `schema_version` 2 y migración).

## Dependencias
- Depende de: aprobación del usuario y `/propagate-design-change` de la propuesta
- Desbloquea: historias 030 y 031

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (no cambia).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (no cambia).
