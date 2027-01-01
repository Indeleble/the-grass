# Historia 050: En Game, el terreno no usa el valle

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A4, Game; Q-A6, `Terrain3DView`)
> **Estado**: Bloqueada (057)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `Valley` monta `Terrain`, y `Terrain3DView` y `TerrainGreeneryBinding` usan `Valley` por un solo tipo: `TerrainGreeneryLook`, declarado en `GreeneryLookConversion.cs:12`.
**Qué hace**: ese registro pasa a su archivo en `Terrain`. Además, `Terrain3DView` toma el lado del trozo del sitio único que crea la 057.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0008, ADR-0011 y ADR-0017 (aprobados) · **Ensamblado**: Game · **APIs de Godot**: las que ya usa

## Criterios de aceptación
- [ ] CA-H050-1: `src/Game/Terrain` no usa `TheGrass.Game.Valley`; el cruce se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H050-2: `Terrain3DView` no escribe el 16.
- [ ] CA-H050-3: sin cambio de comportamiento: batería rápida en verde sin tocar tests; el juego arranca y la hierba se ve igual en dos capturas del mismo sitio.
- [ ] CA-H050-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Game/`):
- Terrain/TerrainGreeneryLook.cs (nuevo)
- Terrain/Terrain3DView.cs
- Terrain/TerrainGreeneryBinding.cs
- Valley/GreeneryLookConversion.cs

## Fuera de alcance
Los bancos de prueba de `Terrain/Trial/` (055).

## Dependencias
Depende de: 057 (y de la 002, por la lista de cruces).

## Evidencias
**Exigido**: los tests existentes en verde y las dos capturas.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; CA-H050-3.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
