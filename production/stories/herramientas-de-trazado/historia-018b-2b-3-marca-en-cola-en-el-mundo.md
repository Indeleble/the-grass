# Historia 018b-2b-3: Marca «en cola» en el mundo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a la [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md): mismo `RoadToolSession.cs`, y la clave `tools.status.queued`). 3 archivos de producción contados el 2026-12-22 (sesión r623) contra `main` en `74c2833c`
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

3 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md; la lógica es de la 2b-1).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) (y por ella 2b-1 y 018b-2a). Para ver el camino tras reanudar: render [023c](../render-del-terreno-y-camara/historia-023c-caminos-de-la-partida-en-el-valle.md).
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
