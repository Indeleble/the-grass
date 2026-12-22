# Historia 018b-2b-1: Planos en cola y motivo del rechazo, en la herramienta

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a la [018b-2a](historia-018b-2a-cablear-confirmar.md) integrada: toca `RoadToolFeed.cs` y `RoadPlanController.cs`). 4 archivos de producción contados el 2026-12-22 (sesión r623) contra `main` en `74c2833c` y `sesion/r613-018b2`. Pasa a Lista al integrarse la 018b-2a
> **Capa**: Presentación
> **Tipo**: Lógica (Presentation, con test)
> **Estimación**: S
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 1 de 3 de la [018b-2b](historia-018b-2b-marca-en-cola-y-rechazo.md). Deja en `Presentation`, con tests, lo que el panel (2b-2) y la marca del mundo (2b-3) leen: qué planos están en cola y qué texto lleva el motivo de un plano que vuelve.

**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 8
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0016 (aprobado) D2 y D7; ADR-0003 (aprobado) D5 y D8; ADR-0027 (aprobado: el texto va en archivos de idioma, la presentación pone el texto del motivo)
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08
**Ensamblado**: Presentation

## Criterios de aceptación
- [ ] CA-H018b2b1-1: `PlanConfirmation.Queued` da los trazos de cada orden enviada y aún sin resultado, en el orden en que se dieron, y `QueuedVersion` cambia solo cuando se añade o sale una. Test: confirmar dos planos → dos entradas en orden; aplicarse la primera → una (la segunda); rechazarse → ninguna y el plano ha vuelto. Aserción que falla con la firma vacía: «entradas = 2» frente a 0.
- [ ] CA-H018b2b1-2: `RoadToolFeed` expone `Queued` (con la herramienta abierta o cerrada: la marca es de la obra) y `Outcome` (solo con la herramienta abierta, como `Summary`), y `Frame` devuelve verdadero cuando cambia `QueuedVersion` o el `Outcome`, aunque el plano no cambie. Test con la publicación que aplica la orden y con la que la rechaza.
- [ ] CA-H018b2b1-3: `RoadRejectionTexts.Of(ReasonCode)` da `tools.rejected.not_buildable`, `tools.rejected.unknown_type` y `tools.rejected.result_changed` para los tres motivos de `roads.build`, `tools.rejected.withdrawn` para un plano que vuelve sin motivo (orden retirada) y `tools.rejected.other` para un código que no conoce (un mod). Test por motivo.
- [ ] CA-H018b2b1-4: un fotograma sin cambios no reserva memoria: `AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing` sigue en verde, con una orden en cola.

## Notas de implementación
- La lista de `Queued` se rehace solo al cambiar (al enviar y al salir una orden), no por fotograma.
- `ConfirmationOutcome` no distingue rechazada de retirada; con `Reason == ReasonCode.None` se lee como retirada `[PREGUNTA: aplicada la recomendada: sin campo nuevo en el resultado mientras la interfaz no pueda retirar]`.

## Fuera de alcance
- Mostrar nada (2b-2 y 2b-3). Retirar una orden desde la interfaz. Marca «confirmado, sin empezar».

## Archivos
- src/Presentation/Tools/PlanConfirmation.cs
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/RoadToolFeed.cs
- src/Presentation/Tools/RoadRejectionTexts.cs (nuevo)

4 archivos de producción. Tests: `tests/Presentation.Tests/Tools/PlanConfirmationTests.cs`, `RoadToolFeedTests.cs`, `RoadRejectionTextsTests.cs` (nuevo).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [018b-2a](historia-018b-2a-cablear-confirmar.md) integrada.
- Desbloquea: [018b-2b-2](historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) y [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
