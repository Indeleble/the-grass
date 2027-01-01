# Historia 088d3b2: La presa se entiende antes de confirmarla (el botón Muro se enciende)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: UI (con captura)
> **Estimación**: S
> **Rama**: sesion/r1058-088d3b2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r1035: parte 2 de 2 de la [088d3b](historia-088d3b-muro-libre-en-el-valle.md))

## Contexto
La [088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md) deja el alzado montado y el botón apagado. Aquí, **con todo ya usable**, se enciende Muro, se vuelve a medir el alzado cuando cambia el suelo, y se comprueba en el juego.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23. **Requisitos**: TR-terra-011, TR-trazado-010.
**Ensamblados**: Game y Presentation (`ToolSelector`) · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] CA-H088d3-4 (en el juego): el botón Muro está encendido, AvPág y RePág cambian el alzado y la etiqueta, y la rueda de ancho no hace nada. Test antes: `ToolSelector` ya no da motivo de apagado para Muro. *(Test hecho: `ToolSelectorTests.ASubToolNotMadeYet_HasAReasonAndCannotBeChosen`; pendiente el juego, paso 1.)*
- [ ] CA-H088d3-2 (en el juego): con Muro y antes de confirmar, se ve el muro translúcido en alzado, de la coronación recta hasta el suelo, sin huecos debajo, también con el tramo fantasma hasta el cursor. Junto al cursor, la altura. Si una obra cambia el terreno con el plano y el cursor quietos, el alzado se vuelve a medir: `ValleyView` llama a `WallSight.Refresh()` cuando `ViewMirror.ChunkApplied` trae la capa `relief.Id`.
- [ ] CA-H088d3-3 (en el juego): si el plano es No construible, el panel dice el motivo y el alzado sale con el color de no construible. Con `wall_too_high`, solo llevan ese color los paños que marca `WallProfile`, para que se vea cuál se pasa (D100).
- [ ] CA-H088d3-5 (en el juego): con un plano de la otra clase (088d2, CA-3), el clic no añade punto, en los dos sentidos (plano de zanja con Muro y plano de muro con Excavar).
- [ ] Hallazgo Z1 de [hallazgos-abiertos](../../informes/revisiones/hallazgos-abiertos.md) (en el juego): con el plano y el cursor quietos, una obra cambia el terreno bajo la banda (`TrenchSight`) y se mira si la banda sigue el suelo nuevo. Se prueba con un plano de zanja evaluado (dos puntos o más), con un solo punto colocado y con otra herramienta abierta. Se anota en Evidencias «confirmado» o «no reproducido», con los pasos. Si se confirma, se arregla en la misma rama, con test antes en Presentation. Llamar a `TrenchSight.Refresh()` no basta: con el mismo plano y la misma respuesta, `TrenchMarks.Of` da el mismo conjunto y `PlanDrawing.Redraw` no rehace la malla de unas piezas que son el mismo objeto; `Refresh()` tampoco vuelve a dar el fantasma. `TrenchSight` necesita un aviso de suelo cambiado, distinto del de idioma, tras el que `TakeDrawing()` da piezas nuevas (`TrenchMarks` olvida su último conjunto) y `TakeGhost` vuelve a dar el fantasma con el cursor quieto. `ValleyTools.cs` entrega el `TrenchSight` en `MountedTools` y `ValleyView.cs` lo avisa con la misma señal. Se comprueba en el juego que la banda y el fantasma se redibujan.
- [ ] Captura (la revisa el usuario), semilla anotada: el alzado sobre el cauce antes de confirmar, y el agua embalsada después. Qué debe mirar: ¿se entiende sin explicación hasta dónde llegará el agua y que el muro apoya en el suelo? ¿Se lee el alzado sobre la banda plana que `TrenchSight` dibuja para el muro?
- [ ] Excavar y rellenar, en el juego (previa r1040 de la 088d3b1): de trazar a confirmar, funcionan como antes y sin errores en la salida.

## La señal de suelo cambiado
- Sin `WallSight.Refresh()` el alzado conserva el suelo anterior. `ValleyView.Start` tiene la réplica (`mirror` y `relief`): se suscribe a `mirror.ChunkApplied` después de `tools.Mount` y llama cuando la capa es `relief.Id` (como hace `SkirtStaleness`; es la misma réplica de la que mide `WallGround`). `Refresh()` solo levanta dos marcas, así que puede llamarse una vez por chunk; el `WallSight` llega en `MountedTools`. `TrenchSight.Refresh()` no sirve de modelo para la señal: `TerrainToolNode` solo lo llama al cambiar de idioma.
- En la captura: al hacer clic, un paño demasiado alto del fantasma pasa a sin clase hasta que llega la respuesta.

