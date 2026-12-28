# Historia 088d3b3: Ctrl+Mayús+Z cancela el último encargo de terreno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1047-088d3b3
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r1035: recoge la fila pendiente «Deshacer con el teclado en la herramienta de terreno» de la épica)

## Contexto
La fila pendiente de la épica (previa r930-088e2) dejaba la tecla «con la 088d», y ninguna ficha del muro la tenía ni cabía en ellas sin pasar de 5 archivos. La cancelación ya existe (`TerrainToolFeed.Cancel`, historias [088e](historia-088e-cancelar-la-ultima-zanja.md) y 088e2, con su botón); falta la tecla.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 6 y 8. **Pruebas**: CA-25e, la parte de la herramienta de terreno.
**Ensamblados**: Game y `data/` · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] La asignación Ctrl+Mayús+Z del contexto `tools` se resuelve a su acción. Test antes, en `TerrainToolControlsDataTests`.
- [ ] CA-25e (terreno, en el juego): con la herramienta de terreno y su último encargo sin terminar, empezado o no, Ctrl+Mayús+Z envía su cancelación sin diálogo, con cualquier subherramienta.
- [ ] CA-25e (en el juego): con el encargo terminado, o sin ninguno, no se envía nada y el botón de cancelar se ve desactivado con su motivo, como hoy.
- [ ] Con un diálogo abierto, con el foco en un campo de texto o con otra herramienta abierta, la tecla no cancela el encargo de terreno.

## Archivos
Producción: 2 (≤ 5), contados contra `main` (`996d3f915`).
- data/game/controls/controls.jsonc (la acción y su asignación)
- src/Game/Tools/TerrainToolNode.cs (llama a `Feed.Cancel()`; antes de la condición `Keys.Listens`, que depende de la subherramienta)

## Fuera de alcance
Ctrl+Mayús+Z en la herramienta de caminos (la otra parte de CA-25e).

## Dependencias
- Depende de: [088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) (mismo archivo, `TerrainToolNode.cs`).
- En serie con la 092 (`TerrainToolNode.cs`).

## Evidencias
**Tipo**: Integración · **Exigido**: test antes de la asignación y prueba en el juego con el MCP.
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainToolControlsDataTests" -m:1`; 6 fallan, 16 pasan):
`BaseData_TerrainProfiles_CtrlShiftZCancelsTheLastOrder` (los 6 perfiles de terreno) → `Assert.True() Failure — Expected: True, Actual: False` (la combinación no resolvía a ninguna acción).

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado.
