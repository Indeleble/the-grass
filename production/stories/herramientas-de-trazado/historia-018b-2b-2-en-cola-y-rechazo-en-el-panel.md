# Historia 018b-2b-2: «En cola» y motivo del rechazo, en el panel

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a la [018b-2b-1](historia-018b-2b-1-cola-y-motivo-en-la-herramienta.md)). 4 archivos de producción contados el 2026-12-22 (sesión r623) contra `main` en `74c2833c`
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 2 de 3 de la [018b-2b](historia-018b-2b-marca-en-cola-y-rechazo.md). El panel de la herramienta dice cuántos planos esperan en cola y, cuando uno vuelve, por qué.

**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 8 («Orden en cola rechazada al aplicarse», «Plano que vuelve»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0027 (aprobado: textos en `data/locale/`, inglés de referencia); los de la 018b-2
**Versión del ADR**: ADR-0027 2026-12-08
**Ensamblado**: Game
**APIs de Godot**: `Label`

## Criterios de aceptación
- [ ] CA-H018b2b2-1 (CA-H018b-2, texto): con una o más órdenes de caminos en cola y la herramienta abierta, el estado del panel dice «en cola» con su número (`tools.status.queued`, con `{count}`), también sin plano en la herramienta; al aplicarse la última, desaparece.
- [ ] CA-H018b2b2-2 (CA-H018b-3): cuando una orden se rechaza al aplicarse, el plano vuelve a la herramienta y el estado del panel muestra su motivo (`tools.rejected.<código>` de la 2b-1) hasta que el jugador cambia el plano o confirma otra vez.
- [ ] CA-H018b2b2-3: `data/locale/en/tools.po` y `data/locale/es/tools.po` tienen `tools.status.queued`, los cinco `tools.rejected.*` y `tools.mark.queued` («queued» / «en cola», el texto de la marca del mundo de la 2b-3, que así no toca los PO); el validador de textos de `Presentation` los acepta (test existente de los PO en verde, también con la clave `{count}`).
- [ ] CA-H018b2b2-4: el panel se redibuja solo cuando cambia su `ToolPanelState` (como hoy); sin reservas por fotograma con una orden en cola.
- [ ] CA-H018b2b2-5: captura del panel con «en cola (1)» en pausa y con un motivo de rechazo, en inglés y en español, revisada por el usuario. Para provocar el rechazo: en pausa, confirmar dos planos que se pisan (el segundo pasa por donde construye el primero), de modo que al reanudar el segundo se rechace con `result_changed`. `[PREGUNTA: aplicada la recomendada: si no hay forma de provocar un rechazo en el valle, la captura del motivo se hace con un escenario de `tests/visual/escenarios.jsonc` (064) o queda pendiente en la ficha]`

## Notas de implementación
- `ToolPanelState` gana el número de órdenes en cola y la clave del motivo (o nada); `RoadToolSession` los toma de `RoadToolFeed` (2b-1).
- Textos propuestos (en / es): `tools.status.queued` «Queued: {count}» / «En cola: {count}»; `tools.rejected.not_buildable` «Turned down: something can no longer be built» / «Rechazado: algo ya no se puede construir»; `tools.rejected.unknown_type` «Turned down: unknown road type» / «Rechazado: tipo de camino desconocido»; `tools.rejected.result_changed` «Turned down: the ground changed since you confirmed» / «Rechazado: el terreno cambió desde que confirmaste»; `tools.rejected.withdrawn` «Withdrawn» / «Retirado»; `tools.rejected.other` «Turned down» / «Rechazado». `[PREGUNTA: aplicada la recomendada: textos cortos en el estado del panel; el aviso informativo que la especificación pide además es de `interfaz/avisos`]`

## Fuera de alcance
- La marca en el mundo (2b-3). El aviso informativo y el contador de órdenes en cola de `interfaz/avisos`. Retirar una orden.

## Archivos
- src/Game/Tools/RoadToolSession.cs
- src/Game/Tools/ToolPanel.cs (`ToolPanelState` y el texto del estado)
- data/locale/en/tools.po
- data/locale/es/tools.po

4 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: UI · **Exigido**: captura revisada por el usuario; los PO, con el test de validación de textos.
**Fallo inicial**: N/A (UI; la lógica está en la 2b-1)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [018b-2b-1](historia-018b-2b-1-cola-y-motivo-en-la-herramienta.md).
- Desbloquea: [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md) (mismo `RoadToolSession.cs`: en serie).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