## Archivos
Producción: 5 (≤ 5), contados contra `main` (`996d3f915`) más los de la 088d3b1.
- src/Game/Valley/ValleyView.cs (con la capa de relieve de `ChunkApplied` llama a `WallSight.Refresh()` y a `TrenchSight.GroundChanged()`)
- src/Presentation/Tools/ToolSelector.cs (quita `Wall` de `NotMadeYet`)
- Por Z1: src/Game/Valley/ValleyTools.cs, src/Presentation/Tools/TrenchSight.cs y src/Presentation/Tools/TrenchMarks.cs (`PlanDrawing.cs` no cambia: ya rehace la malla con piezas nuevas)

Si la comprobación en el juego pide cambiar la malla o el nodo de la 088d3b1, ya no queda margen y va en historia aparte. Tests: `ToolSelectorTests.cs`, `ToolSelectorTextsTests.cs` (usa `Terrace` como ejemplo de subherramienta apagada), `TrenchSightTests.cs` y `TrenchSightWallTests.cs`.

## Aviso
Hoy **el muro construido no se dibuja**: el terreno publicado es la superficie (`TerrainPublisher.cs:82`) y el muro es una elevación aparte que solo lee la altura efectiva (el agua sí lo nota). La captura posterior a confirmar solo enseña el agua hasta que exista la 088d4b.

## Dependencias
- Depende de: [088d3b1](historia-088d3b1-el-alzado-de-la-presa-montado.md).
- En serie con las que tocan `ValleyView.cs` (088d4b, herramientas 048, caminos 038).
- Desbloquea: 088d4b.

