# Historia 023b-0: Datos del camino dibujado

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-25)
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
- [x] CA-H023b0-1: `terrain_view.jsonc` tiene `road_tiles_resident_max` (entero entre 1 y 2047: la indirección de la 023b-1 guarda `capa + 1` en un canal de 16 bits flotante, exacto hasta 2048; valor propuesto 1024 `[PREGUNTA: aplicada la recomendada: 1024 capas de 65 × 65 × 4 B ≈ 17 MB de vídeo; la 023b-1 anota si hace falta otro]`), `road_in_works_fill_opacity_fraction` = 0,35, `road_in_works_edge_opacity_fraction` = 0,75 y `road_edge_shade_fraction` = 0,75 (números entre 0 y 1 en el esquema), y `TerrainViewBinding` los entrega en `TerrainView`. Test en `TerrainViewDataTests` escrito antes: con los datos base, los cuatro valores llegan; aserción que falla hoy: la propiedad no existe o vale 0.
- [x] CA-H023b0-1b (aspecto C aprobado, K8; CA-H023b-11): tres valores del borde irregular y de la textura de tierra, tomados del sombreador del prototipo `prototypes/geometria-uniones/godot/camino.gdshader`: `road_edge_noise_mm` = 120 (amplitud del borde irregular; `ruido_borde` 0,12 m), `road_noise_wavelength_mm` = 600 (escala del ruido; el prototipo usaba frecuencias de 1,7 y 5,3 por metro) y `road_surface_variation_fraction` = 0,2 (variación del tono de la tierra; `0.9 + 0.2 · ruido`). Llegan a `TerrainView` (mismo test que CA-H023b0-1). `[PREGUNTA: aplicada la recomendada: los valores del prototipo que el usuario aprobó, ajustables tras la captura de la 023b-2]`
- [x] CA-H023b0-2: `road_pattern_step_mm` y `road_in_works_colour` desaparecen del archivo, del esquema y de `TerrainView`. El esquema sube a `schema_version` 2 con su migración: un archivo completo de versión 1 (con las dos claves, como el de base antes de esta historia) se carga, se migra sin ellas y da los valores nuevos por defecto de la migración `[PREGUNTA: aplicada la recomendada: la migración añade los siete valores nuevos con los de base]`. Test: carga de un `terrain_view` de versión 1 → sin error y con los valores esperados. Los mods no traen archivos: traen cambios `add`/`replace`/`patch` sin `schema_version` (ADR-0007 D5), que se validan contra el esquema actual y no se migran; un `patch` con `road_in_works_colour` deja fuera el mod nombrando la clave (test). `[PREGUNTA: ¿deben migrarse también los cambios de los mods? Es diseño de ADR-0007, no de esta historia; hoy se rechazan con error, sin corromper nada]`
- [x] CA-H023b0-3: un valor fuera de rango (`road_tiles_resident_max` = 0, una fracción 1,5) lo rechaza la validación al arrancar con su nombre en el error (test).
- [x] CA-H023b0-4: el comentario de `terrain_view.jsonc` sobre los caminos describe lo que queda (color del construido, ancho del borde, fracciones de la obra, tope de capas residentes, tope por fotograma), sin la trama.
- [x] CA-H023b0-5: el informe de la historia anota el cambio de esquema y su migración (regla de `data.md`). El hash de la partida no cambia (datos de presentación: ADR-0007 D11); se comprueba con el punto del día 1 12:00 de SimCli (`b8dd4e089ab7259d`).

Cobertura (`tests/Simulation.Tests/Content/TerrainViewDataTests.cs`): CA-1 y CA-1b `BaseData_TerrainView_HasTheRoadDrawing` (y los de ausencia y no positivos); CA-2 `Load_VersionOne_IsMigratedWithTheNewRoadValuesOfTheBaseGame`, `Load_RemovedRoadValueInVersionTwo_IsRejectedNamingIt`, `Load_VersionOneWithAnEntryThatIsNotAnObject_IsRejectedNamingTheType`, `Load_VersionOneWhoseListIsNotAList_IsRejectedNamingTheType` y `LoadWithMods_PatchWithTheRemovedColourInWorks_LeavesTheModOutNamingIt`; CA-3 `Load_RoadValueOutOfItsRange_IsRejectedNamingIt` (2048, 1,5, −0,1) y `Load_RoadValueAtTheBoundOfItsRange_IsAccepted` (1, 2047, 0, 1); CA-4 por lectura del archivo; CA-5 en la sección de evidencias.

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
**Verde final**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainViewDataTests" -m:1` → 50 de 50. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2213/2213, Simulation 9146 pasan, 1 omitido, 0 fallan. Lentas de Content, Session y SimCli (`Category=Slow`) → 438/438. `dotnet format --verify-no-changes` sin cambios; build sin warnings. SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d` (igual: datos de presentación fuera del hash). `tools/comprobar-premisas.ps1`: sin hallazgos. `tools/comprobar-deuda.ps1 -Rama`: solo deudas CARPETA de `src/Content`, ninguna con disparador cumplido por esta historia.
**Verde tras la revisión previa** (2026-12-22, tras `git merge main`): `TerrainViewDataTests` → 52 de 52; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2219/2219, Simulation 9148 pasan, 1 omitido, 0 fallan; `dotnet format --verify-no-changes` sin cambios. Sin cambio de `src/` ni `data/`: no se repiten las lentas ni el punto del día 1.

