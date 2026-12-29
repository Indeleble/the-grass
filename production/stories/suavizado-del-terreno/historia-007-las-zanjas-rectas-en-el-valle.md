# Historia 007: Las zanjas rectas en el valle

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: L
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 7. Notas de las fichas 003, 004 y 006.

## Criterios de aceptación
- [ ] En el valle, una zanja nueva se ve con la forma dibujada: campo, suelo sin excavar (color y hierba) y teselas conectados a la partida. Test antes en lo que no es sombreador.
- [ ] La lámina de agua se recorta contra esa misma forma: el agua no sale por fuera ni deja huecos en el borde.
- [ ] Sin zanjas con forma, el valle se ve como hoy. Caminos y hierba junto a una zanja se ven bien.
- [ ] Rellenar o volver a cavar actualiza el dibujo; sin cambios no se recalcula ni se reserva.
- [ ] **Terreno ≤ 2 ms de GPU medido en el valle**; si no cabe, se informa con las medidas antes de buscar otra variante.
- [ ] Capturas revisadas por el usuario.

## Archivos (hasta 6)
`ValleyTerrainFeed`, `TerrainUploadPump`, `ValleyView`, `water_surface.gdshader`, `WaterSurfaceView`, `GreeneryFeed`. Si pasan de 6, se parte: primero el terreno, después el agua.

## Dependencias
006, 011 y 012.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
