# Historia 018b-2b-3: Marca «en cola» en el mundo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 3 de 3 de la [018b-2b](historia-018b-2b-marca-en-cola-y-rechazo.md). Un plano confirmado cuya orden espera (en pausa, o con la partida corriendo antes de su paso) se ve en el mundo con la marca «en cola», con o sin herramienta abierta, hasta que la orden se aplica, se retira o se rechaza (especificación, regla 8 y requisitos visuales «Plano confirmado», «Marcas de obra, no del mundo» y «Sin sombreado»).

**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 8 y requisitos visuales
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: los de la 018b-2
**Ensamblado**: Game
**APIs de Godot**: `MeshInstance3D` / `ImmediateMesh` o `ArrayMesh`, `Label3D`, `StandardMaterial3D` sin sombreado

## Criterios de aceptación
- [ ] CA-H018b2b3-1 (CA-H018b-2, mundo): cada plano de `RoadToolFeed.Queued` se dibuja sobre el relieve siguiendo sus trazos, con el texto `tools.mark.queued` (lo añade la 2b-2 a los PO) sobre su primer punto. Se ve con la herramienta abierta y con ella cerrada.
- [ ] CA-H018b2b3-2: se distingue del plano sin confirmar sin depender del color (trazo discontinuo y texto), sin sombreado (no le afectan luz, niebla ni procesado) y con oclusión (el terreno lo puede tapar).
- [ ] CA-H018b2b3-3: la marca de un plano desaparece en el fotograma en que su orden sale de la cola (aplicada o rechazada); se redibuja solo cuando cambia `QueuedVersion`, sin reservas por fotograma con la cola quieta.
- [ ] CA-H018b2b3-4 (CA-H018b-6): captura revisada por el usuario: un camino trazado, confirmado en pausa y «en cola», y el mismo sitio tras reanudar (sin la marca y, con la render 023c integrada, con el camino en obras). En el informe se anota el tiempo observado entre mover un punto y ver el resultado, frente al objetivo de 100 ms.

## Notas de implementación
- `QueuedPlanMarks.cs` (nuevo, `src/Game/Tools/`): un nodo hijo de `RoadToolNode`, con su propia malla, que no pasa por `PlanDrawing` (que dibuja piezas de la vista previa y tiene la deuda TD-519 abierta). Lee el relieve con el `TerrainHeightSampler` que ya recibe `RoadToolNode`.
- El icono que pide la especificación («con icono y texto») queda para el `art-director`; aquí, trazo discontinuo y texto `[PREGUNTA: aplicada la recomendada: sin icono hasta que haya uno aprobado]`.
- El grosor y el paso del trazo discontinuo son valores de aspecto: si no hay ya uno en `data/game/tools/drawing.jsonc` que sirva, se recuenta (dos archivos de datos más y su binding: se parte).

## Fuera de alcance
- «Confirmado, sin empezar», Bloqueado y desmantelando. Retirar desde la marca.

## Archivos
- src/Game/Tools/QueuedPlanMarks.cs (nuevo)
- src/Game/Tools/RoadToolNode.cs (lo crea y le pasa los planos)
- src/Game/Tools/RoadToolSession.cs (entrega `Queued` al nodo cuando cambia)

- src/Presentation/Tools/RoadToolFeed.cs (`QueuedVersion`, con su test; no estaba en el recuento)
- src/Game/Valley/ValleyView.cs (pasa al nodo el tamaño del texto; no estaba en el recuento)
- src/Presentation/Tools/RoadPlanController.cs (`QueuedAxes`: monta cada plano en cola como la orden enviada; arreglo de M-1, aprobado por el usuario)

6 archivos de producción.

