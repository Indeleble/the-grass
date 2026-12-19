# Historia 019: Escena del valle con cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida en 019a a 019c (2026-12-16); no se ejecuta, este archivo queda como índice
> **Capa**: Presentación
> **Tipo**: Visual
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: [cámara y controles](../../../docs/10-sistemas/interfaz/camara-y-controles/especificacion.md) (estado: aprobado), reglas 1–7 y requisitos visuales
**ADR**: [ADR-0011](../../../docs/40-decisiones/adr-0011-presentacion-sin-godot.md), [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) y [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md)
**Versión del ADR**: ADR-0017 2026-12-07, con la nota posterior a D2 del 2026-12-16

## Partes

| Parte | Qué se ve al acabar | Archivos de producción | Estado | Depende de |
|---|---|---|---|---|
| [019a](historia-019a-valle-en-pantalla.md) | **Primer hito**: el terreno del valle generado, en pantalla | 5 | Bloqueada | 027, remedición del p99 de la 017, permiso P-S |
| [019b](historia-019b-camara-en-el-valle.md) | El valle recorrido con los controles (partida el 2026-12-18 en 019b-1 a 019b-4; el archivo es un índice) | 5 (3+4+4+0–1 en sus partes) | Partida | 019a |
| [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) | p99 y fps medidos contra sus topes | 5 | Bloqueada | 019b-3 |

Orden: 019a → 019b (019b-1 → 019b-2 → 019b-3 → 019b-4) → 019c, en serie (comparten `ValleyView.cs`).

## Por qué así
- La ficha anterior listaba 4 archivos, pero contra el código de `main` faltaban: quien toma las publicaciones y alimenta la réplica, exponer en `HostedGame.cs` el contenido cargado, la deuda de `cull_margin` en `Terrain3DView.cs` y los datos y la sonda de los criterios de rendimiento. Juntos pasan de 5.
- El relieve de prueba que permitía la ficha anterior ya no hace falta: montaje 013 está hecha y la partida se crea con su valle.
- La remedición del p99 de la 017 no se deja para dentro de la escena (sería circular: la escena esperaría a una medida que esperaba a la escena). Es criterio previo de la 019a y se hace con una escena temporal.

## Condición previa de las tres partes
El permiso para la carpeta nueva `src/Game/Valley/` (P-S) está **concedido por el usuario el 2026-12-17 (D128)**.
