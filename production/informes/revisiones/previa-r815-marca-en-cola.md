# Revisión previa: r815-marca-en-cola (herramientas 018b-2b-3)

Fecha: 2026-12-25 · Sesión: r817-previa-r815 (solo lectura) · Diff: `main...sesion/r815-marca-en-cola` (`ce3084f3`..`4f2c3164`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

(Los dos hallazgos se arreglan en la rama; no hay otra deuda solucionable aparte de ellos.)

## Paso 1: filtro sin modelo
- `comprobar-premisas.ps1` (`src/Game/Tools`, `src/Presentation/Tools`), `validar-docs.ps1` y `comprobar-historia.ps1`: sin hallazgos.
- `comprobar-deuda.ps1`: solo TD-534 (`ValleyView.cs`, faldón), ya con historia Lista (render 041) y ajena al cambio.
- Batería: no repetida; se usan las evidencias de la ficha (rápidas en verde, build sin warnings). Árbol de la rama limpio.
- Orden TDD correcto: `ce3084f3` y `c700b94e` (tests) van antes de `88f83cdb` y `0d86c4ee`.

## Paso 2: hallazgos

### M-1 (medio) — La marca no sigue el camino confirmado: dibuja los quiebros sin redondear
`src/Presentation/Tools/RoadToolFeed.cs:57-61` muestrea `SpanCrosses.AxisOf` sobre los trazos crudos de `Queued`. El plano a la vista y la orden enviada salen de `RoadPlanAssembler.Assemble`, que redondea cada quiebro de un trazo recto con el radio mínimo (`RoadPlanAssembler.cs:36-37`, CA-H039-5).
- Escenario: camino recto de tres puntos, confirmado en pausa. La vista previa tiene la curva; al confirmar, la marca pasa a un pico; al reanudar, el camino vuelve a tener la curva. Se ve en las capturas de la rama: pico en `en-cola-en-pausa.png`, curva en `tras-reanudar.png`, mismo sitio. Cuanto más cerrado es el quiebro, más se separa la marca de lo que se construirá.
- Incumple el principio de la especificación «lo que se confirma es lo que se construye».
- Arreglo propuesto: sacar los ejes del plano montado (secciones de `Assemble`, muestreadas con `RoadPlanTopology.SampleAxis`, como hace `FittedPlan`). El montador lo tiene `RoadPlanController`. `Queued` sigue crudo, porque es lo que vuelve si la orden se rechaza.
- Test que falta: un plano con quiebro cuyo eje sea el redondeado y no pase por el vértice. El test actual (`TheQueuedAxes_AreThoseOfTheStrokesOfEachOrder_InMetres`) solo prueba una recta, y además compara contra los puntos crudos.
- Tamaño: 6 archivos de producción contando `RoadPlanController.cs`, dentro del tope de CLAUDE.md. Hay que repetir la captura en pausa.

### m-1 (menor) — El texto «En cola» puede quedar sobre un punto suelto, sin línea
`src/Game/Tools/QueuedPlanMarks.cs:71` pone el texto en `plans[plan][0][0]`, el primer punto del primer trazo, aunque ese trazo tenga un solo punto. El montador ignora esos trazos (`RoadPlanAssembler.cs:28-29`), así que no son camino.
- Escenario: doble clic en el suelo (coloca un punto y termina el trazo, `RoadToolInput.cs:43-47`); después se traza un camino lejos de allí y se confirma en pausa. «En cola» flota sobre el punto suelto y el camino no lleva texto.
- El arreglo de M-1 lo resuelve si los ejes salen de las secciones montadas. Añadir su test: trazo de un punto más trazo real, y que el primer eje sea el del real.

## Preguntas del encargo

**¿Pulsar «Caminos» con la herramienta abierta debe cerrarla?** No, hoy no debe.
- La especificación solo define «Elegir herramienta» (regla 2), y la cadena de «Volver» (regla 2b, paso 4) dice «Solo Esc» para salir.
- `ToolSelector.Select` no hace nada si ya está activa, y lo fija el test `ChoosingTheSubToolAlreadyActive_TouchesNothing`. La barra repone el botón pulsado en cada fotograma (`ToolSelectorBar.cs:91`), así que no queda desmarcado.
- La rama no toca nada de esto. Consecuencia para el usuario: solo con ratón no se puede salir de una herramienta. Si quiere que el segundo clic la cierre, es un cambio de la especificación aprobada y otra historia.

**Coste por fotograma de la marca** (leído en el código, no medido):
- Cola quieta: una comparación de `long`, y solo en los fotogramas en que `RoadToolFeed.Frame` devuelve cambio; en `RoadToolNode._Process`, la comprobación de idioma. Sin reservas ni muestreo del relieve. Dibujo: una superficie para todas las marcas y un `Label3D` por plano.
- Al entrar o salir una orden: se rehace la malla de **todos** los planos en cola en el hilo principal, con 6 vértices y 6 alturas por trozo de un lado de celda. Es puntual y proporcional a la longitud total en cola. No es hallazgo; si se nota con colas largas, el primer paso es una superficie por plano.
- Las etiquetas se reutilizan y no se liberan: el máximo es el de planos en cola a la vez.

## Criterios
- CA-1: la marca se ve con otra herramienta abierta (captura), y el código no depende de cuál esté activa. Falla en «siguiendo sus trazos» por M-1.
- CA-2: trazo discontinuo, texto y prueba de profundidad, correctos. Niebla: ver «Apuntado».
- CA-3: correcto. `ValleyView` toma la publicación y después llama a `RoadToolSession.Frame`, que retira la orden y redibuja en el mismo fotograma, también con la herramienta cerrada.
- CA-4: pendiente del usuario (abajo).

## Apuntado, no solucionable en esta rama
- **Niebla sobre el texto.** La línea lleva `DisableFog`, pero `Label3D` no ofrece esa propiedad, así que el texto puede quedar afectado cuando haya niebla (no comprobado en el motor). Hoy `Valley.tscn` no tiene niebla. Destino: render 020b, que la añade; conviene sumarle el criterio «los textos de las marcas se leen igual con niebla». El procesado de pantalla ya está en LE5 de `luz-y-entorno`.

## Pendiente del usuario o de medida (no son hallazgos)
- Revisar las capturas, con la de pausa repetida tras M-1, y las dos decisiones `[PREGUNTA]` de la ficha (forma y color del trazo; tamaño del texto).
- Tiempo entre mover un punto y ver el resultado (objetivo 100 ms): la ficha dice que no se ha medido.
- Cambio de idioma con un plano en cola: sin probar en el juego; por código, `Retext` cambia todas las etiquetas.

## Para la principal
- La ficha 117 dice que `QueuedPlanMarks` recibe `PlanStroke`; en realidad recibe ejes en metros (`Draw`). Al desbloquearla, `TerrainToolFeed` necesitará exponer `QueuedVersion` y sus ejes, que hoy no expone: pasa de 2 archivos.
- La fila 018b-2b-3 de la épica sigue en `Lista`.
