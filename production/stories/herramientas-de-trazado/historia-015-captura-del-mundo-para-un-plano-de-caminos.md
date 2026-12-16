# Historia 015: La captura del mundo para evaluar un plano de caminos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-16) en 015a y 015b
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01

## Por qué se partió
Contados contra el código del 2026-12-16 salen más de 5 archivos de producción: lectores de red, de terreno (la columna se publica por capas) y de movimiento de tierras, la captura, su montaje en `Presentation` y la réplica de la columna de la región. Se aplica el corte que la ficha ya preveía.

El antiguo CA-H015-4 pedía la profundidad del agua de hoy, que no existe en la réplica de `Presentation` (solo hay techo de agua por trozo). `[PREGUNTA: aplicada la recomendada: se deja en la cota del suelo, sin historia nueva de publicación de la profundidad; ninguna regla de un plano de caminos lee el agua]`

## En qué se partió
- [015a](historia-015a-lectores-de-la-captura-red-y-terreno.md): captura y lectores de red y terreno (parte de CA-H015-2; CA-H015-4).
- [015b](historia-015b-montar-la-captura-y-poner-precio.md): lector de movimiento de tierras, montaje desde la réplica y región (CA-H015-1, 2, 3 y 5).

No se implementa nada desde esta ficha.
