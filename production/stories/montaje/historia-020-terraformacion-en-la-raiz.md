# Historia 020: La terraformación en la raíz — etapas, comandos, estado y datos de generación

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Partida (2026-12-16) en 020a y 020b
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Sesión**: —
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Por qué se partió
El informe de preparación del 2026-12-16 la dejó sin estar lista: esperaba entera a la terraformación 022; no contaba los puertos sin implementación de producción (sin destino para la tierra excavada, un camino con desmonte no se aplica); no listaba `SessionCommands.cs` ni `SessionStates.cs`, que es donde se montan comandos, códecs, emisores, handlers y estados; y su CA-1 arrastraba la extracción de celda, que un camino no necesita.

## En qué se partió
- [020a](historia-020a-adaptadores-de-terraformacion.md): adaptadores y neutros de los puertos de terraformación. No espera a la 022.
- [020b](historia-020b-terraformacion-montada.md): montaje de comandos, procesos y estados. Tras 020a y terraformación 022a y 022b. Hereda CA-MON020-1 (sin la extracción de celda) a CA-MON020-6.

Las fichas de otras épicas que dicen «montaje 020» se refieren a la 020b.

No se implementa nada desde esta ficha.
