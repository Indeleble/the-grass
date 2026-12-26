# Historia 126: Mover un ramal no choca con la plataforma que se va a rehacer

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Borrador
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por el barrido de la [125](historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md) (CA-H125-7)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Al mover el extremo de un ramal, los vecinos sin empezar del nudo renuncian a su encargo y piden otro con la plataforma nueva (124). La vista previa solo da por cancelados los encargos de lo que se mueve: si el ramal pisa celdas del encargo de un vecino que no son del nudo, responde `earthworks_rejected` (solape), aunque ese encargo se fuera a sustituir. No cambia nada, pero el jugador no puede hacer un movimiento que cabe.

Sale en 11 de las 495 combinaciones de cuatro ramas del barrido, por ejemplo con dos terminadas y dos sin empezar, al mover una de estas.

## Criterios de aceptación
- [ ] CA-H126-1: esas 11 combinaciones se aplican, y el barrido `EditAnyRoadsOfANode_…` no admite ningún rechazo. (Aserción que falla hoy: `rejected` no es 0.)
- [ ] CA-H126-2: lo que acepta la vista previa del movimiento se aplica siempre, y lo que rechaza no se aplica (CA-H124-6 sigue en verde).
- [ ] CA-H126-3: un ramal que pisa la franja de un vecino fuera del nudo sigue rechazado.

## Notas
- No basta con ocultar los encargos de los vecinos en la vista previa: tiene que contar lo que van a pedir después, franja y taludes incluidos, o aceptaría movimientos que `Validate` rechaza.

## Archivos (por contar antes de `Lista`)
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/RoadSectionsAgain.cs

## Dependencias
- [125](historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md)