## Evidencias
**Tipo**: UI (con captura) · **Exigido**: test antes en `ToolSelector` y captura revisada por el usuario.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolSelector" -m:1`, 1 falla y 53 pasan:
`ToolSelectorTests.ASubToolNotMadeYet_HasAReasonAndCannotBeChosen(subTool: Wall, available: True) [FAIL]` · `Assert.Equal() Failure: Values differ · Expected: True · Actual: False`
**Verde final** (2026-12-28, commit `685763a49`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3460 pasan, Simulation 11054 pasan y 1 omitido, 0 fallan. Además, `tests/Presentation.Tests` filtrado por `Tools`: 1431 pasan. `dotnet format --verify-no-changes` sin salida; build sin warnings. Sin cambios en `src/Simulation`, `src/Content`, `src/ModApi` ni `data/`: sin lentas, hash ni soak.
La señal de suelo cambiado de `ValleyView.cs` es presentación pura sin test (`src/Game`): se comprueba con el paso 6.

**Arreglo de Z1** (previa r1059, hallazgo 1)
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TrenchSight" -m:1` con `GroundChanged()` sin efecto, 4 fallan: `AfterTheGroundChanges_ThePlanIsGivenOnceWithNewPieces` (Terrain y Roads), `AfterTheGroundChanges_TheGhostIsGivenOnceForTheSameCursor` y `AfterTheGroundChanges_TheBandAndTheGhostOfAWall_AreGivenAgain` · `Assert.NotNull() Failure: Value is null`
**Verde final** (2026-12-28, commit `2d6bfdcb0`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3465 pasan, Simulation 11054 pasan y 1 omitido, 0 fallan. Build sin warnings; `dotnet format --verify-no-changes` sin salida. Sin lentas, hash ni soak, como arriba.

**Comprobación en el juego (pendiente, la hace la principal; la sesión no puede ejecutar el juego)**
Arranque: el proyecto de este worktree (o `main` ya integrado) con `--seed development` (la semilla por defecto). Anotar la salida de depuración al final: sin errores. Valores de `data/`: el muro es de piedra, la altura empieza en 0,25 m, cambia de 0,25 en 0,25 y el máximo es 3 m.
1. **CA-4.** Tecla `T`. El botón Muro está encendido, sin «Aún no disponible». Pulsarlo. `AvPág` y `RePág` cambian la etiqueta junto al cursor (0,25 m por paso, sin bajar de 0,25 m). `Ctrl`+rueda y `Ctrl`+`AvPág`/`RePág` no hacen nada.
2. **CA-2.** Junto al cauce, clic en una orilla (la coronación es el suelo del primer punto más la altura) y mover el cursor hasta la otra: el fantasma en alzado va de la coronación recta al suelo, sin huecos debajo. Segundo clic: el muro colocado se ve translúcido. Subir a 1,5 m: cambia el alzado y la etiqueta.
3. **CA-3.** Con el plano cruzando el cauce, subir por encima de 3 m (o hasta que el fondo quede a más de 3 m de la coronación): el panel dice el motivo y solo los paños demasiado altos llevan el color de no construible. Con otro motivo de rechazo (por ejemplo, sobre un camino), todo el muro lleva ese color.
4. **CA-5.** Con el plano de muro sin confirmar, pulsar Excavar y hacer clic en el suelo: no añade punto. Descartar; trazar dos puntos de zanja con Excavar, pulsar Muro y clic: no añade punto.
5. **Captura** (en `production/informes/evidencias/herramientas-088d3b2/`): (a) el alzado sobre el cauce antes de confirmar; (b) confirmar, quitar la pausa (`Espacio`), subir la velocidad y capturar el agua embalsada. El muro construido no se dibuja hasta la 088d4b.
6. **Alzado y banda medidos otra vez.** En pausa, confirmar una zanja y, sin quitar la pausa, trazar un muro de dos puntos que la cruce. Sin mover el ratón, `Espacio`: al excavarse, los pies del muro y del fantasma bajan hasta el fondo de la zanja, y la banda plana del muro y la de su fantasma bajan con ellos (ni flotan ni quedan enterradas). Repetir abriendo Caminos (`C`) antes de quitar la pausa: el muro pendiente (tenue) y su banda también se vuelven a medir.
7. **Excavar y rellenar.** Con cada una: trazar, `Ctrl`+rueda (ancho) o `AvPág`/`RePág` (profundidad o nivel), confirmar, y comprobar que el terreno cambia como antes. Probar también `Esc` y clic derecho (deshacen puntos).

**Z1**: confirmado por lectura (previa r1059) y **arreglado** con `TrenchSight.GroundChanged()`; sin ver en el juego. Antes del arreglo se daba solo en parte:
- Plano de zanja con 2 puntos o más y la herramienta de terreno abierta: la banda **no** debería fallar. El cambio de suelo mueve la firma de la captura, `TerrainPlanController.Frame` vuelve a preguntar, llega un `PreviewResult` nuevo, `TrenchMarks.Of` da piezas nuevas y `PlanDrawing` vuelve a muestrear las alturas.
- El fantasma (con 1 punto o con más): **sí**. `TrenchSight.TakeGhost` solo depende de la versión del plano, del punto bajo el cursor y de la clase; con el cursor quieto no se rehace, salvo que el suelo cambie justo bajo el cursor.
- Con otra herramienta abierta: **sí**. `TerrainToolFeed.Frame` no llama a `_controller.Frame()`, no hay respuesta nueva y la banda tenue conserva las alturas viejas.
Pasos para comprobar el arreglo, en los tres la banda y el tramo hasta el cursor siguen el suelo nuevo (la obra que cambia el suelo es una orden de zanja ya confirmada en pausa; después se traza el plano nuevo cruzándola o a su lado y se quita la pausa sin mover el ratón, con `Espacio`):
- (a) plano nuevo de zanja de 2 puntos: mirar la banda y el tramo hasta el cursor;
- (b) con un solo punto colocado y el fantasma pasando por encima de la zona que se excava (cursor fuera de ella);
- (c) plano de 2 puntos y abrir Caminos (`C`) antes de quitar la pausa.
Marca de las órdenes en cola (`QueuedPlanMarks`): **descartado**. «En cola» es una orden enviada y aún no aplicada, y `CommandQueue.ApplyPending` las aplica todas juntas al empezar el paso siguiente, así que dos órdenes dadas en pausa salen a la vez y en pausa el suelo no se mueve. Con otra obra activa la marca puede llevar la altura del paso anterior uno o dos pasos; no se arregla.
**Capturas**: NO VERIFICADA — la sesión no puede ejecutar el juego (paso 5).

## Revisión de código
Autorrevisión del diff de `685763a49` (2 archivos de producción, `ToolSelector.cs` y `ValleyView.cs`): sin defectos. La suscripción a `ChunkApplied` se suelta en `_ExitTree`; `WallSight.Refresh()` solo levanta marcas.
Revisión independiente `previa-r1058-088d3b2.md`: 2 hallazgos, los dos arreglados (Z1 en `2d6bfdcb0`; la frase de la marca en cola, en esta ficha). **Falta el repaso del revisor.**

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
