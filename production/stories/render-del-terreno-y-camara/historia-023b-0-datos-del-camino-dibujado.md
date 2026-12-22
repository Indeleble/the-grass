# Historia 023b-0: Datos del camino dibujado

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso (2026-12-22, sesión r632-023b0; Lista desde la r623, 3 archivos de producción contados contra `main` en `74c2833c` y recontados en `6a228556`: siguen 3)
> **Capa**: Presentación (datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r632-023b0
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 0 de 3 de la [023b](historia-023b-sombreador-de-caminos.md). Deja en `data/game/terrain_view/` los valores que la 023b-1 y la 023b-2 leen, y retira los que la decisión del usuario del 2026-12-18 (camino en obras = fantasma del terminado, CA-H023b-3) deja sin uso.

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D7; ADR-0007 (estado: aprobado), D11 (datos de presentación fuera del hash)
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Content
**Reglas del manifiesto (esta capa)**:
- Obligatorio: unidad en el nombre; esquema con versión; migración anotada si cambia el esquema.
- Prohibido: valores de diseño en el código.

## Criterios de aceptación
- [ ] CA-H023b0-1: `terrain_view.jsonc` tiene `road_tiles_resident_max` (entero entre 1 y 2047: la indirección de la 023b-1 guarda `capa + 1` en un canal de 16 bits flotante, exacto hasta 2048; valor propuesto 1024 `[PREGUNTA: aplicada la recomendada: 1024 capas de 65 × 65 × 4 B ≈ 17 MB de vídeo; la 023b-1 anota si hace falta otro]`), `road_in_works_fill_opacity_fraction` = 0,35, `road_in_works_edge_opacity_fraction` = 0,75 y `road_edge_shade_fraction` = 0,75 (números entre 0 y 1 en el esquema), y `TerrainViewBinding` los entrega en `TerrainView`. Test en `TerrainViewDataTests` escrito antes: con los datos base, los cuatro valores llegan; aserción que falla hoy: la propiedad no existe o vale 0.
- [ ] CA-H023b0-1b (aspecto C aprobado, K8; CA-H023b-11): tres valores del borde irregular y de la textura de tierra, tomados del sombreador del prototipo `prototypes/geometria-uniones/godot/camino.gdshader`: `road_edge_noise_mm` = 120 (amplitud del borde irregular; `ruido_borde` 0,12 m), `road_noise_wavelength_mm` = 600 (escala del ruido; el prototipo usaba frecuencias de 1,7 y 5,3 por metro) y `road_surface_variation_fraction` = 0,2 (variación del tono de la tierra; `0.9 + 0.2 · ruido`). Llegan a `TerrainView` (mismo test que CA-H023b0-1). `[PREGUNTA: aplicada la recomendada: los valores del prototipo que el usuario aprobó, ajustables tras la captura de la 023b-2]`
- [ ] CA-H023b0-2: `road_pattern_step_mm` y `road_in_works_colour` desaparecen del archivo, del esquema y de `TerrainView`. El esquema sube a `schema_version` 2 con su migración: un archivo de versión 1 (con las dos claves, como el de un mod de hoy) se carga, se migra sin ellas y da los valores nuevos por defecto de la migración `[PREGUNTA: aplicada la recomendada: la migración añade los siete valores nuevos con los de base]`. Test: carga de un `terrain_view` de versión 1 → sin error y con los valores esperados.
- [ ] CA-H023b0-3: un valor fuera de rango (`road_tiles_resident_max` = 0, una fracción 1,5) lo rechaza la validación al arrancar con su nombre en el error (test).
- [ ] CA-H023b0-4: el comentario de `terrain_view.jsonc` sobre los caminos describe lo que queda (color del construido, ancho del borde, fracciones de la obra, tope de capas residentes, tope por fotograma), sin la trama.
- [ ] CA-H023b0-5: el informe de la historia anota el cambio de esquema y su migración (regla de `data.md`). El hash de la partida no cambia (datos de presentación: ADR-0007 D11); se comprueba con el punto del día 1 12:00 de SimCli (`b8dd4e089ab7259d`).

## Notas de implementación
- `_fraction` es adimensional: cumple «unidad en el nombre» de `data.md` como la usa el resto de `data/` `[PREGUNTA: aplicada la recomendada: sufijo `_fraction`, como proponía la 023b]`.
- Las tres fracciones de la obra las decidió el usuario el 2026-12-18 (CA-H023b-3) y los tres del borde salen del prototipo que aprobó (K8); son de aspecto, no de balance: no piden revisión del systems-designer.
- Ninguna tabla declara aún una migración real (todas son `new SchemaMigrations(1)`): esta es la primera. Se usa `SchemaMigrations(2)` con `Register(1, step)` (`src/Content/SchemaMigrations.cs:23`), sin archivo nuevo, y el test de CA-H023b0-2 es el primero que ejercita una migración real en una tabla de presentación.

## Fuera de alcance
- Leer los valores en el motor (023b-1 y 023b-2).

## Archivos
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs

3 archivos de producción. Test: tests/Simulation.Tests/Content/TerrainViewDataTests.cs. Si cambia `data/`, pasar también las lentas de `Content`, `Session` y `SimCli` (`sesiones.md`).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainViewDataTests" -m:1`, con las firmas nuevas de `TerrainView` y el binding entregando 0 → 43 fallan, 6 pasan, de 49.
- `BaseData_TerrainView_HasTheRoadDrawing` y `Load_VersionOne_IsMigratedWithTheNewRoadValuesOfTheBaseGame`: `Assert.Equal() Failure: Values differ · Expected: 1024 · Actual: 0` (`RoadTilesResidentMax` no se lee).
- Las de rechazo por nombre (`Load_RoadValueOutOfItsRange_…`, `Load_RoadNumberThatIsNotPositive_…`, `Load_CapThatIsNotPositive_…`): `Assert.Equal() Failure: Strings differ · Expected: "road_tiles_resident_max" · Actual: "schema_version"`, y las de ausencia o claves retiradas: `Assert.Contains() Failure … "'schema_version' 2 is newer than the"…` (el esquema aún es la versión 1).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna (015b Hecha).
- Desbloquea: [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) y [023b-2](historia-023b-2-caminos-en-el-sombreador.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación, fuera del hash; basta el punto del día 1.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
