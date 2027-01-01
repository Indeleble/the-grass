# Revisión previa: sesion/r1035-partir-088d3b (la 088d3b se parte en 088d3b1 y 088d3b2)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1036-previa-r1035 (solo lectura, Opus) · **Diff**: `main...sesion/r1035-partir-088d3b` (`3b34ebd6a`, 4 fichas), contrastado con el código de `main` (`996d3f915`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-27, `e738c3839`): la 088d4b rehace la malla con el relieve; Z1 fuerza mallas nuevas (5 archivos si se confirma); espacio quitado. Ctrl+Mayús+Z de terreno queda en la 088d3b3; la parte de caminos de CA-25e, apuntada en la épica.

La partición es correcta. Los defectos son de redacción de las fichas y caben en la vía corta; son también la deuda contada. `validar-docs.ps1` en su worktree: 0 errores y 0 avisos. Árbol limpio. No se ha compilado nada.

## Hallazgos
1. **[MEDIO] La 088d4b no pide rehacer el muro cuando cambia el suelo, y su tercer criterio lo impide.**
   - **Dónde**: 088d4b, «La malla solo se rehace cuando cambian los muros publicados».
   - **Por qué**: el borde inferior sale de `DrawnHeightAt` (`WallProfile.cs:141-147`), que interpola con las celdas vecinas (`TerrainHeightSampler.cs:58-70`). Excavar junto a un muro se admite hasta la cota de su base (D94, `WallSupport.cs:120-129`), y eso baja el suelo que se ve sin cambiar `Walls`.
   - **Escenario**: muro en oblicuo con base a 10,0 m y celda vecina a 11,0 m. Donde la línea pasa a medio camino entre los dos centros, el borde se dibuja a 10,5 m. Se excava la vecina hasta 10,0 m (permitido): el suelo baja a 10,0 m y queda un hueco de 0,5 m bajo el muro, contra el primer criterio («sin huecos debajo»).
   - **Arreglo**: cambiar el criterio a «la malla se rehace cuando cambian los muros publicados o el relieve de un chunk bajo ellos o contiguo, como mucho una vez por fotograma, y no en otro caso», y añadir uno en el juego: con un muro levantado en ladera, excavar a su lado hasta su base no deja hueco. La señal es la misma `ChunkApplied` con `relief.Id` de la 088d3b2, en `ValleyView.cs`, ya contado: siguen siendo 3 archivos.
2. **[MEDIO] El arreglo de Z1 que fija la 088d3b2 no arreglaría nada.**
   - **Dónde**: 088d3b2, criterio Z1 («`ValleyTools.cs` entrega el `TrenchSight` y `ValleyView.cs` llama a su `Refresh()`, 3 archivos en total») y Archivos.
   - **Por qué**: con el plano y la respuesta iguales, `TrenchMarks.Of` devuelve el mismo conjunto (`TrenchMarks.cs:38-41`) y `PlanDrawing.Redraw` no rehace la malla si las piezas son el mismo objeto (`PlanDrawing.cs:134`). Tampoco vuelve el fantasma: `TrenchSight.Refresh()` no lo marca (`TrenchSight.cs:137` y `:190`).
   - **Escenario**: un solo punto de zanja colocado y el cursor quieto; una obra baja el suelo. Se llama a `Refresh()` y la banda fantasma sigue a la altura anterior.
   - **Arreglo**: decir que, si se confirma, hay que forzar además la malla nueva de lo colocado y del fantasma, y contar los archivos que lo hagan (`TrenchSight.cs`, y `TrenchMarks.cs` o `PlanDrawing.cs` con su paso por el nodo), con test antes en Presentation. Si pasa de 5 archivos de producción, historia aparte.
3. **[MENOR] Espacio al final de línea** en la línea de Dependencias que la rama edita (088d4b, línea 23; lo señala `git diff --check`). Quitarlo.

## Criterios de la 088d3b
| Criterio | Resultado |
|---|---|
| CA-1 (malla) | Íntegro en la 088d3b1 |
| CA-2, CA-3 | Texto íntegro en la 088d3b2 (en el juego); el montaje y el color, en la 088d3b1 |
| CA-4 | Íntegro en la 088d3b2, con su test antes |
| CA-5 | `DrawingTarget` en la 088d3b1; en el juego, en los dos sentidos, en la 088d3b2 |
| Captura | Íntegra en la 088d3b2, con «qué debe mirar» |
| Notas de montaje y aviso | Repartidas sin pérdida entre las dos |

## Lo pedido en especial
- **Archivos**: 4 y 2 (sin Z1). Los que se modifican existen, `WallRibbon.cs` es nuevo, y bastan: `TerrainTool.Wall`, `WallSight`, `WallGround`, `BaseGameContent.ToolWall` y `ViewMirror.ChunkApplied` ya están en `main`. Los tests de la 088d3b2 están bien contados: `ToolSelectorTests.cs:59` y `ToolSelectorTextsTests.cs:33` son los únicos que dependen de que Muro esté apagado.
- **Botón Muro**: no se enciende antes de tiempo. La 088d3b1 lo deja en `NotMadeYet`, que cierra el botón y la tecla de número (`ToolSelector.HasSubTool`); la 088d3b2 lo quita con el alzado, el clic y las teclas ya montados. Con el botón apagado, sus criterios de dibujo solo se comprueban leyendo el código. La ficha lo dice y no se cierra antes que la 088d3b2.

## Para la principal
- Tabla de la épica: 088d3b `Partida`, filas nuevas 088d3b1 y 088d3b2, y la 088d4b depende de la 088d3b2 y la 088d4. Z1 en `hallazgos-abiertos.md` pasa a la 088d3b2.
- Fuera de este diff: la épica (línea 317) deja Ctrl+Mayús+Z «con la 088d», y ninguna ficha del muro lo recoge. Necesita destino.
