# Historia 017b: Datos de aspecto de la acequia

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso (nota a ADR-0017 D5 aprobada el 2026-12-29)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1125-datos-aspecto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41 (parte de datos).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Content

### Qué hay hoy (leído en el código, `5ab0ee280`)
- `terrain_view` va por la versión 5, con claves `dug_*` para las zanjas de 2 m o más (muestra 500 mm, pie 300 mm, 32 pasos). `TerrainViewBinding.cs` tiene 295 líneas, junto al umbral de 300.

## Criterios de aceptación
- [ ] Versión 6 con las claves de la tabla, validadas en su rango. Test antes en `TerrainViewDugTests` o uno hermano (aserción que falla: la vista cargada no trae la muestra de 250 mm).
- [ ] Una muestra que no divide el trozo de 32 m se rechaza al cargar con el nombre del parámetro.
- [ ] Un archivo de versión 5 migra con esos mismos valores.
- [ ] El hash del contenido no cambia: es presentación.

| Clave | Valor | Origen |
|---|---|---|
| `ditch_bank_slope_ratio` | 2 (sube 2 por cada 1) | Capturas del prototipo `[PREGUNTA: aplicada la recomendada: talud casi vertical]` |
| `ditch_toe_inset_mm` | 150 | Con 0,3 m de hondo y talud 2, la boca mide el ancho del tipo |
| `ditch_field_cell_mm` | 250 | Con 500 la de 0,5 m sale a trozos; 125 no añade nada |
| `ditch_field_margin_mm` | 1000 | Propuesta: menos teselas que con los 6 m de las zanjas |
| `ditch_ray_steps_max` | 64 | Prototipo |
| `ditch_ray_advance_max_mm` | 100 | Prototipo |
| `ditch_tiles_per_frame_max` | 2 | Como las demás teselas |
| `ditch_tiles_resident_max` | 512 | Propuesta: 129² muestras de 8 B son 0,13 MB por tesela, **68 MB**; la 017i lo confirma |

El color es el de lo excavado (`dug_ground_colour`). La profundidad no va aquí: sale de la solera, y sus 0,3 m ya están en `ditch_types` `[PREGUNTA: aplicada la recomendada: se queda en 0,3 m]`.

## Archivos
Producción: 4 (≤ 5).
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs
- src/Content/DitchView.cs (nuevo: el registro y su lectura, para no engordar el anterior)

## Fuera de alcance
- Usar los valores (017c a 017e).

## Dependencias
- Depende de: la nota a ADR-0017 D5 (texto en la [017](historia-017-ver-la-acequia-y-su-agua.md)).
- Desbloquea: 017c y 017d.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Content.TerrainViewDitchTests"`, con `DitchView` y `TerrainView.Ditch` solo como firmas:
- `BaseData_…` y `Load_OlderVersion_…(5 y 6)`: `Expected: DitchView { FieldCellMm = 250, … } Actual: DitchView { FieldCellMm = 0, … }`.
- `Load_DitchValueOutOfRange_…` y `Load_SampleThatDoesNotDivideTheChunk_…`: `Assert.Throws() Failure: No exception was thrown`.
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
