# Historia 088d3b: La presa se entiende antes de confirmarla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Bloqueada (espera a la 088d3a)
> **Capa**: Presentación
> **Tipo**: UI (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r1016: parte 2 de 2 de la [088d3](historia-088d3-muro-libre-en-el-valle.md))

## Contexto
Decisión del usuario (2026-12-24): «mantenga la altura inicial y siempre bajar hasta el suelo. Que sea sencillo al jugador y entender a primera vista como va a funcionar la presa». La banda en el suelo de la zanja no enseña ni la coronación ni el hueco que tapa: hace falta ver el muro en alzado. El perfil, las teclas y el material llegan de la [088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md). Aquí se monta y, **en la misma historia**, se enciende el botón Muro: no se enciende antes de que se pueda usar.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23. **Requisitos**: TR-terra-011, TR-trazado-010.
**Ensamblados**: Game (y `ToolSelector` en Presentation) · **APIs de Godot**: `ArrayMesh`, `MeshInstance3D`

## Criterios de aceptación
- [ ] CA-H088d3-1 (la malla): `WallRibbon` recibe los tramos de `WallStation` de `WallProfile` y su material, sin calcular geometría de muro propia; la [088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md) la reutiliza.
- [ ] CA-H088d3-2: con Muro y antes de confirmar, se ve el muro translúcido en alzado, de la coronación recta hasta el suelo, sin huecos debajo, también con el tramo fantasma hasta el cursor. Junto al cursor, la altura. Si una obra cambia el terreno con el plano y el cursor quietos, el alzado se vuelve a medir: `ValleyView` llama a `WallSight.Refresh()` cuando `ViewMirror.ChunkApplied` trae la capa `relief.Id` (se comprueba en el juego).
- [ ] CA-H088d3-3: si el plano es No construible, el panel dice el motivo y el alzado sale con el color de no construible. Con `wall_too_high`, solo llevan ese color los paños que marca `WallProfile`, para que se vea cuál se pasa (D100).
- [ ] CA-H088d3-4 (en el juego): el botón Muro está encendido, AvPág y RePág cambian el alzado y la etiqueta, y la rueda de ancho no hace nada. Test antes: `ToolSelector` ya no da motivo de apagado para Muro.
- [ ] CA-H088d3-5: con un plano de la otra clase (088d2, CA-3), el clic no añade punto. La regla ya la da `ToolPlan`; aquí Muro entra en el `DrawingTarget` del nodo y se comprueba en el juego en los dos sentidos.
- [ ] Captura (la revisa el usuario), semilla anotada: el alzado sobre el cauce antes de confirmar, y el agua embalsada después. Qué debe mirar: ¿se entiende sin explicación hasta dónde llegará el agua y que el muro apoya en el suelo?

## Para la 088d3b (lo que el montaje debe llamar)
- `WallSight.ShowResult(result)` cuando cambie la respuesta de la previsualización, como `TrenchSight`.
- Cada fotograma, `TakeDrawing()` (los trazos colocados) y `TakeGhost(cursor)` (el tramo hasta el cursor). Cada uno da `null` si lo suyo no ha cambiado y un alzado vacío cuando hay que borrarlo: son dos mallas, y la del fantasma se distingue de lo colocado.
- `WallSight.Refresh()` cuando cambie el terreno publicado (una obra lo modifica con el plano y el cursor quietos); sin esa llamada el alzado conserva el suelo anterior. Quién y con qué señal: `ValleyView.Start`, que tiene la réplica (`mirror` y `relief`), se suscribe a `mirror.ChunkApplied` y llama cuando la capa es `relief.Id` (como hace `SkirtStaleness`; es la misma réplica de la que mide `WallGround`). `Refresh()` solo levanta dos marcas, así que puede llamarse una vez por chunk; el `WallSight` le llega en `MountedTools`. `TrenchSight.Refresh()` no sirve de modelo para la señal: `TerrainToolNode` solo lo llama al cambiar de idioma.
- `WallGround(CellHeightAt, DrawnHeightAt)`: el primero se pregunta en el centro de la celda, así que los dos pueden ser `TerrainHeightSampler.HeightAt`.
- `BaseGameContent.ToolWall` da índice y altura máxima para `WallLimits`.
- En la captura: al hacer clic, un paño demasiado alto del fantasma pasa a sin clase hasta que llega la respuesta.

## Archivos
Producción: 6 (el tope de `CLAUDE.md`; uno más que la práctica de épica de 5, por la señal de suelo cambiado, que solo se puede conectar donde vive la réplica), contados contra `sesion/r1010-088d2` (`32d7defdc`) más los de la 088d3a.
- src/Game/Tools/WallRibbon.cs (nuevo: la malla del alzado; usa los materiales de `PlanMaterials` sin cambiarlos)
- src/Game/Tools/TerrainToolNode.cs (Muro como destino del clic y alzado; las teclas y la etiqueta ya le llegan por `TerrainToolKeys` y `TrenchSight`)
- src/Game/Tools/TerrainToolSetup.cs (entrega el `WallSight`, que lleva las `WallOptions`)
- src/Game/Valley/ValleyTools.cs (monta `WallOptions` con el material de `BaseGameContent` y `height_step_m`, y el `WallSight` con el suelo de celda y el que se ve, CA-H088d3-1 de la 088d3a; lo entrega en `MountedTools`)
- src/Game/Valley/ValleyView.cs (llama a `WallSight.Refresh()` con la capa de relieve de `ChunkApplied`, CA-H088d3-2)
- src/Presentation/Tools/ToolSelector.cs (quita `Wall` de `NotMadeYet`)

Un séptimo archivo (por ejemplo, `PlanMaterials.cs` o un dato nuevo de aspecto): parar y consultar. Tests: `ToolSelectorTests.cs` y `ToolSelectorTextsTests.cs` (usa `SubTool.Wall` como ejemplo de subherramienta apagada: cambiarlo por otra que siga apagada, `Terrace`). El resto es presentación: se verifica con captura.

## Aviso
Hoy **el muro construido no se dibuja**: el terreno publicado es la superficie (`TerrainPublisher.cs:82`) y el muro es una elevación aparte que solo lee la altura efectiva (el agua sí lo nota). La captura posterior a confirmar solo enseña el agua hasta que exista la 088d4b.

## Dependencias
- Depende de: [088d3a](historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md). La 097 y la terraformación 050b, que la 088d3 pedía, ya están `Hecha`.
- En serie con la 092 (`TerrainToolNode.cs`) y la 088d4b (`WallRibbon.cs`).
- Desbloquea: 088d4b.

## Evidencias
**Tipo**: UI (con captura) · **Exigido**: test antes en `ToolSelector` y captura revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
