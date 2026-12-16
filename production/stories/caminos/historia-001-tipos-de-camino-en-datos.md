# Historia 001: Tipos de camino en datos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: main (sesión admin, sin rama de historia)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 2, 13 y Parámetros
**Pruebas**: `pruebas.md` (en borrador), CA-20
**Requisitos**: TR-cam-008
**ADR**: ADR-0007 — Datos y esquema (aprobado)
**Resumen del ADR**: JSONC con esquema, validado al arrancar y tipado.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: unidad en el nombre; IDs de texto estables.
- Prohibido: valores en el código.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] `data/logistics/roads/types.jsonc` define el tipo `dirt_road`: factor de superficie 1,25, pendiente máxima 15°, radio mínimo 3 m, ancho 1,5–4 m, `horas_camino_m2` 0,5, factor de infiltración 0,5. (`BaseData_DirtRoad_HasTheApprovedValues`)
- [x] CA-20 (condiciones del tipo): radio ≤ ancho máximo / 2, pendiente > transitable o ancho mínimo > máximo se rechazan nombrando el parámetro; con radio = ancho_max/2 + 0,01 pasa. (`RoadTypesTests`, casos `Load_*`)
- [x] El `max_road_slope_deg` de `limits.jsonc` deja de estar duplicado: la generación del mapa lee el del tipo o el test comprueba que coinciden. (`BaseData_DirtRoadSlope_IsTheOneTheMapGenerationReads`)

## Notas de implementación
- `limits.jsonc` marca su bloque `dirt_road` como provisional «hasta que los tipos sean contenido»: es este momento. Si mover la lectura de generación pasa de 6 archivos o toca código reclamado por otra sesión, se deja el test de coincidencia. `[PREGUNTA: aplicada la recomendada]`
- Los nombres en inglés van al glosario (informe).

## Fuera de alcance
- 002: el resto de parámetros.

## No cuadra con el código existente (anotado por r4-base, 2026-12-11)
- «El archivo donde se registran las tablas del contenido» no es uno: la tabla nueva hay que registrarla en `tools/SimCli/Program.cs` (`LoadContent`) y en los cargadores de tests que cargan toda `data/` (`tests/Simulation.Tests/Content/DataFolderTests.cs`, `LoadBaseGame`, y `tests/Simulation.Tests/Time/WorldTimeDataTests.cs`); un archivo de `data/` sin binding hace fallar esa carga. Son 3 archivos fuera de lo reclamado por la sesión `r4-base`: **no implementada**; hay que reclamarlos y añadirlos a «Archivos».
- `RoadLimitsBinding` vive en `src/Content/MapGenerationRules.cs` (no hay `RoadLimitsBinding.cs`); `src/Content/Road*` sí está reclamado.
- Propuesta de diseño: tabla `road_types` (lista con `id`) con `TableBinding`, validador cruzado que lee `road_types` y `road_limits` (CA-20) y test de coincidencia de la pendiente con `limits.jsonc`. Nombres propuestos: `surface_factor`, `max_slope_deg`, `min_curve_radius_m`, `min_width_m`, `max_width_m`, `build_hours_per_m2`, `infiltration_factor`.

## Archivos
- data/logistics/roads/types.jsonc
- data/logistics/roads/types.schema.json
- src/Content/RoadTypeBinding.cs
- src/Content/RoadTypeValidator.cs
- tools/SimCli/Program.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs
- tests/Simulation.Tests/Content/RoadTypesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadTypesTests"`: 9 tests, los 9 en error.
```
System.NotImplementedException : The method or operation is not implemented.
Con error: 9, Superado: 0, Total: 9
```
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings y `dotnet format --verify-no-changes` en verde. `dotnet test TheGrass.sln`: 7.640 pasan, 1 omitido y 2 fallan, los dos por presupuesto de tiempo (`ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage`, `Run_WholeBattery_FitsTheTimeBudget`) con otras dos sesiones ejecutando tests; repetidos aislados pasan.
SimCli `--seed 1 --days 1`: carga sin errores, `total=0c0c57747ca2133c` al cerrar el día. Cambia el `data_hash`; la lógica de la simulación no cambia.

## Dependencias
- Depende de: Ninguna
- Desbloquea: historias 002 y 004 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Desviaciones
- Implementada en `main`, sin rama de historia, por encargo de la sesión principal.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RoadTypeBinding, RoadTypeValidator, types.jsonc y esquema, SimCli/Program.cs, RoadTypesTests
1. La pendiente del camino de tierra sigue en `limits.jsonc` y en `types.jsonc`; el test de coincidencia solo cubre el juego base. — Consecuencia: un mod que cambie el tipo no cambia lo que comprueba la generación. — Propuesta: deuda (disparador: antes de admitir mods que toquen `road_types`; la generación lee el tipo y se quita el bloque `dirt_road` de `limits.jsonc`).
2. Los ayudantes `Real` y `Factor` se repiten en `SubstrateBinding` y `RoadTypeBinding`. — Consecuencia: cada tabla nueva vuelve a copiarlos. — Propuesta: deuda (disparador: siguiente tabla con reales; refactor en commit aparte, sobre `SourceEntry`).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
