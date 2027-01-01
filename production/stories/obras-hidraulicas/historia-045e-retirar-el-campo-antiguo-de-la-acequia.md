# Historia 045e: Retirar el campo antiguo de la acequia

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (045d; contar archivos)
> **Capa**: Presentación · **Tipo**: Lógica (refactor) · **Estimación**: S
> **Origen**: partición de la [045](historia-045-el-terreno-talla-acequias-estrechas.md) (2027-01-01)
> **ADR**: ADR-0017 (aprobado), D5 y nota del 2027-01-01
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Criterios de aceptación
- [ ] El juego usa solo el campo nuevo: `DitchField` y la subida antigua de acequias desaparecen, sin código duplicado.
- [ ] `ditch_bank_slope_ratio` y `ditch_ray_advance_max_mm` salen de los datos, con la migración del esquema.
- [ ] 0 píxeles distintos.

## Archivos (por contar: previsiblemente más de 5, se parte)
Código: `DitchField.cs`, `DugTileTextures.cs`, `TerrainBuildSource.cs`, `Trial/DitchWaterTrial.cs`, `DitchWaterRibbon.cs` (usa la pendiente). Datos: `terrain_view.jsonc`, su esquema, `DitchView.cs`, `TerrainViewBinding.cs`.

## Dependencias
- Depende de: 045d.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
