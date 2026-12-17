# Historia 028b: Colores por sustrato: pintar el terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida (2026-12-17) en 028b-1 y 028b-2; no se ejecuta, este archivo queda como índice
> **Capa**: Presentación
> **Tipo**: Visual
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)

## Por qué se partió
Contra `main` (2026-12-17) salen 7 archivos de producción y la ficha contaba 5: faltaban `ITerrainColourTarget.cs` (pintar la réplica entera en `Build`, punto 1 de la revisión de la 028a) y `TerrainRenderGrid.cs` (el color del margen de 48 celdas de D125).

## En qué se partió
| Parte | Criterios | Archivos de producción |
|---|---|---|
| [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md) Puerto, rejilla y adaptador | la lógica de CA-H028b-3 y 5 | `ITerrainColourTarget.cs`, `TerrainRenderGrid.cs`, `Terrain3DView.cs`, `TerrainBuildSource.cs` (4) |
| [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) Colores en el valle | CA-H028b-1 a 7, en pantalla | `TerrainUploader.cs`, `terrain_surface.gdshader`, `ValleyView.cs` (3) |

No se implementa nada desde esta ficha.
