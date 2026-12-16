# Historia 032: La humedad corre dentro del paso de la gemela

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Partida (2026-12-16) en 032a y 032b
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0013 2026-12-01

## Por qué se partió
El informe de preparación del 2026-12-16 no la dio por lista: la pasada de la tormenta, el factor y las sumas de percolación no caben con el subpaso normal en 5 archivos de producción (la propia ficha ya preveía una 032b), y los campos nuevos de la entrada obligan además a tocar la copia de `RiverlessWaterSolver`.

## En qué se partió
- [032a](historia-032a-humedad-subpaso-normal.md): subpaso normal (cubo, infiltración lenta, lateral), CA-43, CA-45 y CA-15e dentro del paso.
- [032b](historia-032b-humedad-tormenta-y-percolacion.md): tormenta, factor y sumas de percolación, trozos sucios y D19.

No se implementa nada desde esta ficha.