**Decisiones propias** (sin usuario delante):
- `[PREGUNTA: aplicada la recomendada]` Trazo y hueco de una `pattern_tile_m` (1 m) y ancho de un cuarto de ella a cada lado; color `unknown_colour`. Sin datos nuevos.
- `[PREGUNTA: aplicada la recomendada]` El texto «En cola» mantiene su tamaño en pantalla con los valores `warning_*` de `trench_view`: con los `label_*` del plano no se leía a la distancia inicial de la cámara.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md; la lógica es de la 2b-1).
**Fallo inicial**: el dibujo es presentación pura; `QueuedVersion` sí lleva test (`ce3084f3`): `TheQueuedVersion_ChangesWhenAnOrderJoinsOrLeaves_AndNotOtherwise`, `Assert.NotEqual() Failure: Values are equal. Expected: Not 0, Actual: 0`.
**Verde final** (lo rellena /dev-story): 2026-12-25, rápidas de la solución (`Category!=Slow`): Presentation 2490/2490 y Simulation 9636 (1 omitida), 0 fallos; build sin warnings y formato limpio. No toca `Simulation` ni `data/`. La línea de cada plano sale de `RoadToolFeed.QueuedAxes()` (`Game` no puede nombrar la geometría de la simulación), con su fallo inicial: `TheQueuedAxes_AreThoseOfTheStrokesOfEachOrder_InMetres`, `Assert.Single() Failure: The collection was empty`.

**Arreglo de la revisión previa** (2026-12-25): test `f9287b79`, arreglo `d62c2984`. Fallo inicial de M-1: `TheQueuedAxis_OfAPlanWithAKink_IsRounded_AndDoesNotGoThroughTheVertex`, `Assert.DoesNotContain() Failure: Item found in collection` (el vértice <60, 40>). Verde final: rápidas de la solución, Presentation 2492/2492 y Simulation 9636 (1 omitida), 0 fallos; build sin warnings y formato limpio. `en-cola-en-pausa.png` repetida: el quiebro sale redondeado.

**Capturas** (juego con el MCP en modo attach, 1600x900, 2026-12-25), en `production/informes/evidencias/herramientas-018b-2b-3/`:
- `en-cola-en-pausa.png`: camino de tres puntos confirmado en pausa, trazo discontinuo y «En cola».
- `tras-reanudar.png`: el mismo sitio; sin la marca y con el camino en el terreno.
- `en-cola-con-terreno.png`: la marca con la herramienta de caminos cerrada (abierta la de terreno).

**Pendiente del usuario o sin comprobar**:
- CA-4: revisar las capturas. El tiempo entre mover un punto y ver el resultado (objetivo 100 ms) no se ha medido.
- CA-2: la oclusión por el terreno sale de la prueba de profundidad (código); en las capturas no hay relieve que tape la marca.
- CA-3: «en el mismo fotograma» y «sin reservas con la cola quieta», comprobados leyendo el código. El cambio de idioma con un plano en cola no se ha probado en el juego.

## Revisión de código
Autorrevisión, 2026-12-25 (la independiente previa a la integración queda pendiente). Filtro: `comprobar-premisas.ps1` sin hallazgos; build sin warnings; `dotnet format --verify-no-changes` limpio.
- Solo presentación: lee `Queued` y `QueuedVersion`; no envía nada. La malla se rehace solo cuando cambia la versión.
- `comprobar-deuda.ps1`: TD-534 (faldón del mapa) toca `ValleyView.cs`; ya tiene historia Lista (render 041) y esta rama no cambia el faldón.
- Sin hallazgos abiertos propios.
- Previa (r817), M-1: arreglado.
- Previa (r817), m-1: descartado. No se puede dar: `StrokeFinished` (`PlanHistory.cs`) no guarda los trazos de menos de dos puntos, así que un punto suelto nunca llega al plano en cola. `TheQueuedAxes_LeaveOutAStrokeOfASinglePoint` pasó sin cambiar el código y queda como guarda; además, los ejes salen ahora de las secciones montadas, que tampoco los incluyen.

## Dependencias
- Depende de: [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) (y por ella 2b-1 y 018b-2a). Para ver el camino tras reanudar: render [023c](../render-del-terreno-y-camara/historia-023c-caminos-de-la-partida-en-el-valle.md).
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
