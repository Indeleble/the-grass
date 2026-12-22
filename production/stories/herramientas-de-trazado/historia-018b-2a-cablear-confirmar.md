# Historia 018b-2a: Cablear «Confirmar» en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI (lógica con test en Presentation)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Partición de la [018b-2](historia-018b-2-confirmar-en-el-valle.md) (10-11 archivos, r613). «Confirmar» no hace nada: nadie escucha `ToolPanel.ConfirmPressed` y `OrderTracker.Read` no se llama en producción. Especificación y ADR: los de la 018b-2.

## Criterios de aceptación
- [ ] CA-H018b-2a-1: pulsar «Confirmar» con un plano sin problemas envía la orden (`roads.build`) y deja la herramienta lista para dibujar otro. Con el plano en rojo no envía nada. Test en `Presentation`.
- [ ] CA-H018b-2a-2: cada publicación se entrega a `OrderTracker.Read`, también con la herramienta cerrada, sin reservar memoria por fotograma.
- [ ] CA-H018b-2a-3: con la partida corriendo la orden se aplica en el paso siguiente; en pausa, al reanudar (regla 8). Se comprueba en el valle (captura o pasos para el usuario).

## Archivos
Producción: 3 (`RoadToolSession.cs`, `RoadToolFeed.cs`, `RoadPlanController.cs`); recontar.

## Fuera de alcance
Marca «en cola» y motivo del rechazo (018b-2b); teclado con diálogo abierto (018b-2c); Intro y clic derecho (081).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
