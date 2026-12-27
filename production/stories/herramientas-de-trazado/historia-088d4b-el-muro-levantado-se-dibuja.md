# Historia 088d4b: El muro levantado se dibuja

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Bloqueada (espera a la 088d3b y a la 088d4)
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r796: parte 2 de la 088d4)

## Contexto
Decisión del usuario (2026-12-25): el muro construido se dibuja igual que el alzado previo de la [088d3b](historia-088d3b-muro-libre-en-el-valle.md), pero sólido.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23 · **ADR**: ADR-0029 (aprobado) · **APIs de Godot**: `ArrayMesh`, `MeshInstance3D`

## Criterios de aceptación
- [ ] Tras terminar el muro se ve sobre la línea dibujada, sólido, de su coronación recta hasta el suelo y sin huecos debajo, y sigue viéndose al cambiar de herramienta o sin ninguna. Los recorridos de la [088d4](historia-088d4-el-muro-levantado-se-ve.md) se muestrean con la misma función de `WallProfile` y el mismo suelo que el alzado previo: no hay una segunda geometría.
- [ ] Al demolerlo desaparece.
- [ ] La malla solo se rehace cuando cambian los muros publicados.
- [ ] Captura (la revisa el usuario), semilla anotada: el mismo muro antes de confirmar (alzado translúcido) y ya levantado (sólido), y uno en oblicuo. Qué debe mirar: ¿es el mismo muro, apoya en el suelo y el agua queda detrás?

## Archivos (3)
`src/Game/Tools/BuiltWallsNode.cs` (nuevo), `src/Game/Tools/WallRibbon.cs` (material sólido), `src/Game/Valley/ValleyView.cs` (composición; si la 097 la deja en `ValleyTools.cs`, ese).

## Dependencias
[088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md) (`WallProfile` y su muestreo), [088d3b](historia-088d3b-muro-libre-en-el-valle.md) (la malla `WallRibbon`) y [088d4](historia-088d4-el-muro-levantado-se-ve.md) (los recorridos). En serie con render 023b-2, 023c y 041 (`ValleyView.cs`).
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `ValleyView.cs`: caminos 038, herramientas 020, 048, 091, 097, 098 y 100, obras-hidráulicas 016 y 017, render 020b, 023b-2, 023c y 041, y vegetación 019 y 032b; `ValleyTools.cs`: 088d3b y 097; `WallRibbon.cs`: 088d3b. La 097 dejó el `ValleyTerrainFeed` en `ValleyView.cs`.

## Evidencias
**Tipo**: Visual · **Exigido**: captura revisada por el usuario.
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
