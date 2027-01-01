# Historia 088d3b3: Ctrl+Mayús+Z cancela el último encargo de terreno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1047-088d3b3
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-28 (r1047: implementada; quedan las pruebas en el juego)

## Contexto
La fila pendiente de la épica (previa r930-088e2) dejaba la tecla «con la 088d», y ninguna ficha del muro la tenía ni cabía en ellas sin pasar de 5 archivos. La cancelación ya existe (`TerrainToolFeed.Cancel`, historias [088e](historia-088e-cancelar-la-ultima-zanja.md) y 088e2, con su botón); falta la tecla.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 6 y 8. **Pruebas**: CA-25e, la parte de la herramienta de terreno.
**Ensamblados**: Game y `data/` · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [x] La asignación Ctrl+Mayús+Z del contexto `tools` se resuelve a su acción. Test antes, en `TerrainToolControlsDataTests` (`BaseData_TerrainProfiles_CtrlShiftZCancelsTheLastOrder`).
- [ ] CA-25e (terreno, en el juego): con la herramienta de terreno y su último encargo sin terminar, empezado o no, Ctrl+Mayús+Z envía su cancelación sin diálogo, con cualquier subherramienta.
- [ ] CA-25e (en el juego): con el encargo terminado, o sin ninguno, no se envía nada y el botón de cancelar se ve desactivado con su motivo, como hoy.
- [ ] Con un diálogo abierto, con el foco en un campo de texto o con otra herramienta abierta, la tecla no cancela el encargo de terreno.

## Archivos
Producción: 3 (≤ 5), más el glosario.
- data/game/controls/controls.jsonc (la acción `cancel_last_order`, su asignación y el contexto `tools` en todos los perfiles de terreno)
- src/Game/Tools/TerrainToolNode.cs (llama a `Feed.Cancel()`; la condición `Keys.Listens`, que depende de la subherramienta, ya no la frena)
- src/Game/Tools/TerrainToolSetup.cs (comentarios que hablaban solo de altura y ancho)
- docs/20-arquitectura/glosario-de-identificadores.md (`cancel_last_order`)

## Fuera de alcance
Ctrl+Mayús+Z en la herramienta de caminos (la otra parte de CA-25e).

## Dependencias
- Depende de: [088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) (mismo archivo, `TerrainToolNode.cs`).
- En serie con la 092 (`TerrainToolNode.cs`).

## Evidencias
**Tipo**: Integración · **Exigido**: test antes de la asignación y prueba en el juego con el MCP.
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainToolControlsDataTests" -m:1`; 6 fallan, 16 pasan):
`BaseData_TerrainProfiles_CtrlShiftZCancelsTheLastOrder` (los 6 perfiles de terreno) → `Assert.True() Failure — Expected: True, Actual: False` (la combinación no resolvía a ninguna acción).

**Verde final** (`d0b2c7ec1`): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3341 pasan, Simulation 11052 pasan y 1 omitida, 0 fallan. Sin lentas ni hash (`data/game/controls/**` es presentación).

**Pendiente en el juego (para la principal, con el MCP de Godot):**
1. Partida nueva, T, subherramienta Excavar, sin ningún encargo: Ctrl+Mayús+Z no envía nada y el botón de cancelar se ve desactivado con su motivo.
2. Dibujar una zanja y confirmar; antes de que termine, Ctrl+Mayús+Z: se cancela sin diálogo y el botón queda desactivado.
3. Lo mismo dejando que el encargo haya empezado, y otra vez con Rellenar. Con un encargo de excavar pendiente y Rellenar abierta, también se cancela. (Muro aún no se puede elegir: 088d3b2.)
4. Dejar terminar un encargo: Ctrl+Mayús+Z no envía nada; botón desactivado con su motivo.
5. Con un encargo sin terminar y un plano nuevo, pulsar «Descartar» y, con el diálogo abierto, Ctrl+Mayús+Z: el encargo sigue.
6. Con un encargo sin terminar, C (caminos) y Ctrl+Mayús+Z; volver con T: el encargo sigue y el botón está activo.
7. Foco en un campo de texto: hoy la herramienta de terreno no tiene ninguno; la guarda es la de las demás teclas (`TextFieldHasFocus`).

## Revisión de código
Autorrevisión de `d0b2c7ec1` (no sustituye la revisión independiente previa a integrar). Sin defectos encontrados.
- La cancelación reutiliza `TerrainToolFeed.Cancel`, que ya ignora la tecla con la herramienta cerrada o sin nada cancelable; sin reglas nuevas en Game.
- Diálogo y campo de texto se comprueban antes de resolver; la rueda sigue sin acumular muescas cuando la subherramienta no escucha.
- El encaminado en `TerrainToolNode` no tiene test unitario (nodo de Godot): lo cubren las pruebas en el juego de arriba.

**Decisiones propias**
- Id de la acción: `cancel_last_order`, sin «terrain», para que la parte de caminos de CA-25e pueda usarla.
- `terrain_level`, `terrain_sloped_plane` y `terrain_terrace` ganan el contexto `tools` para cumplir «con cualquier subherramienta» cuando se puedan elegir.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
