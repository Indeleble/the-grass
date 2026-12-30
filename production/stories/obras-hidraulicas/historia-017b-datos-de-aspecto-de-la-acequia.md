# Historia 017b: Datos de aspecto de la acequia

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2026-12-30)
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
- [x] Versión 7 (la 6 la ocupó render 046) con las claves de la tabla, validadas en su rango. `TerrainViewDitchTests`.
- [x] Una muestra que no divide el trozo de 32 m se rechaza al cargar con el nombre del parámetro. `Load_SampleThatDoesNotDivideTheChunk_IsRejectedNamingIt`
- [x] Un archivo de versión 5 (o 6) migra con esos mismos valores. `Load_OlderVersion_IsMigratedWithTheDitchLookOfTheBaseGame`
- [x] El hash del contenido no cambia: es presentación. `Load_DitchValueChangedInData_DoesNotChangeTheHashOfTheContent`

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
Producción: 6.
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs
- src/Content/DitchView.cs (nuevo: el registro y su lectura, para no engordar el anterior)
- src/Content/TerrainViewRules.cs
- src/Content/WaterCoreBinding.cs
Tests: `TerrainViewDitchTests.cs` (nuevo), `TerrainViewDataTests.cs`, `TerrainViewDugTests.cs`, `TerrainViewFootbridgeTests.cs`, `WaterCoreDataTests.cs`.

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
**Verde final** (2026-12-29):
- `dotnet build TheGrass.sln`: 0 avisos; `dotnet format --verify-no-changes` sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3.702 de Presentation y 11.612 de Simulation (1 omitido), 0 fallos.
- Lentas en Release: `Content` 381 de 381; `Session` y `SimCli` 68 de 69. `ADayOfTheGrass_InAGameOfFourKilometres_FitsItsTime` (presupuesto de tiempo) falló dos veces con otra sesión compilando (mediana 71,7 ms en la repetición) y pasó a la tercera (13,0 ms).
- SimCli `-c Release`, 8 hilos, `--seed 1 --days 1` con río: día 1 12:00 `53c88b320adbd892`, igual que la referencia.

**Capturas**: no aplica. Nada se dibuja todavía con estos valores (017c a 017e).

**Desviaciones y decisiones propias**:
- La versión nueva es la **7**, no la 6 (la 6 la ocupó render 046). Migran a ella las versiones 5 y 6.
- Seis archivos de producción, no cuatro: `TerrainViewRules.cs` (la regla de la muestra) y `WaterCoreBinding.cs` (`ChunkSide` pasa a `internal`). El lado del trozo sale de `water_core`, por lo que el cargador mínimo de `TerrainViewDataTests` lo incluye.
- La regla de la muestra vale también para `road_field_cell_mm` y `dug_field_cell_mm`: antes fallaban al crear las teselas, ya en la partida.
- Rangos `[PREGUNTA: aplicada la recomendada: los mismos que las claves `dug_*`]`: talud (0, 10], pie ≥ 0, muestra, margen, avance y teselas por fotograma ≥ 1, pasos 1 a 64, teselas residentes 1 a 2047.
- Deuda: **TD-422** (EXACTA por `WaterCoreBinding.cs`) se paga aquí: un presupuesto de GPU del agua mayor que el de tormenta se rechaza al cargar. Fallo inicial: `Load_ABudgetAboveThatOfAStorm_IsRejectedByName`, `Assert.Throws() Failure: No exception was thrown`. Los extremos de los dos presupuestos pasan a `Load_ABudgetNoHigherThanThatOfAStorm_IsAccepted`. `[PREGUNTA: aplicada la recomendada: entre los subpasos de activación y el mínimo no se añade regla; el solver admite cualquier pareja dentro de sus rangos]`. De las de carpeta (`src/Content`), ningún disparador cumplido.
- Tras TD-422: rápidas 3.702 y 11.616 (1 omitido) en verde y `Content` entero, con sus lentas, 2.342 de 2.342. No se repiten las lentas de `Session` y `SimCli` ni el hash: solo añade una comprobación de carga que los datos base cumplen.

## Revisión de código
Autorrevisión de la sesión sobre `main...02c444950` (con `tools/comprobar-antes-de-revisar.ps1` antes). **No sustituye a la revisión independiente** que exige `sesiones.md` antes de integrar (`src/Content`).
- Arquitectura, determinismo y datos: solo `Content`; sin Godot; los valores nuevos están en `data/` y los de la migración, congelados como los de versiones anteriores. El hash del contenido no cambia.
- TDD: cada cambio de comportamiento tiene su `test(...)` antes.
- Encontrado y arreglado: `using` sin uso y orden de miembros.
- Hallazgos abiertos de la autorrevisión: ninguno.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