**Cambio de esquema (regla de `data.md`, CA-H023b0-5)**: `terrain_view.schema.json` pasa de `schema_version` 1 a 2. Quita `road_in_works_colour` y `road_pattern_step_mm`; añade `road_tiles_resident_max` (1-2047), las fracciones `road_in_works_fill_opacity_fraction`, `road_in_works_edge_opacity_fraction`, `road_edge_shade_fraction` y `road_surface_variation_fraction` (0-1), y `road_edge_noise_mm` y `road_noise_wavelength_mm` (≥ 1). Migración 1→2 en `TerrainViewBinding.Migrations()`: borra las dos claves y escribe los siete valores de base de la versión 2 (congelados en el código, para que la migración dé siempre lo mismo diga lo que diga `data/` después); lo que no tiene la forma de la versión 1 lo deja intacto para que la validación lo nombre. Es la primera migración real de una tabla del juego.

**Decisiones propias**:
- Las fracciones se entregan como `double` en `TerrainView` (las enteras siguen `int`); el motor las pasa a `float` al subirlas.
- Los siete valores que escribe la migración viven en `TerrainViewBinding.VersionTwoRoadValues`, con comentario: son la foto de la versión 2, no parámetros vivos (excepción técnica de «sin números de diseño», como pedía la recomendada de CA-H023b0-2).
- El tope 2047 de `road_tiles_resident_max` se explica con un `description` en el esquema.
- Desviación del ciclo: tras el primer verde se añadió un test (`Load_VersionOneWithoutItsList_…`, hoy `Load_VersionOneWithAnEntryThatIsNotAnObject_…`) y su arreglo (`fix`); su primera aserción era demasiado estricta (el cargador añade «the file was migrated from…» a los errores de un archivo migrado) y se corrigió en un commit `test` propio antes del `fix`.

## Revisión de código
Fecha: 2026-12-22 · Veredicto: APPROVED · Archivos: `src/Content/TerrainViewBinding.cs`, `data/game/terrain_view/terrain_view.{jsonc,schema.json}` · Autorrevisión de la sesión tras el filtro sin modelo (premisas sin hallazgos, rápidas y lentas en verde); falta la revisión previa independiente de la principal.
1. La migración se rompía con un archivo de versión 1 mal escrito (`AsObject` sobre un no objeto): el error salía como «migration failed» en vez de nombrar el campo — Consecuencia: un modder recibiría un error opaco — Propuesta: arreglado en `62c25e5e` (test `44a7c9e8`).
**Revisión previa independiente** (`previa-r632-023b0.md`, r637, CON DEFECTOS, 2 menores), cerrada en `5dfa6cb2` (solo tests y ficha, sin cambio de código):
2. La ficha y el test decían que se migra «el archivo de un mod de hoy», y los mods no se migran — Arreglo: texto corregido en CA-H023b0-2 y en el test, y test nuevo `LoadWithMods_PatchWithTheRemovedColourInWorks_LeavesTheModOutNamingIt` que fija el rechazo con la clave en el error. La migración de los cambios de mods queda como `[PREGUNTA]` de ADR-0007.
3. `Load_VersionOneWithoutItsList_…` no probaba la rama `tree[Name] as JsonArray ?? []` — Arreglo: renombrado a `Load_VersionOneWithAnEntryThatIsNotAnObject_…` y caso nuevo `Load_VersionOneWhoseListIsNotAList_IsRejectedNamingTheType` (`"terrain_view": {}`). Los tres tests pasan de entrada (fijan lo que ya hay); se comprobó que el caso `{}` falla con la regresión que describe el revisor (`AsArray()`): `Assert.Contains() Failure · String: "the migration from 'schema_version' 1 failed at st"··· · Not found: ""array""`, y se deshizo.
Sin más hallazgos con consecuencia: ADR-0007 D11 (fuera del hash, comprobado con el punto del día 1) y ADR-0017 D3/D7 cumplidos; test antes que implementación en el historial.

## Dependencias
- Depende de: Ninguna (015b Hecha).
- Desbloquea: [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) y [023b-2](historia-023b-2-caminos-en-el-sombreador.md).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación, fuera del hash; basta el punto del día 1.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
