# Historia 088d3b1: El alzado de la presa, montado en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Visual (la captura se toma en la [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md))
> **Estimación**: M
> **Rama**: sesion/r1037-088d3b1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r1035: parte 1 de 2 de la [088d3b](historia-088d3b-muro-libre-en-el-valle.md))

## Contexto
Decisión del usuario (2026-12-24): «mantenga la altura inicial y siempre bajar hasta el suelo. Que sea sencillo al jugador y entender a primera vista como va a funcionar la presa». El perfil, las teclas y el material llegan de la [088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md). Aquí se monta el dibujo en el valle **con el botón Muro todavía apagado** (`ToolSelector.NotMadeYet`); lo enciende la 088d3b2, que comprueba todo en el juego.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23. **Requisitos**: TR-terra-011, TR-trazado-010.
**Ensamblados**: Game · **APIs de Godot**: `ImmediateMesh`, `MeshInstance3D`

## Criterios de aceptación
- [x] CA-H088d3-1 (la malla): `WallRibbon` recibe los tramos de `WallStation` de `WallProfile` y su material, sin calcular geometría de muro propia; la [088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md) la reutiliza.
- [x] CA-H088d3-2 (el montaje): `TerrainToolNode` dibuja en dos mallas translúcidas lo colocado (`TakeDrawing()`) y el fantasma (`TakeGhost(cursor)`), y pasa a `WallSight.ShowResult` cada respuesta nueva de la previsualización.
- [x] CA-H088d3-3 (el color): cada paño se pinta con el material de la clase que trae su `WallSpan`; con el plano de otra herramienta abierta (`IsPending`), tenue.
- [x] CA-H088d3-5 (el código): Muro entra en el `DrawingTarget` del nodo.
- [ ] El botón Muro sigue apagado. En el juego (MCP), excavar y rellenar se comportan como antes y no sale ningún error en la salida.

## Lo que el montaje debe llamar
- `WallSight.ShowResult(result)` cuando cambie la respuesta de la previsualización, como `TrenchSight`.
- Cada fotograma, `TakeDrawing()` (los trazos colocados) y `TakeGhost(cursor)` (el tramo hasta el cursor). Cada uno da `null` si lo suyo no ha cambiado y un alzado vacío cuando hay que borrarlo: son dos mallas, y la del fantasma se distingue de lo colocado.
- `WallGround(CellHeightAt, DrawnHeightAt)`: el primero se pregunta en el centro de la celda, así que los dos pueden ser `TerrainHeightSampler.HeightAt`.
- `BaseGameContent.ToolWall` da índice y altura máxima para `WallLimits`.

## Archivos
Producción: 5 (≤ 5), recontados contra `main` (`ac46b58c3`): los 4 previstos y `src/Game/Tools/WallPlanDrawing.cs` (las dos mallas y sus materiales), aparte para que `WallRibbon` sirva tal cual a la 088d4b y `TerrainToolNode` no pase de unas 300 líneas.
- src/Game/Tools/WallRibbon.cs (nuevo: la malla del alzado; usa los materiales de `PlanMaterials` sin cambiarlos)
- src/Game/Tools/TerrainToolNode.cs (las dos mallas, `ShowResult` y Muro en el `DrawingTarget`)
- src/Game/Tools/TerrainToolSetup.cs (entrega el `WallSight`)
- src/Game/Valley/ValleyTools.cs (monta `WallOptions` en `TerrainTool.Wall`, con el material de `BaseGameContent` y `height_step_m`, y el `WallSight` con su `WallGround`; lo da en `MountedTools` para la 088d3b2)

Un sexto archivo (por ejemplo, `PlanMaterials.cs` o un dato nuevo de aspecto): parar y consultar. Sin tests nuevos: es presentación pura.

## Fuera de alcance
Encender el botón, la señal de suelo cambiado (`ValleyView.cs`), la comprobación en el juego y la captura ([088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md)).

## Dependencias
- Depende de: [088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md) (integrada).
- En serie con la 092 (`TerrainToolNode.cs`) y la 088d4b (`WallRibbon.cs`).
- Desbloquea: 088d3b2.

## Evidencias
**Tipo**: Visual · **Exigido**: build sin warnings, tests en verde y el juego sin errores; la captura es de la 088d3b2.
**Capturas**: en la 088d3b2. Esta historia no se cierra antes que ella.
**Verde final** (2026-12-27, commit `5f68f65bb`): build con 0 avisos; rápidas en verde (Presentation 3285, Simulation 11037 y 1 omitido).
**Juego (Godot headless, no el MCP)**: arranca y libera la partida sin errores, con el único aviso del agua en CPU. Con Muro encendido en local y un plano sembrado desde el código (cambios temporales, revertidos y sin commit), la malla de lo colocado salió con 4 superficies y la del fantasma con 2, sin errores.
**Pendiente para la 088d3b2** (el MCP pide confirmación para arrancar el juego y sin usuario delante se cancela): ver el muro dibujado; jugar excavar y rellenar y comprobar que siguen como antes; mirar cómo se lee el alzado sobre la banda plana que `TrenchSight` ya dibuja para un plano de muro.

## Decisiones de la sesión
- [PREGUNTA: aplicada la recomendada] Los patrones del muro se ensanchan de lejos como los del resto del plano (historia 149b).
- [PREGUNTA: aplicada la recomendada] Cada paño lleva el borde de su clase en la coronación, el pie y los extremos; el fantasma sin clase, el borde tenue.

## Revisión de código
Repaso propio de la sesión que la escribió (no es la revisión independiente, que queda pendiente), commit `5f68f65bb`. Comprobado: `WallRibbon` no calcula geometría del muro, solo levanta la lámina entre las estaciones; agrupa por material, así que un muro largo no agota las superficies de la malla; lo colocado y el fantasma tienen materiales propios, para que atenuar un plano pendiente no deje tenue el fantasma siguiente; la malla solo se rehace cuando `WallSight` da algo; `Game` no añade reglas. Sin defectos abiertos conocidos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Sin tests nuevos: presentación pura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (En la 088d3b2.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
