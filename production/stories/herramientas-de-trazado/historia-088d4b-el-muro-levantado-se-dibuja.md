# Historia 088d4b: El muro levantado se dibuja

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Rama**: sesion/r1062-088d4b
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r1035: la 088d3b se parte; antes, r796: parte 2 de la 088d4)

## Contexto
Decisión del usuario (2026-12-25): el muro construido se dibuja igual que el alzado previo ([088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) y [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md)), pero sólido.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23 · **ADR**: ADR-0029 (aprobado) · **APIs de Godot**: `ArrayMesh`, `MeshInstance3D`

## Criterios de aceptación
- [ ] Tras terminar el muro se ve sobre la línea dibujada, sólido, de su coronación recta hasta el suelo y sin huecos debajo, y sigue viéndose al cambiar de herramienta o sin ninguna. Los recorridos de la [088d4](historia-088d4-el-muro-levantado-se-ve.md) se muestrean con la misma función de `WallProfile` y el mismo suelo que el alzado previo: no hay una segunda geometría.
- [ ] Al demolerlo desaparece.
- [ ] La malla se rehace cuando cambian los muros publicados o el relieve de un chunk bajo ellos o contiguo (`ViewMirror.ChunkApplied` con la capa `relief.Id`, como en la [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md)), como mucho una vez por fotograma, y no en otro caso.
- [ ] En el juego: con un muro levantado en ladera, excavar a su lado hasta la cota de su base (lo admite D94) no deja hueco bajo él.
- [ ] Captura (la revisa el usuario), semilla anotada: el mismo muro antes de confirmar (alzado translúcido) y ya levantado (sólido), y uno en oblicuo. Qué debe mirar: ¿es el mismo muro, apoya en el suelo y el agua queda detrás?

## Archivos (3)
`src/Game/Tools/BuiltWallsNode.cs` (nuevo), `src/Game/Tools/WallRibbon.cs` (material sólido), `src/Game/Valley/ValleyView.cs` (composición: crea `BuiltWalls` y lo pasa en `ValleyConsumers.Walls`).

## Dependencias
[088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md) (`WallProfile` y su muestreo), [088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) (la malla `WallRibbon`), [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md) (Muro encendido, para construirlo en la captura) y [088d4](historia-088d4-el-muro-levantado-se-ve.md) (los recorridos).
**Series por archivo (cruce r796, al día el 2026-12-27, con las fichas sin cerrar)**: `ValleyView.cs`: caminos 038, herramientas 020 y 048, obras-hidráulicas 016 y 017, render 020b, vegetación 019 y herramientas 088d3b2 (la 032b ya está integrada); `WallRibbon.cs`: 088d3b1.

## Evidencias
**Tipo**: Visual · **Exigido**: captura revisada por el usuario.
**Fallo inicial** (lo decidible sin Godot): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~BuiltWallSight" -m:1` → `Con error: 16, Superado: 0`; todos con `System.NotImplementedException` en `BuiltWallSight.TakeDrawing` (p. ej. `TakeDrawing_AWallOnASlope_IsTheProfileOfItsLineWithTheFootSunk`).
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
