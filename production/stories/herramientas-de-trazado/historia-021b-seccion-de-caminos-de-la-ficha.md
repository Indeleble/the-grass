# Historia 021b: La sección de caminos de la ficha: consultar y mostrar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-17) en 021b-1 y 021b-2
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

**Versión del ADR**: ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08

## Por qué se partió
Contra `main` (2026-12-17), `IWorldReaders` no ofrece uso ni barro: hay que añadir el lector, implementarlo sobre el estado y sobre la captura, y después replicar las capas en `Presentation`. Con la consulta, la sección y los textos pasan de 5 archivos de producción (la ficha ya preveía este corte).

## En qué se partió
- [021b-1](historia-021b-1-consulta-de-caminos-del-sitio.md): lector de uso y barro y consulta del dueño, en `Simulation` (CA-H021b-3 y 5).
- [021b-2](historia-021b-2-seccion-de-caminos-en-la-ficha.md): réplica, sección y textos, en `Presentation` (CA-H021b-1, 2 y 4).

No se implementa nada desde esta ficha.
