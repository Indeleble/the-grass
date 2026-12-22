# Historia 018b-2b: Marca «en cola» y motivo del rechazo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-22, sesión r623) en [018b-2b-1](historia-018b-2b-1-cola-y-motivo-en-la-herramienta.md) (lógica en `Presentation`), [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) (panel y textos) y [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md) (marca en el mundo); no se ejecuta, este archivo queda como índice. Recuento contra `main` en `74c2833c` y contra `sesion/r613-018b2` (018b-2a, en curso): 10 archivos de producción, más de 5
> **Capa**: Presentación
> **Tipo**: UI
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Partición de la [018b-2](historia-018b-2-confirmar-en-el-valle.md) (r613). Especificación: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 8 («en cola», «Orden en cola rechazada al aplicarse», «Plano que vuelve») y requisitos visuales («Plano confirmado», «Sin sombreado»). ADR: los de la 018b-2.

Hechos del código (2026-12-22):
- `PlanConfirmation` ya guarda los trazos de cada orden en cola (`_sentStrokes`, privado) y, al rechazarse, devuelve el plano y deja `ConfirmationOutcome(Returned, Reason)`. Nadie lo muestra: `RoadToolFeed` no expone `Outcome` (sí `RoadPlanController.Outcome`) y `ToolPanel` solo enseña «calculando» y «falló la consulta».
- Tras `Send` el plano se vacía (`TryDiscard`): con la herramienta, `HasPlan` es falso y el estado del panel queda en blanco; en pausa el jugador no ve nada hasta reanudar.
- Los motivos son enteros por dueño (`ReasonCode`, `src/Simulation/Commands/CommandOrigin.cs:26`): `roads.build` rechaza con `BuildRoadRejections.NotBuildable` (1), `UnknownType` (2) y `RejectionReasons.ResultChanged` (−1). La presentación pone el texto.
- No hay en la interfaz forma de retirar una orden: «retirada» solo llega cuando exista ese control (fuera de estas historias).

| Parte | Qué | Archivos de producción | Criterios |
|---|---|---|---|
| [018b-2b-1](historia-018b-2b-1-cola-y-motivo-en-la-herramienta.md) | `Presentation`: planos en cola expuestos, motivo → clave de texto, cambios que avisan a la vista | 4 | base de CA-H018b-2 y -3, con tests |
| [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) | Panel: «en cola (n)» y «rechazado: <motivo>», en `en` y `es` | 4 | CA-H018b-2 (texto) y CA-H018b-3 |
| [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md) | Marca «en cola» sobre cada plano en cola, en el mundo, con y sin herramienta | 3 | CA-H018b-2 (mundo) y CA-H018b-6 |

Orden: las tres en serie (comparten `RoadToolSession.cs` y la 2b-1 da lo que leen las otras), después de que la 018b-2a esté integrada (toca `RoadToolFeed.cs`, `RoadPlanController.cs` y `RoadToolSession.cs`). Pueden ir en una cadena de sesión (2b-1 y 2b-2 son pequeñas; la 2b-3 pide captura).

## Criterios de aceptación (de la 018b-2, repartidos arriba)
- CA-H018b-2 (marca): tras confirmar, el plano se ve «en cola» (`tools.status.queued`) hasta que llega su resultado.
- CA-H018b-3: si la orden se rechaza o se retira, el plano vuelve con su motivo (`tools.rejected.<código>`, en `en` y `es`).
- CA-H018b-6: captura revisada por el usuario (trazado, confirmado, en cola en pausa, aplicado al reanudar).

## Dependencias
- Depende de: [018b-2a](historia-018b-2a-cablear-confirmar.md) integrada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia lo visible: captura y revisión por el usuario.
