# Historia 005: Datos de aspecto de lo excavado

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Datos · **Estimación**: S
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila T5 del Destino.

## Criterios de aceptación
- [x] `data/game/terrain_view` define, con su esquema: talud (1:1), pie hacia dentro (0,3 m), muestra del campo (0,5 m), margen (6 m), pasos máximos de rayo (32; eran 12 hasta el hallazgo M1 de la previa), radio de relleno (8 casillas) y trozos de relleno por llamada. Test antes. (`TerrainViewDugTests`)
- [x] La vista los lee tipados (`TerrainView.Dug`; la 006 los pasa a `DugFieldSettings` y `UndugGround`); un valor fuera de rango falla al arrancar. (`Load_DugValueOutOfRange_IsRejectedNamingIt`)

## Archivos (3)
`terrain_view.jsonc`, `terrain_view.schema.json`, `TerrainViewBinding`

## Dependencias
003 y 004.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainViewDugTests" -m:1`, con `TerrainView.Dug` sin rellenar y los datos sin tocar):
- `BaseData_TerrainView_HasTheLookOfWhatIsDug`: `Assert.Equal() Failure: Values differ … Expected: DugView { FieldCellMm = 500, FieldMarginMm = 6000, … } Actual: null`
- `Load_DugValueThatIsMissing_IsRejectedNamingIt(name: "dug_ray_steps_max")`: `Assert.Throws() Failure: No exception was thrown. Expected: typeof(TheGrass.Content.ContentLoadException)`

**Verde final**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainView" -m:1`: 117 superadas, 0 con error. Solo cambian datos de presentación: sin lentas de `SimCli`/`Session` ni hash.

## Archivos
`data/game/terrain_view/terrain_view.jsonc` y `.schema.json` (versión 5), `src/Content/TerrainViewBinding.cs` (registro `DugView` y migración 4→5); tests `TerrainViewDugTests` y `TerrainViewFootbridgeTests`.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Trozos de relleno por llamada: 4 (el spike midió 0,06 ms de mediana y 0,10 de máximo por trozo).
- [PREGUNTA: aplicada la recomendada] La ficha no los listaba y la 006 los necesita, así que van aquí para no subir dos veces la versión del esquema: teselas subidas por fotograma (2), teselas residentes (512 desde la 006: cada capa son dos floats de 65×65, 34 KB, y 512 son 17 MB, como los caminos) y color de talud y fondo (`#5c4a33`, el del spike).
- 32 pasos de rayo en el dato base y en la migración 4→5: con el avance limitado a 1 m, 12 dejaban cortos hasta el 18 % de los rayos (previa r1098, M1).
- Nombres: el talud es `dug_bank_slope_ratio` (subida por unidad de avance; 1 = 1:1).

## Revisión de código
Autorrevisión de la sesión (falta la independiente antes de integrar): sin valores de diseño en el código salvo los congelados de la migración, como las versiones 2 a 4; sin hallazgos.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
