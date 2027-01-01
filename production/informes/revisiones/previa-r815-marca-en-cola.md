# Revisión previa: r815-marca-en-cola (herramientas 018b-2b-3)

Fecha: 2026-12-25 · Sesión: r817-previa-r815 (solo lectura) · Diff: `main...sesion/r815-marca-en-cola` (`ce3084f3`..`e114eace`) · Segunda pasada

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Paso 1: filtro sin modelo
- Repetidos en la segunda pasada: `comprobar-historia.ps1` y `validar-docs.ps1`, sin errores. `comprobar-premisas.ps1`, solo en la primera: sus reglas miran `Simulation` y `ModApi`, que la rama no toca.
- `comprobar-deuda.ps1`: solo TD-534 (`ValleyView.cs`, faldón), ya con historia Lista (render 041) y ajena al cambio.
- Tests: no repetidos; se usan las evidencias de la ficha (rápidas en verde, Presentation 2492/2492, build sin warnings).
- Orden TDD correcto: `ce3084f3` y `c700b94e` van antes de `88f83cdb` y `0d86c4ee`; `f9287b79` va antes de `d62c2984`.
- La rama se fusiona con `main` (`4b05e942`) sin conflictos.

## Paso 2: hallazgos de la primera pasada

### M-1 (medio) — La marca dibujaba los quiebros sin redondear: ARREGLADO (`d62c2984`)
- `RoadPlanController.QueuedAxes` monta los trazos de cada orden con el mismo `RoadPlanAssembler` que la orden enviada y muestrea sus secciones con `RoadPlanTopology.SampleAxis`, como la simulación. `Queued` sigue crudo, para devolver el plano si se rechaza.
- Test `TheQueuedAxis_OfAPlanWithAKink_IsRounded_AndDoesNotGoThroughTheVertex`, con fallo inicial por aserción. Captura `en-cola-en-pausa.png` repetida: su curva coincide con la de `tras-reanudar.png`. `en-cola-con-terreno.png` es anterior al arreglo, pero muestra un camino recto y sigue valiendo.

### m-1 (menor) — «En cola» sobre un punto suelto: DESCARTADO, era un error de esta revisión
- El escenario no se puede dar: `StrokeFinished.Apply` (`PlanHistory.cs`) no guarda los trazos de menos de dos puntos. Queda un test de guarda.
- `plans[plan][0][0]` (`QueuedPlanMarks.cs`) es seguro: `PlanConfirmation.Confirm` no envía un plano sin secciones, y se monta con los mismos trazos.

El arreglo no trae hallazgos nuevos. Son 6 archivos de producción, el tope de CLAUDE.md.

## Preguntas del encargo

**¿Pulsar «Caminos» con la herramienta abierta debe cerrarla?** No, hoy no debe.
- La especificación solo define «Elegir herramienta» (regla 2), y la cadena de «Volver» (regla 2b, paso 4) dice «Solo Esc» para salir.
- `ToolSelector.Select` no hace nada si ya está activa, y lo fija el test `ChoosingTheSubToolAlreadyActive_TouchesNothing`. La barra repone el botón pulsado en cada fotograma (`ToolSelectorBar.cs:91`), así que no queda desmarcado.
- La rama no toca nada de esto. Consecuencia para el usuario: solo con ratón no se puede salir de una herramienta. Si quiere que el segundo clic la cierre, es un cambio de la especificación aprobada y otra historia.

**Coste por fotograma de la marca** (leído en el código, no medido):
- Cola quieta: una comparación de `long`, y solo en los fotogramas en que `RoadToolFeed.Frame` devuelve cambio; en `RoadToolNode._Process`, la comprobación de idioma. Sin reservas ni muestreo del relieve. Dibujo: una superficie para todas las marcas y un `Label3D` por plano.
- Al entrar o salir una orden: se montan de nuevo los planos en cola (desde el arreglo de M-1) y se rehace la malla de **todos** los planos en cola en el hilo principal, con 6 vértices y 6 alturas por trozo de un lado de celda. Es puntual y proporcional a la longitud total en cola. No es hallazgo; si se nota con colas largas, el primer paso es una superficie por plano.
- Las etiquetas se reutilizan y no se liberan: el máximo es el de planos en cola a la vez.

## Criterios
- CA-1: la marca se ve con otra herramienta abierta (captura), y el código no depende de cuál esté activa. Sigue el camino que se construirá desde el arreglo de M-1.
- CA-2: trazo discontinuo, texto y prueba de profundidad, correctos. Niebla: ver «Apuntado».
- CA-3: correcto. `ValleyView` toma la publicación y después llama a `RoadToolSession.Frame`, que retira la orden y redibuja en el mismo fotograma, también con la herramienta cerrada.
- CA-4: pendiente del usuario (abajo).

## Apuntado, no solucionable en esta rama
- **Niebla sobre el texto.** La línea lleva `DisableFog`, pero `Label3D` no ofrece esa propiedad, así que el texto puede quedar afectado cuando haya niebla (no comprobado en el motor). Hoy `Valley.tscn` no tiene niebla. Destino: render 020b, que la añade; conviene sumarle el criterio «los textos de las marcas se leen igual con niebla». El procesado de pantalla ya está en LE5 de `luz-y-entorno`.

## Pendiente del usuario o de medida (no son hallazgos)
- Revisar las tres capturas y las dos decisiones `[PREGUNTA]` de la ficha (forma y color del trazo; tamaño del texto).
- Tiempo entre mover un punto y ver el resultado (objetivo 100 ms): la ficha dice que no se ha medido.
- Cambio de idioma con un plano en cola: sin probar en el juego; por código, `Retext` cambia todas las etiquetas.

## Para la principal
- La ficha 117 dice que `QueuedPlanMarks` recibe `PlanStroke`; en realidad recibe ejes en metros (`Draw`). Al desbloquearla, `TerrainToolFeed` necesitará exponer `QueuedVersion` y sus ejes, que hoy no expone: pasa de 2 archivos.
- El worktree de r815 tiene sin seguimiento `src/Game/.gitignore` (solo `.mcp/`; parece un resto del MCP de Godot): borrarlo antes de integrar, porque el árbol no está limpio.
- La fila 018b-2b-3 de la épica sigue en `Lista`.
