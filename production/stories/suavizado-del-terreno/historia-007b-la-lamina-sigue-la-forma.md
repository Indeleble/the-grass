# Historia 007b: La lámina de agua sigue la forma

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Rama**: `sesion/r1101-zanjas-en-el-valle` · **Última actualización**: 2026-12-29
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 7.

Segunda mitad de la 007, partida al pasar de 6 archivos.

## Criterios de aceptación
- [ ] La lámina de agua se recorta contra la forma dibujada: el agua no sale por fuera ni deja huecos en el borde.
- [ ] Sin zanjas con forma, el agua se dibuja como hoy.
- [ ] Capturas revisadas por el usuario.

## Archivos (6)
`dug_field.gdshaderinc` (nuevo) y `terrain_surface.gdshader` (refactor: el campo pasa a un fichero común), `water_surface.gdshader`, `WaterSurfaceView`, `Terrain3DView`, `ValleyView`.

## Dependencias
007.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
