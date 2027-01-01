# Historia 057: El lado del trozo de mapa, en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A6)
> **Estado**: Bloqueada (024 de geometría compartida y 040)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: el lado de un trozo (16 celdas) está escrito en `ChunkRelief.cs:63`, `GpuChannelRecords.cs:59`, `SaveHeaderCodec.cs:30`, `ValleyTerrainFeed.cs:80` y `Terrain3DView.cs:22`. El lado de la celda (2000 mm) ya lo arregla geometria-compartida 024.
**Qué hace**: `GridResolve.ChunkSideCells`, junto a `CellSizeMm`, y los demás lo toman de ahí.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0008 D1 (aprobado) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H057-1: los cuatro archivos de abajo no escriben el 16; `ChunkDeltaSet.ValuesPerChunk` (256) lleva un test que lo ata al lado.
- [ ] CA-H057-2: no aparece ningún cruce nuevo entre carpetas: todos pueden usar ya `Geometry`, la de más abajo.
- [ ] CA-H057-3: la cabecera del guardado sigue teniendo los mismos bytes.
- [ ] CA-H057-4: sin cambio de comportamiento: batería rápida en verde sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/Geometry/GridResolve.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/Water/GpuChannelRecords.cs
- src/Simulation/Saving/SaveHeaderCodec.cs
- src/Presentation/View/ValleyTerrainFeed.cs

## Fuera de alcance
`Terrain3DView` (050) y los bancos de prueba (055). Hacer variable el lado.

## Dependencias
Depende de: geometria-compartida 024 (mismo sitio) y 040 (`GpuChannelRecords.cs`).
Desbloquea: 050.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
