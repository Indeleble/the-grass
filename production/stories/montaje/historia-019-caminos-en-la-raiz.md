# Historia 019: Los caminos en la raíz — comandos, códecs, procesos y estado

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Partida (2026-12-16) en 019p, 019a, 019b y 019c; 019a y 019c partidas de nuevo el 2026-12-17
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Sesión**: —
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Por qué se partió
El informe de preparación del 2026-12-16 halló que, aun hecha tal como estaba escrita, `roads.build` no daba un camino construido:
1. Nada llama a `RoadWorkProgress.Advance` y ninguna ficha pedía ese proceso: el tramo no pasaba nunca a `Built`.
2. `IRoadFootprintReader` no tiene implementación en `src/`: no había «red real» con la que sustituir el neutro.
3. Varios puertos (sobrante de excavación, acopios, desgaste, barro, agua de sitio, rejilla) no tienen implementación de producción y no se contaban.
4. Comandos, códecs, emisores, handlers y estados se montan en `SessionCommands.cs` y `SessionStates.cs`, que no constaban en sus archivos.

Al contar contra el código apareció además que `RoadType`, `RoadJunctionParameters` y `RoadMovementParameters` están en `src/Content`, que `Simulation` no ve: la raíz no puede montar `RoadPlanRules` sin moverlos antes.

## En qué se partió
- [019p](historia-019p-parametros-de-caminos-visibles-para-la-raiz.md): los registros de parámetros de caminos pasan a `Simulation`. Sin dependencias.
- [019a](historia-019a-red-y-comandos-de-caminos-en-la-raiz.md) (partida en [019a-1](historia-019a-1-red-de-caminos-en-la-raiz.md) y [019a-2](historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md)): red, comandos de construir y editar, y `RoadFootprints`. Hereda CA-MON019-5 y la parte de la red de CA-MON019-1 y 3.
- [019b](historia-019b-obra-de-caminos-hasta-construido.md): `RoadWorkProcess`: la obra llega a `Built`. Era lo que faltaba.
- [019c](historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md) (partida en [019c-1](historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md) y [019c-2](historia-019c-2-rescate-en-la-raiz.md)): uso, barro, rejilla de rutas, agua de sitio y rescate. Hereda CA-MON019-2, 4 y el resto de 1, 3 y 6. Fuera de la ruta crítica.
- CA-MON019-7 (pasarela sobre una crecida) sigue aplazado a la épica [pasarelas](../../epics/pasarelas.md).

Las fichas de otras épicas que dicen «montaje 019» se refieren a la 019a si necesitan la red o los comandos, y a la 019b si necesitan un tramo construido.

No se implementa nada desde esta ficha.
