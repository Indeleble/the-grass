# Historia 019a: La red de caminos y sus comandos en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Partida (2026-12-17) en 019a-1 y 019a-2
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Sesión**: —
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Por qué se partió
Contada contra `main` en 75959549, tocaba 7 archivos de producción: a los 5 que listaba se suman `SessionLoad.cs` (registrar `road_types` en el `ContentIdResolver`, línea 163) y `SessionPorts.cs` (quitar `roads` de los ausentes, línea 82), y el montaje de `RoadPlanRules` pide su propio archivo. Además le faltaba `smoothing_length_m` en `data/` (ahora [032](historia-032-longitud-de-suavizado-en-datos.md)).

## En qué se partió
- [019a-1](historia-019a-1-red-de-caminos-en-la-raiz.md): reglas del contenido, red en el hash y en el guardado, `road_types` en la carga. No necesita la 020b.
- [019a-2](historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md): comandos, handlers, `RoadFootprints` y `roads` fuera de los ausentes. Necesita la 019a-1 y la 020b.

Las fichas de otras épicas que dicen «montaje 019a» se refieren a la 019a-1 si solo necesitan la red o su guardado, y a la 019a-2 si necesitan los comandos o las huellas.

No se implementa nada desde esta ficha.
