# Historia 005: Datos de aspecto de lo excavado

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Datos · **Estimación**: S
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila T5 del Destino.

## Criterios de aceptación
- [ ] `data/game/terrain_view` define, con su esquema: talud (1:1), pie hacia dentro (0,3 m), muestra del campo (0,5 m), margen (6 m), pasos máximos de rayo (12), radio de relleno (8 casillas) y trozos de relleno por llamada. Test antes.
- [ ] La vista los lee tipados (`DugFieldSettings` y los parámetros de `UndugGround`); un valor fuera de rango falla al arrancar.

## Archivos (3)
`terrain_view.jsonc`, `terrain_view.schema.json`, `TerrainViewBinding`

## Dependencias
003 y 004.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
