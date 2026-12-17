# Historia 018b: Confirmar el camino en el valle y seguir su orden

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-17) en 018b-1 y 018b-2
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

**Versión del ADR**: ADR-0003 2026-11-30; ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08

## Por qué se partió
La ficha era presentación pura, pero faltaba lógica: dar sus reglas a `RoadPlanEvaluator` (nadie construye `RoadPlanRules` todavía) y unir captura, consulta y confirmación. Esa lógica sale antes, con TDD, a la [025](historia-025-montaje-de-reglas-y-evaluador-de-caminos.md), y lo que queda en `Game` se parte en consulta y confirmación.

## En qué se partió
- [018b-1](historia-018b-1-consulta-en-vivo-en-el-valle.md): la consulta real llega al dibujo y al resumen (CA-H018b-1).
- [018b-2](historia-018b-2-confirmar-en-el-valle.md): confirmar, «en cola», rechazos y la captura de extremo a extremo (CA-H018b-2 a 6).

No se implementa nada desde esta ficha.
